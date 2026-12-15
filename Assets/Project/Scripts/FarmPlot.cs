using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public enum PlotState
{
    Empty,
    Growing,
    Ready
}

[RequireComponent(typeof(BoxCollider2D))]
public class FarmPlot : MonoBehaviour, IPointerClickHandler
{
    [Header("Plot Identity & Unlock")]
    public int plotIndex = 1;
    public bool isUnlocked = true;

    [Header("Harvest Settings")]
    public int harvestYield = 1;

    [Header("Rice Sprites (Wheat)")]
    public Sprite emptySprite;
    public Sprite growingSprite;
    public Sprite readySprite;

    [Header("Corn Sprites")]
    public Sprite cornStage1Sprite;
    public Sprite cornStage2Sprite;
    public Sprite cornReadySprite;

    [Header("Durian Sprites")]
    public Sprite durianStage1Sprite;
    public Sprite durianStage2Sprite;
    public Sprite durianReadySprite;

    [Header("Visual Children")]
    public SpriteRenderer bedRenderer;
    public SpriteRenderer[] cropRenderers;
    public TMP_Text statusLabel;

    public PlotState CurrentState { get; private set; } = PlotState.Empty;
    public CropType CurrentCropType { get; private set; } = CropType.Rice;

    private float growTimer = 0f;
    private int lastDisplayedSecond = -1;
    private SpriteRenderer legacyRootRenderer;

    public float GetEffectiveGrowDuration(CropType crop)
    {
        float baseSec = FarmManager.GetBaseGrowSeconds(crop);
        float mult = ShopManager.Instance != null ? ShopManager.Instance.GetCropGrowMultiplier() : 1f;
        return Mathf.Max(2f, baseSec * mult);
    }

    public float EffectiveGrowDuration => GetEffectiveGrowDuration(CurrentCropType);

    public int EffectiveHarvestYield
    {
        get
        {
            int bonus = ShopManager.Instance != null ? ShopManager.Instance.GetCropBonusYield() : 0;
            return Mathf.Max(1, harvestYield + bonus);
        }
    }

    private void Awake()
    {
        legacyRootRenderer = GetComponent<SpriteRenderer>();
        if (legacyRootRenderer != null && bedRenderer != null && legacyRootRenderer != bedRenderer)
        {
            legacyRootRenderer.enabled = false;
        }
        UpdateVisual();
    }

    private void Start()
    {
        UpdateVisual();
    }

