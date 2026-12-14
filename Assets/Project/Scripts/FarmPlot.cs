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

    [Header("Base Crop Settings")]
    public float growDuration = 5f;
    public int harvestYield = 1;

    [Header("Sprites")]
    public Sprite emptySprite;
    public Sprite growingSprite;
    public Sprite readySprite;

    [Header("Visual Children")]
    public SpriteRenderer bedRenderer;
    public SpriteRenderer[] cropRenderers;
    public TMP_Text statusLabel;

    public PlotState CurrentState { get; private set; } = PlotState.Empty;

    private float growTimer = 0f;
    private int lastDisplayedSecond = -1;
    private SpriteRenderer legacyRootRenderer;

    public float EffectiveGrowDuration
    {
        get
        {
            float mult = ShopManager.Instance != null ? ShopManager.Instance.GetCropGrowMultiplier() : 1f;
            return Mathf.Max(1f, growDuration * mult);
        }
    }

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
            if (ShopUI.Instance != null)
            {
                ShopUI.Instance.OpenShop();
            }
            return;
        }

        if (CurrentState == PlotState.Empty)
        {
            Plant();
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

    public bool Plant()
    {
        if (!isUnlocked || CurrentState != PlotState.Empty || FarmManager.Instance == null) return false;
        if (!FarmManager.Instance.TryBuyRiceSeed())
        {
            return false;
        }

        CurrentState = PlotState.Growing;
        growTimer = 0f;
        lastDisplayedSecond = -1;
        UpdateVisual();
        return true;
    }

    public bool Harvest()
    {
        if (!isUnlocked || CurrentState != PlotState.Ready || FarmManager.Instance == null) return false;

        FarmManager.Instance.AddRice(EffectiveHarvestYield);
        CurrentState = PlotState.Empty;
        growTimer = 0f;
        UpdateVisual();
        return true;
    }

    public bool IsReady() => isUnlocked && CurrentState == PlotState.Ready;
    public bool IsEmpty() => isUnlocked && CurrentState == PlotState.Empty;

    private void UpdateGrowthVisualProgress(float progress, int remainingSeconds)
    {
        if (cropRenderers != null)
        {
            Sprite sp = progress < 0.5f
                ? (emptySprite != null ? emptySprite : growingSprite)
                : (growingSprite != null ? growingSprite : readySprite);

            for (int i = 0; i < cropRenderers.Length; i++)
            {
                if (cropRenderers[i] == null) continue;
                cropRenderers[i].enabled = sp != null;
                cropRenderers[i].sprite = sp;
                cropRenderers[i].color = Color.white;
            }
        }

        if (statusLabel != null)
        {
            statusLabel.text = $"Plot {plotIndex}\nGrowing ({remainingSeconds}s)";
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

            SetCropSprites(null, false);

            if (statusLabel != null)
            {
                statusLabel.text = $"Plot {plotIndex}\n[Locked - Shop]";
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
            SetCropSprites(null, false);
            if (statusLabel != null)
            {
                statusLabel.text = $"Plot {plotIndex}\nEmpty (${(FarmManager.Instance != null ? FarmManager.Instance.riceSeedCost : 5)})";
                statusLabel.color = new Color(0.95f, 0.90f, 0.80f);
            }
        }
        else if (CurrentState == PlotState.Growing)
        {
            int rem = Mathf.CeilToInt(Mathf.Max(1f, EffectiveGrowDuration - growTimer));
            UpdateGrowthVisualProgress(growTimer / EffectiveGrowDuration, rem);
        }
        else if (CurrentState == PlotState.Ready)
        {
            SetCropSprites(readySprite != null ? readySprite : growingSprite, true);
            if (statusLabel != null)
            {
                statusLabel.text = $"Plot {plotIndex}\nREADY! (+{EffectiveHarvestYield})";
                statusLabel.color = new Color(1f, 0.92f, 0.32f);
            }
        }
    }

    private void SetCropSprites(Sprite sprite, bool visible)
    {
        if (cropRenderers == null) return;
        for (int i = 0; i < cropRenderers.Length; i++)
        {
            if (cropRenderers[i] == null) continue;
            cropRenderers[i].enabled = visible && sprite != null;
            if (sprite != null)
            {
                cropRenderers[i].sprite = sprite;
                cropRenderers[i].color = Color.white;
            }
        }
    }
}
