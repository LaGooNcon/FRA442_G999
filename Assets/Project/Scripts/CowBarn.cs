using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class PastureCowRoamer : MonoBehaviour
{
    public Vector2 minBounds = new Vector2(-3.6f, -1.3f);
    public Vector2 maxBounds = new Vector2(3.6f, 1.1f);
    public float walkSpeed = 1.35f;
    public float baseScale = 0.82f;

    private Animator anim;
    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private Vector3 targetLocalPos;
    private float idleTimer = 0f;
    private bool isIdle = true;

    private void Awake()
    {
        anim = GetComponentInChildren<Animator>();
        PickIdle();
    }

    private void Update()
    {
        if (isIdle)
        {
            idleTimer -= Time.deltaTime;
            if (idleTimer <= 0f)
            {
                isIdle = false;
                targetLocalPos = new Vector3(
                    Random.Range(minBounds.x, maxBounds.x),
                    Random.Range(minBounds.y, maxBounds.y),
                    0f
                );
                float dx = targetLocalPos.x - transform.localPosition.x;
                transform.localScale = new Vector3(dx < 0f ? -baseScale : baseScale, baseScale, 1f);
                if (anim != null) anim.SetFloat(SpeedHash, walkSpeed);
            }
        }
        else
        {
            transform.localPosition = Vector3.MoveTowards(transform.localPosition, targetLocalPos, walkSpeed * Time.deltaTime);
            if (Vector3.Distance(transform.localPosition, targetLocalPos) <= 0.05f)
            {
                PickIdle();
            }
        }
    }

    private void PickIdle()
    {
        isIdle = true;
        idleTimer = Random.Range(2.0f, 4.5f);
        if (anim != null) anim.SetFloat(SpeedHash, 0f);
    }
}

public class CowBarn : MonoBehaviour
{
    public static CowBarn Instance { get; private set; }

    [Header("Milk Production & Feeding")]
    public float secondsPerMilk = 6f;
    public int maxMilk = 8;
    public float feedDurationSeconds = 90f;

    [Header("World Visuals & Buttons")]
    public GameObject barnVisualRoot;
    public TMP_Text statusLabel;
    public GameObject cowPrefab;
    public Transform cowsParent;
    public WorldActionButton feedButton;
    public WorldActionButton collectButton;

    public bool IsUnlocked { get; private set; } = false;
    public int BarnLevel { get; private set; } = 1;

    private int storedMilk = 0;
    private float milkTimer = 0f;
    private float feedRemainingSeconds = 0f;
    private int lastDisplayedFeedSec = -1;
    private readonly List<GameObject> spawnedCows = new List<GameObject>();

    private static readonly Vector3[] CowLocalPositions =
    {
        new Vector3(-2.2f, -0.3f, 0f),
        new Vector3(2.1f, -0.5f, 0f),
        new Vector3(-0.2f, 0.6f, 0f),
        new Vector3(0.4f, -1.1f, 0f)
    };

    public float EffectiveSecondsPerMilk => BarnLevel switch
    {
        1 => 6.0f,
        2 => 4.5f,
        3 => 3.3f,
        _ => 2.4f
    };

    public int EffectiveMaxMilk => BarnLevel switch
    {
        1 => 8,
        2 => 14,
        3 => 22,
        _ => 32
    };

    public int TotalCowCount => IsUnlocked ? Mathf.Clamp(BarnLevel, 1, 4) : 0;
    public bool IsHungry => IsUnlocked && feedRemainingSeconds <= 0.01f;
    public float FeedRemainingSeconds => feedRemainingSeconds;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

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
        if (collectButton != null) collectButton.Bind(() => CollectMilk());

