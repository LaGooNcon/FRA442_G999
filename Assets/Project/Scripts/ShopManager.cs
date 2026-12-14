using System;
using System.Collections.Generic;
using UnityEngine;

public class ShopManager : MonoBehaviour
{
    public static ShopManager Instance { get; private set; }

    [Header("Scene References")]
    public List<FarmPlot> allPlots = new List<FarmPlot>();
    public ChickenCoop chickenCoop;

    public int UnlockedPlotCount { get; private set; } = 1;
    public int CropUpgradeLevel { get; private set; } = 1;
    public int CoopUpgradeLevel { get; private set; } = 1;
    public bool IsBotUnlocked { get; private set; } = false;
    public int BotUpgradeLevel { get; private set; } = 1;

    private static readonly int[] PlotUnlockCosts = { 50, 80, 120, 170, 230 };
    private static readonly int[] CropUpgradeCosts = { 60, 120, 200 };
    private static readonly int[] CoopUpgradeCosts = { 75, 140, 220 };
    private const int BotUnlockCost = 100;
    private static readonly int[] BotUpgradeCosts = { 90, 160 };

    public const int MaxCropLevel = 4;
    public const int MaxCoopLevel = 4;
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
        RefreshPlotListIfEmpty();
        ApplyStateToWorld();
    }

    public void RefreshPlotListIfEmpty()
    {
        if (allPlots == null) allPlots = new List<FarmPlot>();
        allPlots.RemoveAll(p => p == null);
        if (allPlots.Count == 0)
        {
            FarmPlot[] found = FindObjectsByType<FarmPlot>(FindObjectsSortMode.None);
            allPlots.AddRange(found);
            allPlots.Sort((a, b) => a.plotIndex.CompareTo(b.plotIndex));
        }

        if (chickenCoop == null)
        {
            chickenCoop = FindAnyObjectByType<ChickenCoop>();
        }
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

    public int GetBotUnlockCost() => IsBotUnlocked ? -1 : BotUnlockCost;

    public int GetNextBotUpgradeCost()
    {
        if (!IsBotUnlocked || BotUpgradeLevel >= MaxBotLevel) return -1;
        return BotUpgradeCosts[BotUpgradeLevel - 1];
    }

    public float GetCropGrowMultiplier() => CropUpgradeLevel switch
    {
        1 => 1.0f,
        2 => 0.80f,
        3 => 0.64f,
        _ => 0.50f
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
        1 => 9f,
        2 => 14f,
        _ => 20f
    };

    public float GetBotActionDelay() => BotUpgradeLevel switch
    {
        1 => 0.45f,
        2 => 0.28f,
        _ => 0.15f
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

    public void ApplyLoadedState(int unlockedPlots, int cropLevel, int coopLevel, bool botUnlocked, int botLevel)
    {
        RefreshPlotListIfEmpty();
        UnlockedPlotCount = Mathf.Clamp(unlockedPlots, 1, MaxPlotCount);
        CropUpgradeLevel = Mathf.Clamp(cropLevel, 1, MaxCropLevel);
        CoopUpgradeLevel = Mathf.Clamp(coopLevel, 1, MaxCoopLevel);
        IsBotUnlocked = botUnlocked;
        BotUpgradeLevel = Mathf.Clamp(botLevel, 1, MaxBotLevel);
        ApplyStateToWorld();
    }

    public void ApplyStateToWorld()
    {
        RefreshPlotListIfEmpty();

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

        OnShopStateChanged?.Invoke();
    }
}
