using System;
using System.Collections.Generic;
using UnityEngine;

public class ShopManager : MonoBehaviour
{
    public static ShopManager Instance { get; private set; }

    [Header("Scene References")]
    public List<FarmPlot> allPlots = new List<FarmPlot>();
    public ChickenCoop chickenCoop;
    public CowBarn cowBarn;

    public int UnlockedPlotCount { get; private set; } = 1;
    public int CropUpgradeLevel { get; private set; } = 1;
    public int CoopUpgradeLevel { get; private set; } = 1;
    public bool IsCowUnlocked { get; private set; } = false;
    public int CowUpgradeLevel { get; private set; } = 1;
    public bool IsBotUnlocked { get; private set; } = false;
    public int BotUpgradeLevel { get; private set; } = 1;

    private static readonly int[] PlotUnlockCosts = { 50, 80, 120, 170, 230 };
    private static readonly int[] CropUpgradeCosts = { 65, 130, 220 };
    private static readonly int[] CoopUpgradeCosts = { 75, 140, 220 };
    public const int CowUnlockCost = 180;
    private static readonly int[] CowUpgradeCosts = { 110, 190, 280 };
    public const int BotUnlockCost = 100;
    private static readonly int[] BotUpgradeCosts = { 90, 160 };

    public const int MaxCropLevel = 4;
    public const int MaxCoopLevel = 4;
    public const int MaxCowLevel = 4;
    public const int MaxBotLevel = 3;

