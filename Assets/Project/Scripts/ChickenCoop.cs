using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class ChickenCoop : MonoBehaviour
{
    [Header("Base Egg Production")]
    public float secondsPerEgg = 4f;
    public int maxEggs = 10;
    public float feedDurationSeconds = 90f;

    [Header("World Display & Buttons")]
    public TMP_Text eggCountLabel;
    public GameObject chickenTemplate;
    public WorldActionButton feedButton;
    public WorldActionButton collectButton;

    private int storedEggs = 0;
    private float eggTimer = 0f;
    private float feedRemainingSeconds = 0f;
    private int coopLevel = 1;
    private int lastDisplayedFeedSec = -1;
    private readonly List<GameObject> spawnedExtraChickens = new List<GameObject>();

    private static readonly Vector3[] ExtraChickenLocalPositions =
    {
        new Vector3(-2.6f, -1.6f, 0f),
        new Vector3(2.8f, -1.5f, 0f),
        new Vector3(0.2f, 1.2f, 0f)
    };

    public float EffectiveSecondsPerEgg => coopLevel switch
    {
        1 => 4.0f,
        2 => 3.0f,
        3 => 2.2f,
        _ => 1.5f
    };

    public int EffectiveMaxEggs => coopLevel switch
    {
        1 => 10,
        2 => 16,
        3 => 24,
        _ => 35
    };

    public int TotalChickenCount => 2 + Mathf.Clamp(coopLevel, 1, 4);
    public bool IsHungry => feedRemainingSeconds <= 0.01f;
    public float FeedRemainingSeconds => feedRemainingSeconds;

    private void OnEnable()
    {
        if (FarmManager.Instance != null)
            FarmManager.Instance.OnDataChanged += RefreshVisuals;
    }

    private void Start()
    {
        if (FarmManager.Instance != null)
        {
            FarmManager.Instance.OnDataChanged -= RefreshVisuals;
            FarmManager.Instance.OnDataChanged += RefreshVisuals;
        }

        if (feedButton != null) feedButton.Bind(() => TryFeed());
        if (collectButton != null) collectButton.Bind(() => CollectEggs());

        // Disable legacy root BoxCollider2D if separate world buttons are wired
        var rootCol = GetComponent<BoxCollider2D>();
        if (rootCol != null && feedButton != null && collectButton != null)
        {
            rootCol.enabled = false;
        }

        secondsPerEgg = EffectiveSecondsPerEgg;
        maxEggs = EffectiveMaxEggs;
        RefreshVisuals();
    }

    private void OnDisable()
    {
        if (FarmManager.Instance != null)
            FarmManager.Instance.OnDataChanged -= RefreshVisuals;
    }

    private void Update()
    {
        if (feedRemainingSeconds > 0f)
        {
            feedRemainingSeconds = Mathf.Max(0f, feedRemainingSeconds - Time.deltaTime);

            if (storedEggs < maxEggs)
            {
                eggTimer += Time.deltaTime;
                if (eggTimer >= secondsPerEgg)
                {
                    eggTimer = 0f;
                    storedEggs++;
                    RefreshVisuals();
                }
            }

            int sec = Mathf.CeilToInt(feedRemainingSeconds);
            if (sec != lastDisplayedFeedSec)
            {
                lastDisplayedFeedSec = sec;
                RefreshVisuals();
            }
        }
        else if (lastDisplayedFeedSec != 0)
        {
            lastDisplayedFeedSec = 0;
            RefreshVisuals();
        }
    }

    public bool TryFeed()
    {
        if (FarmManager.Instance == null) return false;
        if (feedRemainingSeconds >= feedDurationSeconds - 5f) return false;
        if (!FarmManager.Instance.TryConsumeCropForFeed(CropType.Rice, 1)) return false;

        feedRemainingSeconds = feedDurationSeconds;
        lastDisplayedFeedSec = -1;
        RefreshVisuals();
        FarmFeedbackAnimator.Instance?.PlayFeedAnimals(transform.position, CropType.Rice, GetActiveChickenTransforms());
        return true;
    }

    public void ApplyUpgradeLevel(int level)
    {
        coopLevel = Mathf.Clamp(level, 1, 4);
        secondsPerEgg = EffectiveSecondsPerEgg;
        maxEggs = EffectiveMaxEggs;

        SyncExtraChickens();
        RefreshVisuals();
    }

    public void ApplyLoadedRuntime(int eggs, float feedRem)
    {
        storedEggs = Mathf.Clamp(eggs, 0, EffectiveMaxEggs);
        feedRemainingSeconds = Mathf.Clamp(feedRem, 0f, feedDurationSeconds);
        lastDisplayedFeedSec = -1;
        RefreshVisuals();
    }

    private void SyncExtraChickens()
    {
        int desiredExtra = Mathf.Clamp(coopLevel - 1, 0, ExtraChickenLocalPositions.Length);

        if (chickenTemplate == null)
        {
            Transform firstChicken = transform.Find("Chicken_1");
            if (firstChicken != null) chickenTemplate = firstChicken.gameObject;
        }

        while (spawnedExtraChickens.Count < desiredExtra && chickenTemplate != null)
        {
            int idx = spawnedExtraChickens.Count;
            GameObject clone = Instantiate(chickenTemplate, transform);
            clone.name = $"Chicken_{4 + idx}";
            clone.transform.localPosition = ExtraChickenLocalPositions[idx];
            spawnedExtraChickens.Add(clone);
        }

        for (int i = 0; i < spawnedExtraChickens.Count; i++)
        {
            if (spawnedExtraChickens[i] != null)
                spawnedExtraChickens[i].SetActive(i < desiredExtra);
        }
    }

    public int GetEggCount() => storedEggs;

    public int CollectEggs()
    {
        if (storedEggs <= 0 || FarmManager.Instance == null) return 0;

        int collected = storedEggs;
        storedEggs = 0;
        FarmManager.Instance.AddEggs(collected);
        RefreshVisuals();
        FarmFeedbackAnimator.Instance?.PlayCollectEggs(transform.position, collected, GetActiveChickenTransforms());
        return collected;
    }

    private List<Transform> GetActiveChickenTransforms()
    {
        var list = new List<Transform>();
        for (int i = 0; i < transform.childCount; i++)
        {
            Transform c = transform.GetChild(i);
            if (c != null && c.gameObject.activeInHierarchy && c.name.StartsWith("Chicken_"))
            {
                list.Add(c);
            }
        }
        return list;
    }

    public void RefreshVisuals()
    {
        int feedSec = Mathf.CeilToInt(feedRemainingSeconds);
        bool hasRice = FarmManager.Instance != null && FarmManager.Instance.riceCount >= 1;
        bool canTopUp = feedRemainingSeconds < feedDurationSeconds - 5f;

        if (eggCountLabel != null)
        {
            string feedStatus = feedSec > 0
                ? $"<color=#7CFF9B>Fed: {feedSec}s</color>"
                : "<color=#FF8866>HUNGRY! (1 Rice)</color>";
            eggCountLabel.text = $"Coop Lv.{coopLevel} | Eggs: {storedEggs}/{maxEggs} | {feedStatus}";
        }

        if (feedButton != null)
        {
            if (!canTopUp)
            {
                feedButton.SetState($"Fed ({feedSec}s)", new Color(0.16f, 0.42f, 0.36f, 0.92f), new Color(0.82f, 0.96f, 0.90f), false);
            }
            else if (hasRice)
            {
                string lbl = feedSec > 0 ? $"Refeed 1 Rice ({feedSec}s)" : "Feed (1 Rice)";
                feedButton.SetState(lbl, new Color(0.16f, 0.64f, 0.32f, 0.96f), Color.white, true);
            }
            else
            {
                feedButton.SetState("Feed (Need 1 Rice)", new Color(0.32f, 0.22f, 0.22f, 0.90f), new Color(0.85f, 0.72f, 0.72f), false);
            }
        }

        if (collectButton != null)
        {
            if (storedEggs > 0)
            {
                collectButton.SetState($"Collect ({storedEggs} Egg)", new Color(0.84f, 0.52f, 0.14f, 0.96f), Color.white, true);
            }
            else
            {
                collectButton.SetState("Collect (0)", new Color(0.22f, 0.24f, 0.28f, 0.88f), new Color(0.70f, 0.74f, 0.80f), false);
            }
        }
    }
}