        ApplyState(IsUnlocked, BarnLevel);
    }

    private void OnDisable()
    {
        if (FarmManager.Instance != null)
            FarmManager.Instance.OnDataChanged -= RefreshVisuals;
    }

    private void Update()
    {
        if (!IsUnlocked) return;

        if (feedRemainingSeconds > 0f)
        {
            feedRemainingSeconds = Mathf.Max(0f, feedRemainingSeconds - Time.deltaTime);

            if (storedMilk < maxMilk)
            {
                milkTimer += Time.deltaTime;
                if (milkTimer >= secondsPerMilk)
                {
                    milkTimer = 0f;
                    storedMilk++;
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

    public void ApplyState(bool unlocked, int level)
    {
        IsUnlocked = unlocked;
        BarnLevel = Mathf.Clamp(level, 1, 4);
        secondsPerMilk = EffectiveSecondsPerMilk;
        maxMilk = EffectiveMaxMilk;

        if (barnVisualRoot != null)
        {
            barnVisualRoot.SetActive(IsUnlocked);
        }

        if (IsUnlocked)
        {
            SyncCowInstances();
        }
        RefreshVisuals();
    }

    public void ApplyLoadedRuntime(int milk, float feedRem)
    {
        storedMilk = Mathf.Clamp(milk, 0, EffectiveMaxMilk);
        feedRemainingSeconds = Mathf.Clamp(feedRem, 0f, feedDurationSeconds);
        lastDisplayedFeedSec = -1;
        RefreshVisuals();
    }

    private void SyncCowInstances()
    {
        if (cowPrefab == null) return;
        Transform parent = cowsParent != null ? cowsParent : (barnVisualRoot != null ? barnVisualRoot.transform : transform);
        int desired = Mathf.Clamp(BarnLevel, 1, CowLocalPositions.Length);

        while (spawnedCows.Count < desired)
        {
            int idx = spawnedCows.Count;
            GameObject cow = Instantiate(cowPrefab, parent);
            cow.name = $"Cow_{idx + 1}";
            cow.transform.localPosition = CowLocalPositions[idx];
            cow.transform.localScale = new Vector3(0.82f, 0.82f, 1f);

            // Disable HappyHarvest's template movement script (which spawns HappyHarvest's template UI & requires Area Collider)
            foreach (var mb in cow.GetComponents<MonoBehaviour>())
            {
                if (mb != null && mb.GetType().Name == "BasicAnimalMovement")
                {
                    mb.enabled = false;
                }
            }

            if (cow.GetComponent<PastureCowRoamer>() == null)
            {
                cow.AddComponent<PastureCowRoamer>();
            }

            spawnedCows.Add(cow);
        }

        for (int i = 0; i < spawnedCows.Count; i++)
        {
            if (spawnedCows[i] != null)
                spawnedCows[i].SetActive(IsUnlocked && i < desired);
        }
    }

    public bool TryFeed()
    {
        if (!IsUnlocked || FarmManager.Instance == null) return false;
        if (feedRemainingSeconds >= feedDurationSeconds - 5f) return false;
        if (!FarmManager.Instance.TryConsumeCropForFeed(CropType.Corn, 1)) return false;

        feedRemainingSeconds = feedDurationSeconds;
        lastDisplayedFeedSec = -1;
        RefreshVisuals();
        FarmFeedbackAnimator.Instance?.PlayFeedAnimals(transform.position, CropType.Corn, GetActiveCowVisualTransforms());
        return true;
    }

    public int GetMilkCount() => IsUnlocked ? storedMilk : 0;

    public int CollectMilk()
    {
        if (!IsUnlocked || storedMilk <= 0 || FarmManager.Instance == null) return 0;

        int collected = storedMilk;
        storedMilk = 0;
        FarmManager.Instance.AddMilk(collected);
        RefreshVisuals();
        FarmFeedbackAnimator.Instance?.PlayCollectMilk(transform.position, collected, GetActiveCowVisualTransforms());
        return collected;
    }

    private List<Transform> GetActiveCowVisualTransforms()
    {
        var list = new List<Transform>();
        for (int i = 0; i < spawnedCows.Count; i++)
        {
            var cow = spawnedCows[i];
            if (cow == null || !cow.activeInHierarchy) continue;
            // Animate child visual ("piggy") so hopping never fights PastureCowRoamer root movement
            Transform visual = cow.transform.Find("piggy");
            list.Add(visual != null ? visual : cow.transform);
        }
        return list;
    }

    public void RefreshVisuals()
    {
        if (!IsUnlocked) return;

        int feedSec = Mathf.CeilToInt(feedRemainingSeconds);
        bool hasCorn = FarmManager.Instance != null && FarmManager.Instance.cornCount >= 1;
        bool canTopUp = feedRemainingSeconds < feedDurationSeconds - 5f;

        if (statusLabel != null)
        {
            string feedStatus = feedSec > 0
                ? $"<color=#7CFF9B>Fed: {feedSec}s</color>"
                : "<color=#FF8866>HUNGRY! (1 Corn)</color>";
            statusLabel.text = $"Cow Barn Lv.{BarnLevel} | Milk: {storedMilk}/{maxMilk} | {feedStatus}";
        }

        if (feedButton != null)
        {
            if (!canTopUp)
            {
                feedButton.SetState($"Fed ({feedSec}s)", new Color(0.16f, 0.42f, 0.36f, 0.92f), new Color(0.82f, 0.96f, 0.90f), false);
            }
            else if (hasCorn)
            {
                string lbl = feedSec > 0 ? $"Refeed 1 Corn ({feedSec}s)" : "Feed (1 Corn)";
                feedButton.SetState(lbl, new Color(0.16f, 0.64f, 0.32f, 0.96f), Color.white, true);
            }
            else
            {
                feedButton.SetState("Feed (Need 1 Corn)", new Color(0.32f, 0.22f, 0.22f, 0.90f), new Color(0.85f, 0.72f, 0.72f), false);
            }
        }

        if (collectButton != null)
        {
            if (storedMilk > 0)
            {
                collectButton.SetState($"Collect ({storedMilk} Milk)", new Color(0.18f, 0.54f, 0.82f, 0.96f), Color.white, true);
            }
            else
            {
                collectButton.SetState("Collect (0)", new Color(0.22f, 0.24f, 0.28f, 0.88f), new Color(0.70f, 0.74f, 0.80f), false);
            }
        }
    }
}