    public event Action OnShopStateChanged;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        RefreshReferences();
        ApplyStateToWorld();
    }

    public void RefreshReferences()
    {
        if (allPlots == null) allPlots = new List<FarmPlot>();
        allPlots.RemoveAll(p => p == null);
        if (allPlots.Count == 0)
        {
            FarmPlot[] found = FindObjectsByType<FarmPlot>(FindObjectsSortMode.None);
            allPlots.AddRange(found);
            allPlots.Sort((a, b) => a.plotIndex.CompareTo(b.plotIndex));
        }

        if (chickenCoop == null) chickenCoop = FindAnyObjectByType<ChickenCoop>();
        if (cowBarn == null) cowBarn = FindAnyObjectByType<CowBarn>();
    }

    public int MaxPlotCount => Mathf.Max(1, allPlots != null && allPlots.Count > 0 ? allPlots.Count : 6);

    public int GetNextPlotCost()
    {
        int idx = UnlockedPlotCount - 1;
        if (idx < 0 || UnlockedPlotCount >= MaxPlotCount) return -1;
        return PlotUnlockCosts[Mathf.Clamp(idx, 0, PlotUnlockCosts.Length - 1)];
    }

    public int GetNextCropUpgradeCost()
    {
        if (CropUpgradeLevel >= MaxCropLevel) return -1;
        return CropUpgradeCosts[CropUpgradeLevel - 1];
    }

    public int GetNextCoopUpgradeCost()
    {
        if (CoopUpgradeLevel >= MaxCoopLevel) return -1;
        return CoopUpgradeCosts[CoopUpgradeLevel - 1];
    }

    public int GetCowUnlockCost() => IsCowUnlocked ? -1 : CowUnlockCost;

    public int GetNextCowUpgradeCost()
    {
        if (!IsCowUnlocked || CowUpgradeLevel >= MaxCowLevel) return -1;
        return CowUpgradeCosts[CowUpgradeLevel - 1];
    }

    public int GetBotUnlockCost() => IsBotUnlocked ? -1 : BotUnlockCost;

    public int GetNextBotUpgradeCost()
    {
        if (!IsBotUnlocked || BotUpgradeLevel >= MaxBotLevel) return -1;
        return BotUpgradeCosts[BotUpgradeLevel - 1];
    }

    public float GetCropGrowMultiplier() => CropUpgradeLevel switch
    {
        1 => 1.0f,
        2 => 0.82f,
        3 => 0.66f,
        _ => 0.52f
    };

    public int GetCropBonusYield() => CropUpgradeLevel switch
    {
        1 => 0,
        2 => 1,
        3 => 1,
        _ => 2
    };

    public float GetBotMoveSpeed() => BotUpgradeLevel switch
    {
        1 => 10f,
        2 => 15f,
        _ => 22f
    };

    public float GetBotActionDelay() => BotUpgradeLevel switch
    {
        1 => 0.40f,
        2 => 0.25f,
        _ => 0.14f
    };

    public bool TryBuyNextPlot()
    {
        int cost = GetNextPlotCost();
        if (cost < 0 || FarmManager.Instance == null) return false;
        if (!FarmManager.Instance.TrySpendUpgrade(cost)) return false;

        UnlockedPlotCount++;
        ApplyStateToWorld();
        return true;
    }

    public bool TryBuyCropUpgrade()
    {
        int cost = GetNextCropUpgradeCost();
        if (cost < 0 || FarmManager.Instance == null) return false;
        if (!FarmManager.Instance.TrySpendUpgrade(cost)) return false;

        CropUpgradeLevel++;
        ApplyStateToWorld();
        return true;
    }

    public bool TryBuyCoopUpgrade()
    {
        int cost = GetNextCoopUpgradeCost();
        if (cost < 0 || FarmManager.Instance == null) return false;
        if (!FarmManager.Instance.TrySpendUpgrade(cost)) return false;

        CoopUpgradeLevel++;
        ApplyStateToWorld();
        return true;
    }

    public bool TryUnlockCowBarn()
    {
        if (IsCowUnlocked || FarmManager.Instance == null) return false;
        if (!FarmManager.Instance.TrySpendUpgrade(CowUnlockCost)) return false;

        IsCowUnlocked = true;
        CowUpgradeLevel = 1;
        ApplyStateToWorld();
        return true;
    }

    public bool TryBuyCowUpgrade()
    {
        int cost = GetNextCowUpgradeCost();
        if (cost < 0 || FarmManager.Instance == null) return false;
        if (!FarmManager.Instance.TrySpendUpgrade(cost)) return false;

        CowUpgradeLevel++;
        ApplyStateToWorld();
        return true;
    }

    public bool TryUnlockBot()
    {
        if (IsBotUnlocked || FarmManager.Instance == null) return false;
        if (!FarmManager.Instance.TrySpendUpgrade(BotUnlockCost)) return false;

        IsBotUnlocked = true;
        ApplyStateToWorld();
        return true;
    }

    public bool TryBuyBotUpgrade()
    {
        int cost = GetNextBotUpgradeCost();
        if (cost < 0 || FarmManager.Instance == null) return false;
        if (!FarmManager.Instance.TrySpendUpgrade(cost)) return false;

        BotUpgradeLevel++;
        ApplyStateToWorld();
        return true;
    }

    public void ApplyLoadedState(
        int unlockedPlots, int cropLevel, int coopLevel,
        bool cowUnlocked, int cowLevel,
        bool botUnlocked, int botLevel)
    {
        RefreshReferences();
        UnlockedPlotCount = Mathf.Clamp(unlockedPlots, 1, MaxPlotCount);
        CropUpgradeLevel = Mathf.Clamp(cropLevel, 1, MaxCropLevel);
        CoopUpgradeLevel = Mathf.Clamp(coopLevel, 1, MaxCoopLevel);
        IsCowUnlocked = cowUnlocked;
        CowUpgradeLevel = Mathf.Clamp(cowLevel, 1, MaxCowLevel);
        IsBotUnlocked = botUnlocked;
        BotUpgradeLevel = Mathf.Clamp(botLevel, 1, MaxBotLevel);
        ApplyStateToWorld();
    }

    public void ApplyStateToWorld()
    {
        RefreshReferences();

        for (int i = 0; i < allPlots.Count; i++)
        {
            if (allPlots[i] == null) continue;
            bool shouldUnlock = i < UnlockedPlotCount;
            if (allPlots[i].isUnlocked != shouldUnlock)
            {
                allPlots[i].SetUnlocked(shouldUnlock);
            }
            else
            {
                allPlots[i].UpdateVisual();
            }
        }

        if (chickenCoop != null)
        {
            chickenCoop.ApplyUpgradeLevel(CoopUpgradeLevel);
        }

        if (cowBarn != null)
        {
            cowBarn.ApplyState(IsCowUnlocked, CowUpgradeLevel);
        }

        OnShopStateChanged?.Invoke();
    }
}