    private void Update()
    {
        if (!isUnlocked) return;

        if (CurrentState == PlotState.Growing)
        {
            growTimer += Time.deltaTime;
            float duration = EffectiveGrowDuration;
            int remSec = Mathf.CeilToInt(Mathf.Max(0f, duration - growTimer));
            if (remSec != lastDisplayedSecond)
            {
                lastDisplayedSecond = remSec;
                UpdateGrowthVisualProgress(growTimer / duration, remSec);
            }

            if (growTimer >= duration)
            {
                CurrentState = PlotState.Ready;
                UpdateVisual();
            }
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (FarmManager.Instance == null) return;
        if (DayCycleManager.Instance != null && !DayCycleManager.Instance.IsDayRunning) return;

        if (!isUnlocked)
        {
            UpgradesUI.Instance?.OpenPanel();
            return;
        }

        if (CurrentState == PlotState.Empty)
        {
            if (PlantPopupUI.Instance != null)
            {
                PlantPopupUI.Instance.OpenForPlot(this);
            }
        }
        else if (CurrentState == PlotState.Ready)
        {
            Harvest();
        }
    }

    public void SetUnlocked(bool unlocked)
    {
        isUnlocked = unlocked;
        if (!isUnlocked)
        {
            CurrentState = PlotState.Empty;
            growTimer = 0f;
        }
        UpdateVisual();
    }

    public bool Plant() => Plant(CropType.Rice);

    public bool Plant(CropType cropType)
    {
        if (!isUnlocked || CurrentState != PlotState.Empty || FarmManager.Instance == null) return false;
        if (!FarmManager.Instance.TryConsumeSeed(cropType))
        {
            return false;
        }

        CurrentCropType = cropType;
        CurrentState = PlotState.Growing;
        growTimer = 0f;
        lastDisplayedSecond = -1;
        UpdateVisual();
        FarmFeedbackAnimator.Instance?.PlayPlantCrop(transform.position, bedRenderer != null ? bedRenderer.transform : transform);
        return true;
    }

    public bool Harvest()
    {
        if (!isUnlocked || CurrentState != PlotState.Ready || FarmManager.Instance == null) return false;

        CropType harvestedCrop = CurrentCropType;
        int yieldAmount = EffectiveHarvestYield;
        FarmManager.Instance.AddCrop(harvestedCrop, yieldAmount);
        CurrentState = PlotState.Empty;
        growTimer = 0f;
        UpdateVisual();
        FarmFeedbackAnimator.Instance?.PlayHarvestCrop(transform.position, harvestedCrop, yieldAmount, bedRenderer != null ? bedRenderer.transform : transform);
        return true;
    }

    public bool IsReady() => isUnlocked && CurrentState == PlotState.Ready;
    public bool IsEmpty() => isUnlocked && CurrentState == PlotState.Empty;

    private Sprite GetStageSprite(CropType crop, int stage)
    {
        return crop switch
        {
            CropType.Corn => stage switch
            {
                1 => cornStage1Sprite != null ? cornStage1Sprite : emptySprite,
                2 => cornStage2Sprite != null ? cornStage2Sprite : growingSprite,
                _ => cornReadySprite != null ? cornReadySprite : readySprite
            },
            CropType.Durian => stage switch
            {
                1 => durianStage1Sprite != null ? durianStage1Sprite : emptySprite,
                2 => durianStage2Sprite != null ? durianStage2Sprite : growingSprite,
                _ => durianReadySprite != null ? durianReadySprite : readySprite
            },
            _ => stage switch
            {
                1 => emptySprite,
                2 => growingSprite,
                _ => readySprite
            }
        };
    }

    private void UpdateGrowthVisualProgress(float progress, int remainingSeconds)
    {
        int stage = progress < 0.5f ? 1 : 2;
        ApplyCropSprites(GetStageSprite(CurrentCropType, stage), true);

        if (statusLabel != null)
        {
            string cropName = FarmManager.GetCropDisplayName(CurrentCropType);
            statusLabel.text = $"Plot {plotIndex}: {cropName}\nGrowing ({remainingSeconds}s)";
            statusLabel.color = new Color(0.75f, 1f, 0.72f);
        }
    }

    public void UpdateVisual()
    {
        SpriteRenderer targetBed = bedRenderer != null ? bedRenderer : legacyRootRenderer;

        if (!isUnlocked)
        {
            if (targetBed != null)
                targetBed.color = new Color(0.18f, 0.16f, 0.15f, 0.68f);

            ApplyCropSprites(null, false);

            if (statusLabel != null)
            {
                statusLabel.text = $"Plot {plotIndex}\n[Locked - Upgrades]";
                statusLabel.color = new Color(0.78f, 0.78f, 0.78f, 0.9f);
            }
            return;
        }

        if (targetBed != null)
        {
            targetBed.color = CurrentState switch
            {
                PlotState.Empty => new Color(0.42f, 0.27f, 0.15f, 0.78f),
                PlotState.Growing => new Color(0.28f, 0.38f, 0.17f, 0.84f),
                PlotState.Ready => new Color(0.56f, 0.44f, 0.12f, 0.90f),
                _ => new Color(0.42f, 0.27f, 0.15f, 0.78f)
            };
        }

        if (CurrentState == PlotState.Empty)
        {
            ApplyCropSprites(null, false);
            if (statusLabel != null)
            {
                statusLabel.text = $"Plot {plotIndex}\nClick to Plant";
                statusLabel.color = new Color(0.95f, 0.90f, 0.80f);
            }
        }
        else if (CurrentState == PlotState.Growing)
        {
            float dur = EffectiveGrowDuration;
            int rem = Mathf.CeilToInt(Mathf.Max(1f, dur - growTimer));
            UpdateGrowthVisualProgress(growTimer / dur, rem);
        }
        else if (CurrentState == PlotState.Ready)
        {
            ApplyCropSprites(GetStageSprite(CurrentCropType, 3), true);
            if (statusLabel != null)
            {
                string cropName = FarmManager.GetCropDisplayName(CurrentCropType);
                statusLabel.text = $"Plot {plotIndex}: {cropName}\nREADY! (+{EffectiveHarvestYield})";
                statusLabel.color = new Color(1f, 0.92f, 0.32f);
            }
        }
    }

    private void ApplyCropSprites(Sprite sprite, bool visible)
    {
        if (cropRenderers == null) return;
        bool isDurian = CurrentCropType == CropType.Durian;

        for (int i = 0; i < cropRenderers.Length; i++)
        {
            var r = cropRenderers[i];
            if (r == null) continue;

            if (!visible || sprite == null)
            {
                r.enabled = false;
                continue;
            }

            // Durian trees are wide tropical trees: show 2 large trees on left & right (hide middle)
            if (isDurian)
            {
                if (i == 1 && cropRenderers.Length >= 3)
                {
                    r.enabled = false;
                    continue;
                }
                r.enabled = true;
                r.sprite = sprite;
                r.color = Color.white;
                r.transform.localScale = new Vector3(1.80f, 1.80f, 1f);
                float xPos = i == 0 ? -1.25f : 1.25f;
                r.transform.localPosition = new Vector3(xPos, -1.55f, 0f);
            }
            else
            {
                r.enabled = true;
                r.sprite = sprite;
                r.color = Color.white;
                float scale = CurrentCropType == CropType.Corn ? 1.45f : 1.55f;
                r.transform.localScale = new Vector3(scale, scale, 1f);
                float[] xs = { -1.45f, 0f, 1.45f };
                float xPos = i < xs.Length ? xs[i] : 0f;
                r.transform.localPosition = new Vector3(xPos, -1.15f, 0f);
            }
        }
    }
}
