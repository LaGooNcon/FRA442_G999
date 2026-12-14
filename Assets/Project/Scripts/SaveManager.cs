using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

[Serializable]
public class FarmSaveData
{
    public int currentDay = 1;
    public int money = 120;

    public int riceSeedCount = 3;
    public int cornSeedCount = 0;
    public int durianSeedCount = 0;

    public int riceCount = 0;
    public int cornCount = 0;
    public int durianCount = 0;
    public int eggCount = 0;
    public int milkCount = 0;
    public int totalRevenueEarned = 0;

    public int riceSeedCost = 5;
    public int cornSeedCost = 14;
    public int durianSeedCost = 35;
    public int riceSellPrice = 16;
    public int cornSellPrice = 38;
    public int durianSellPrice = 95;
    public int eggSellPrice = 25;
    public int milkSellPrice = 55;

    public int unlockedPlotCount = 1;
    public int cropUpgradeLevel = 1;
    public int coopUpgradeLevel = 1;
    public bool isCowUnlocked = false;
    public int cowUpgradeLevel = 1;
    public bool isBotUnlocked = false;
    public int botUpgradeLevel = 1;

    public int coopStoredEggs = 0;
    public float coopFeedRemaining = 0f;
    public int barnStoredMilk = 0;
    public float barnFeedRemaining = 0f;

    public int currentMissionIndex = 0;
    public bool tycoonVictoryShown = false;
    public bool hasEverRunBot = false;
    public bool botWasRunning = false;

    public List<CodeBlockInstruction> savedProgram = new List<CodeBlockInstruction>();
}

public class SaveManager : MonoBehaviour
{
    public static SaveManager Instance { get; private set; }

    [Header("Settings")]
    public bool autoLoadOnStart = true;
    public bool autoSaveEachNewDay = true;

    public string SaveFilePath => Path.Combine(Application.persistentDataPath, "fibo_farm_save_v2.json");

