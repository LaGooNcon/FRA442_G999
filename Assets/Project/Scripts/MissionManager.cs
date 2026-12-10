using System;
using UnityEngine;

public class MissionManager : MonoBehaviour
{
    public static MissionManager Instance { get; private set; }

    public int CurrentMissionIndex { get; private set; } = 0;
    public bool TycoonVictoryShown { get; private set; } = false;

    public const int TotalMissions = 5;

    public event Action OnMissionChanged;
    public event Action OnTycoonVictoryAchieved;

    private bool isEvaluating = false;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
    }

    private void OnEnable()
    {
        SubscribeEvents();
    }

    private void Start()
    {
        SubscribeEvents();
        CheckMissionProgress();
    }

    private void OnDisable()
    {
        if (FarmManager.Instance != null)
            FarmManager.Instance.OnDataChanged -= CheckMissionProgress;
        if (ShopManager.Instance != null)
            ShopManager.Instance.OnShopStateChanged -= CheckMissionProgress;
        if (FarmBotController.Instance != null)
            FarmBotController.Instance.OnBotStateChanged -= CheckMissionProgress;
    }

    private void SubscribeEvents()
    {
        if (FarmManager.Instance != null)
        {
            FarmManager.Instance.OnDataChanged -= CheckMissionProgress;
            FarmManager.Instance.OnDataChanged += CheckMissionProgress;
        }
        if (ShopManager.Instance != null)
        {
            ShopManager.Instance.OnShopStateChanged -= CheckMissionProgress;
            ShopManager.Instance.OnShopStateChanged += CheckMissionProgress;
        }
        if (FarmBotController.Instance != null)
        {
            FarmBotController.Instance.OnBotStateChanged -= CheckMissionProgress;
            FarmBotController.Instance.OnBotStateChanged += CheckMissionProgress;
        }
    }

    public void CheckMissionProgress()
    {
        if (isEvaluating) return;
        var fm = FarmManager.Instance;
        var sm = ShopManager.Instance;
        var bot = FarmBotController.Instance;
        if (fm == null || sm == null) return;

        isEvaluating = true;
        bool advancedAny = false;

        while (CurrentMissionIndex < TotalMissions && IsMissionMet(CurrentMissionIndex, fm, sm, bot))
        {
            int reward = GetMissionReward(CurrentMissionIndex);
            CurrentMissionIndex++;
            advancedAny = true;

            if (reward > 0)
            {
                fm.AddMoneyReward(reward);
            }

            if (CurrentMissionIndex >= TotalMissions && !TycoonVictoryShown)
            {
                TycoonVictoryShown = true;
                OnTycoonVictoryAchieved?.Invoke();
            }
        }

        isEvaluating = false;
        if (advancedAny)
        {
            OnMissionChanged?.Invoke();
        }
        else
        {
            OnMissionChanged?.Invoke();
        }
    }

    private static bool IsMissionMet(int index, FarmManager fm, ShopManager sm, FarmBotController bot)
    {
        return index switch
        {
            0 => fm.money >= 150,
            1 => sm.UnlockedPlotCount >= 3,
            2 => sm.IsBotUnlocked && bot != null && (bot.IsRunning || bot.HasEverRunBot),
            3 => sm.UnlockedPlotCount >= 6 && sm.CoopUpgradeLevel >= 3,
            4 => fm.money >= 1000,
            _ => false
        };
    }

    public static int GetMissionReward(int index) => index switch
    {
        0 => 40,
        1 => 60,
        2 => 80,
        3 => 150,
        4 => 0,
        _ => 0
    };

    public string GetBannerStatusText()
    {
        var fm = FarmManager.Instance;
        var sm = ShopManager.Instance;
        if (fm == null || sm == null) return "";

        return CurrentMissionIndex switch
        {
            0 => $"Goal 1/5: Reach $150 (${fm.money}/$150)  [+$40]",
            1 => $"Goal 2/5: Unlock 3 Plots ({sm.UnlockedPlotCount}/3)  [+$60]",
            2 => $"Goal 3/5: Unlock & Run FIBO Bot  [+$80]",
            3 => $"Goal 4/5: 6 Plots ({sm.UnlockedPlotCount}/6) & Coop Lv.3 ({sm.CoopUpgradeLevel}/3)  [+$150]",
            4 => $"Final Goal: 5G Tycoon $1,000 (${fm.money}/$1000)",
            _ => $"5G FARM TYCOON  |  Endless Sales: ${fm.TotalRevenueEarned}"
        };
    }

    public void ApplyLoadedState(int missionIndex, bool victoryShown)
    {
        CurrentMissionIndex = Mathf.Clamp(missionIndex, 0, TotalMissions);
        TycoonVictoryShown = victoryShown;
        OnMissionChanged?.Invoke();
    }
}
