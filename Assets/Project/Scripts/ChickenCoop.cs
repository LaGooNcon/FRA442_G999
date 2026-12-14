using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(BoxCollider2D))]
public class ChickenCoop : MonoBehaviour, IPointerClickHandler
{
    [Header("Base Egg Production")]
    public float secondsPerEgg = 3f;
    public int maxEggs = 10;

    [Header("World Display")]
    public TMP_Text eggCountLabel;
    public GameObject chickenTemplate;

    private int storedEggs = 0;
    private float timer = 0f;
    private int coopLevel = 1;
    private readonly List<GameObject> spawnedExtraChickens = new List<GameObject>();

    private static readonly Vector3[] ExtraChickenLocalPositions =
    {
        new Vector3(-2.6f, -2.0f, 0f),
        new Vector3(2.8f, -1.9f, 0f),
        new Vector3(0.2f, 1.3f, 0f)
    };

    public float EffectiveSecondsPerEgg => coopLevel switch
    {
        1 => 3.0f,
        2 => 2.3f,
        3 => 1.7f,
        _ => 1.2f
    };

    public int EffectiveMaxEggs => coopLevel switch
    {
        1 => 10,
        2 => 16,
        3 => 24,
        _ => 35
    };

    public int TotalChickenCount => 2 + Mathf.Clamp(coopLevel, 1, 4);

    private void Start()
    {
        secondsPerEgg = EffectiveSecondsPerEgg;
        maxEggs = EffectiveMaxEggs;
        UpdateLabel();
    }

    private void Update()
    {
        if (storedEggs >= maxEggs) return;

        timer += Time.deltaTime;
        if (timer >= secondsPerEgg)
        {
            timer = 0f;
            storedEggs++;
            UpdateLabel();
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (DayCycleManager.Instance != null && !DayCycleManager.Instance.IsDayRunning) return;
        CollectEggs();
    }

    public void ApplyUpgradeLevel(int level)
    {
        coopLevel = Mathf.Clamp(level, 1, 4);
        secondsPerEgg = EffectiveSecondsPerEgg;
        maxEggs = EffectiveMaxEggs;

        SyncExtraChickens();
        UpdateLabel();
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
        UpdateLabel();
        return collected;
    }

    private void UpdateLabel()
    {
        if (eggCountLabel != null)
        {
            eggCountLabel.text = $"Coop Lv.{coopLevel} | Eggs: {storedEggs}/{maxEggs}";
        }
    }
}