    public event Action OnSaveStateChanged;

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
        if (DayCycleManager.Instance != null)
        {
            DayCycleManager.Instance.OnDayStarted -= HandleDayStarted;
            DayCycleManager.Instance.OnDayStarted += HandleDayStarted;
        }
    }

    private void Start()
    {
        if (DayCycleManager.Instance != null)
        {
            DayCycleManager.Instance.OnDayStarted -= HandleDayStarted;
            DayCycleManager.Instance.OnDayStarted += HandleDayStarted;
        }

        if (autoLoadOnStart && HasSaveFile())
        {
            LoadGame();
        }
    }

    private void OnDisable()
    {
        if (DayCycleManager.Instance != null)
        {
            DayCycleManager.Instance.OnDayStarted -= HandleDayStarted;
        }
    }

    private void HandleDayStarted(int day)
    {
        if (autoSaveEachNewDay && day > 1)
        {
            SaveGame();
        }
    }

    public bool HasSaveFile() => File.Exists(SaveFilePath);

    public string GetSaveSummaryText()
    {
        if (!HasSaveFile()) return "No Saved Farm Yet (Auto-saves each new day)";
        try
        {
            string json = File.ReadAllText(SaveFilePath);
            FarmSaveData data = JsonUtility.FromJson<FarmSaveData>(json);
            if (data == null) return "Save File unreadable";
            string cowTxt = data.isCowUnlocked ? "Cows: Yes" : "Cows: No";
            return $"Saved Farm: Day {data.currentDay} | Money: ${data.money} | Plots: {data.unlockedPlotCount}/6 | {cowTxt}";
        }
        catch
        {
            return "Saved Farm available";
        }
    }

    public bool SaveGame()
    {
        var fm = FarmManager.Instance;
        var sm = ShopManager.Instance;
        var dc = DayCycleManager.Instance;
        var mm = MissionManager.Instance;
        var bot = FarmBotController.Instance;
        if (fm == null || sm == null || dc == null) return false;

        var data = new FarmSaveData
        {
            currentDay = dc.CurrentDay,
            money = fm.money,

            riceSeedCount = fm.riceSeedCount,
            cornSeedCount = fm.cornSeedCount,
            durianSeedCount = fm.durianSeedCount,

            riceCount = fm.riceCount,
            cornCount = fm.cornCount,
            durianCount = fm.durianCount,
            eggCount = fm.eggCount,
            milkCount = fm.milkCount,
            totalRevenueEarned = fm.TotalRevenueEarned,

            riceSeedCost = fm.riceSeedCost,
            cornSeedCost = fm.cornSeedCost,
            durianSeedCost = fm.durianSeedCost,
            riceSellPrice = fm.riceSellPrice,
            cornSellPrice = fm.cornSellPrice,
            durianSellPrice = fm.durianSellPrice,
            eggSellPrice = fm.eggSellPrice,
            milkSellPrice = fm.milkSellPrice,

            unlockedPlotCount = sm.UnlockedPlotCount,
            cropUpgradeLevel = sm.CropUpgradeLevel,
            coopUpgradeLevel = sm.CoopUpgradeLevel,
            isCowUnlocked = sm.IsCowUnlocked,
            cowUpgradeLevel = sm.CowUpgradeLevel,
            isBotUnlocked = sm.IsBotUnlocked,
            botUpgradeLevel = sm.BotUpgradeLevel,

            coopStoredEggs = sm.chickenCoop != null ? sm.chickenCoop.GetEggCount() : 0,
            coopFeedRemaining = sm.chickenCoop != null ? sm.chickenCoop.FeedRemainingSeconds : 0f,
            barnStoredMilk = sm.cowBarn != null ? sm.cowBarn.GetMilkCount() : 0,
            barnFeedRemaining = sm.cowBarn != null ? sm.cowBarn.FeedRemainingSeconds : 0f,

            currentMissionIndex = mm != null ? mm.CurrentMissionIndex : 0,
            tycoonVictoryShown = mm != null && mm.TycoonVictoryShown,
            hasEverRunBot = bot != null && bot.HasEverRunBot,
            botWasRunning = bot != null && bot.IsRunning,
            savedProgram = new List<CodeBlockInstruction>()
        };

        if (bot != null && bot.program != null)
        {
            for (int i = 0; i < bot.program.Count; i++)
            {
                data.savedProgram.Add(bot.program[i].Clone());
            }
        }

        File.WriteAllText(SaveFilePath, JsonUtility.ToJson(data, true));
        OnSaveStateChanged?.Invoke();
        return true;
    }

    public bool LoadGame()
    {
        if (!HasSaveFile()) return false;

        string json = File.ReadAllText(SaveFilePath);
        FarmSaveData data = JsonUtility.FromJson<FarmSaveData>(json);
        if (data == null) return false;

        if (ShopManager.Instance != null)
        {
            ShopManager.Instance.ApplyLoadedState(
                data.unlockedPlotCount,
                data.cropUpgradeLevel,
                data.coopUpgradeLevel,
                data.isCowUnlocked,
                data.cowUpgradeLevel,
                data.isBotUnlocked,
                data.botUpgradeLevel
            );
            ShopManager.Instance.chickenCoop?.ApplyLoadedRuntime(data.coopStoredEggs, data.coopFeedRemaining);
            ShopManager.Instance.cowBarn?.ApplyLoadedRuntime(data.barnStoredMilk, data.barnFeedRemaining);
        }

        if (MissionManager.Instance != null)
        {
            MissionManager.Instance.ApplyLoadedState(data.currentMissionIndex, data.tycoonVictoryShown);
        }

        if (DayCycleManager.Instance != null)
        {
            bool prevAuto = autoSaveEachNewDay;
            autoSaveEachNewDay = false;
            DayCycleManager.Instance.StartDay(Mathf.Max(1, data.currentDay));
            autoSaveEachNewDay = prevAuto;
        }

        if (FarmManager.Instance != null)
        {
            FarmManager.Instance.ApplyLoadedEconomy(
                data.money,
                data.riceSeedCount, data.cornSeedCount, data.durianSeedCount,
                data.riceCount, data.cornCount, data.durianCount, data.eggCount, data.milkCount,
                data.totalRevenueEarned
            );
        }

        if (MarketManager.Instance != null)
        {
            MarketManager.Instance.ApplyLoadedPrices(
                data.riceSeedCost, data.cornSeedCost, data.durianSeedCost,
                data.riceSellPrice, data.cornSellPrice, data.durianSellPrice,
                data.eggSellPrice, data.milkSellPrice
            );
        }

        if (FarmBotController.Instance != null)
        {
            FarmBotController.Instance.ApplyLoadedProgram(data.savedProgram, data.hasEverRunBot);
            FarmBotController.Instance.SyncUnlockVisuals();
            if (data.isBotUnlocked && data.botWasRunning)
            {
                FarmBotController.Instance.StartProgram();
            }
        }

        MissionManager.Instance?.CheckMissionProgress();
        OnSaveStateChanged?.Invoke();
        return true;
    }

    public void DeleteSaveFile()
    {
        if (File.Exists(SaveFilePath))
            File.Delete(SaveFilePath);
        OnSaveStateChanged?.Invoke();
    }

    public void StartFreshNewGame()
    {
        DeleteSaveFile();
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
