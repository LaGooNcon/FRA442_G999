using System;
using UnityEngine;

public enum CropType
{
    Rice = 0,
    Corn = 1,
    Durian = 2
}

[Serializable]
public struct DailySummaryData
{
    public int dayNumber;
    public int revenue;
    public int seedExpense;
    public int upgradeExpense;
    public int waterBill;
    public int electricityBill;
    public int tax;
    public int totalEndOfDayBills;
    public int netProfit;
    public int endingMoney;
    public int riceSold;
    public int cornSold;
    public int durianSold;
    public int eggsSold;
    public int milkSold;
    public int cropsPlanted;
    public int botActionsExecuted;
    public bool isBankrupt;
}

public class FarmManager : MonoBehaviour
{
    public static FarmManager Instance { get; private set; }

    [Header("Money")]
    public int money = 120;

    [Header("Seed Inventory")]
    public int riceSeedCount = 3;
    public int cornSeedCount = 0;
    public int durianSeedCount = 0;

    [Header("Produce Inventory")]
    public int riceCount = 0;
    public int cornCount = 0;
    public int durianCount = 0;
    public int eggCount = 0;
    public int milkCount = 0;

    [Header("Daily Seed Prices")]
    public int riceSeedCost = 5;
    public int cornSeedCost = 14;
    public int durianSeedCost = 35;

    [Header("Daily Produce Sell Prices")]
    public int riceSellPrice = 16;
    public int cornSellPrice = 38;
    public int durianSellPrice = 95;
    public int eggSellPrice = 25;
    public int milkSellPrice = 55;

    [Header("Daily Bills & Tax")]
    public int baseWaterBill = 10;
    public int waterBillPerPlant = 2;
    public int baseElectricityBill = 15;
    public int electricityPerBotAction = 1;
    [Range(0f, 0.5f)]
    public float taxRate = 0.10f;

    public int DailyRevenue { get; private set; }
    public int DailySeedExpense { get; private set; }
    public int DailyUpgradeExpense { get; private set; }
    public int DailyRiceSold { get; private set; }
    public int DailyCornSold { get; private set; }
    public int DailyDurianSold { get; private set; }
    public int DailyEggsSold { get; private set; }
    public int DailyMilkSold { get; private set; }
    public int DailyCropsPlanted { get; private set; }
    public int DailyBotActions { get; private set; }
    public int TotalRevenueEarned { get; private set; }

    public DailySummaryData LastSummary { get; private set; }

    public event Action OnDataChanged;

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
        NotifyUI();
    }

    public static string GetCropDisplayName(CropType type) => type switch
    {
        CropType.Rice => "Rice",
        CropType.Corn => "Corn",
        CropType.Durian => "Durian",
        _ => "Crop"
    };

    public static float GetBaseGrowSeconds(CropType type) => type switch
    {
        CropType.Rice => 15f,
        CropType.Corn => 25f,
        CropType.Durian => 45f,
        _ => 15f
    };

    public void SetAllMarketPrices(
        int newRiceSeed, int newCornSeed, int newDurianSeed,
        int newRiceSell, int newCornSell, int newDurianSell,
        int newEggSell, int newMilkSell)
    {
        riceSeedCost = Mathf.Max(1, newRiceSeed);
        cornSeedCost = Mathf.Max(1, newCornSeed);
        durianSeedCost = Mathf.Max(1, newDurianSeed);

        riceSellPrice = Mathf.Max(1, newRiceSell);
        cornSellPrice = Mathf.Max(1, newCornSell);
        durianSellPrice = Mathf.Max(1, newDurianSell);
        eggSellPrice = Mathf.Max(1, newEggSell);
        milkSellPrice = Mathf.Max(1, newMilkSell);
        NotifyUI();
    }

    public int GetSeedCount(CropType type) => type switch
    {
        CropType.Rice => riceSeedCount,
        CropType.Corn => cornSeedCount,
        CropType.Durian => durianSeedCount,
        _ => 0
    };

    public int GetSeedCost(CropType type) => type switch
    {
        CropType.Rice => riceSeedCost,
        CropType.Corn => cornSeedCost,
        CropType.Durian => durianSeedCost,
        _ => riceSeedCost
    };

    public int GetCropCount(CropType type) => type switch
    {
        CropType.Rice => riceCount,
        CropType.Corn => cornCount,
        CropType.Durian => durianCount,
        _ => 0
    };

    public int GetCropSellPrice(CropType type) => type switch
    {
        CropType.Rice => riceSellPrice,
        CropType.Corn => cornSellPrice,
        CropType.Durian => durianSellPrice,
        _ => riceSellPrice
    };

    public bool TrySpendMoney(int amount)
    {
        if (money < amount) return false;
        money -= amount;
        NotifyUI();
        return true;
    }

    public bool TrySpendUpgrade(int amount)
    {
        if (!TrySpendMoney(amount)) return false;
        DailyUpgradeExpense += amount;
        NotifyUI();
        return true;
    }

    public bool TryBuySeed(CropType type, int amount = 1)
    {
        if (amount <= 0) return false;
        int totalCost = GetSeedCost(type) * amount;
        if (money < totalCost) return false;

        money -= totalCost;
        DailySeedExpense += totalCost;
        AddSeedsInternal(type, amount);
        NotifyUI();
        return true;
    }

    public bool TryConsumeSeed(CropType type)
    {
        if (GetSeedCount(type) <= 0) return false;
        AddSeedsInternal(type, -1);
        DailyCropsPlanted++;
        NotifyUI();
        return true;
    }

    private void AddSeedsInternal(CropType type, int delta)
    {
        switch (type)
        {
            case CropType.Rice: riceSeedCount = Mathf.Max(0, riceSeedCount + delta); break;
            case CropType.Corn: cornSeedCount = Mathf.Max(0, cornSeedCount + delta); break;
            case CropType.Durian: durianSeedCount = Mathf.Max(0, durianSeedCount + delta); break;
        }
    }

    public bool TryConsumeCropForFeed(CropType type, int amount = 1)
    {
        if (amount <= 0 || GetCropCount(type) < amount) return false;
        switch (type)
        {
            case CropType.Rice: riceCount -= amount; break;
            case CropType.Corn: cornCount -= amount; break;
            case CropType.Durian: durianCount -= amount; break;
        }
        NotifyUI();
        return true;
    }

    public void AddCrop(CropType type, int amount)
    {
        if (amount <= 0) return;
        switch (type)
        {
            case CropType.Rice: riceCount += amount; break;
            case CropType.Corn: cornCount += amount; break;
            case CropType.Durian: durianCount += amount; break;
        }
        NotifyUI();
    }

    public void AddMoneyReward(int amount)
    {
        if (amount <= 0) return;
        money += amount;
        NotifyUI();
    }

    public void RecordBotAction()
    {
        DailyBotActions++;
    }

    public void AddRice(int amount) => AddCrop(CropType.Rice, amount);
    public void AddCorn(int amount) => AddCrop(CropType.Corn, amount);
    public void AddDurian(int amount) => AddCrop(CropType.Durian, amount);

    public void AddEggs(int amount)
    {
        if (amount <= 0) return;
        eggCount += amount;
        NotifyUI();
    }

    public void AddMilk(int amount)
    {
        if (amount <= 0) return;
        milkCount += amount;
        NotifyUI();
    }

    public int SellAllCrop(CropType type)
    {
        int count = GetCropCount(type);
        if (count <= 0) return 0;

        int earned = count * GetCropSellPrice(type);
        switch (type)
        {
            case CropType.Rice:
                DailyRiceSold += count;
                riceCount = 0;
                break;
            case CropType.Corn:
                DailyCornSold += count;
                cornCount = 0;
                break;
            case CropType.Durian:
                DailyDurianSold += count;
                durianCount = 0;
                break;
        }

        DailyRevenue += earned;
        TotalRevenueEarned += earned;
        money += earned;
        NotifyUI();
        return count;
    }

    public void SellAllRice() => SellAllCrop(CropType.Rice);
    public void SellAllCorn() => SellAllCrop(CropType.Corn);
    public void SellAllDurian() => SellAllCrop(CropType.Durian);

    public int SellAllEggs()
    {
        if (eggCount <= 0) return 0;
        int sold = eggCount;
        int earned = sold * eggSellPrice;
        DailyEggsSold += sold;
        DailyRevenue += earned;
        TotalRevenueEarned += earned;
        money += earned;
        eggCount = 0;
        NotifyUI();
        return sold;
    }

    public int SellAllMilk()
    {
        if (milkCount <= 0) return 0;
        int sold = milkCount;
        int earned = sold * milkSellPrice;
        DailyMilkSold += sold;
        DailyRevenue += earned;
        TotalRevenueEarned += earned;
        money += earned;
        milkCount = 0;
        NotifyUI();
        return sold;
    }

    public void SellAllProduce()
    {
        SellAllRice();
        SellAllCorn();
        SellAllDurian();
        SellAllEggs();
        SellAllMilk();
    }

    public DailySummaryData ProcessEndOfDay(int dayNumber)
    {
        int waterBill = baseWaterBill + (DailyCropsPlanted * waterBillPerPlant);
        int botElecCost = GetEffectiveBotElectricityCost();
        int electricityBill = baseElectricityBill + botElecCost;
        int tax = Mathf.RoundToInt(DailyRevenue * taxRate);
        int totalBills = waterBill + electricityBill + tax;

        money -= totalBills;
        int netProfit = DailyRevenue - DailySeedExpense - totalBills;

        LastSummary = new DailySummaryData
        {
            dayNumber = dayNumber,
            revenue = DailyRevenue,
            seedExpense = DailySeedExpense,
            upgradeExpense = DailyUpgradeExpense,
            waterBill = waterBill,
            electricityBill = electricityBill,
            tax = tax,
            totalEndOfDayBills = totalBills,
            netProfit = netProfit,
            endingMoney = money,
            riceSold = DailyRiceSold,
            cornSold = DailyCornSold,
            durianSold = DailyDurianSold,
            eggsSold = DailyEggsSold,
            milkSold = DailyMilkSold,
            cropsPlanted = DailyCropsPlanted,
            botActionsExecuted = DailyBotActions,
            isBankrupt = money < 0
        };

        NotifyUI();
        return LastSummary;
    }

    private int GetEffectiveBotElectricityCost()
    {
        if (DailyBotActions <= 0) return 0;
        float discount = 1f;
        if (ShopManager.Instance != null && ShopManager.Instance.BotUpgradeLevel > 1)
        {
            discount = ShopManager.Instance.BotUpgradeLevel == 2 ? 0.7f : 0.45f;
        }
        return Mathf.Max(1, Mathf.RoundToInt(DailyBotActions * electricityPerBotAction * discount));
    }

    public void ResetDailyStats()
    {
        DailyRevenue = 0;
        DailySeedExpense = 0;
        DailyUpgradeExpense = 0;
        DailyRiceSold = 0;
        DailyCornSold = 0;
        DailyDurianSold = 0;
        DailyEggsSold = 0;
        DailyMilkSold = 0;
        DailyCropsPlanted = 0;
        DailyBotActions = 0;
    }

    public void ApplyLoadedEconomy(
        int loadedMoney,
        int rSeeds, int cSeeds, int dSeeds,
        int rCount, int cCount, int dCount, int eCount, int mCount,
        int loadedTotalRevenue)
    {
        money = loadedMoney;
        riceSeedCount = Mathf.Max(0, rSeeds);
        cornSeedCount = Mathf.Max(0, cSeeds);
        durianSeedCount = Mathf.Max(0, dSeeds);

        riceCount = Mathf.Max(0, rCount);
        cornCount = Mathf.Max(0, cCount);
        durianCount = Mathf.Max(0, dCount);
        eggCount = Mathf.Max(0, eCount);
        milkCount = Mathf.Max(0, mCount);

        TotalRevenueEarned = Mathf.Max(0, loadedTotalRevenue);
        ResetDailyStats();
        NotifyUI();
    }

    public void NotifyExternalChange() => NotifyUI();

    private void NotifyUI()
    {
        OnDataChanged?.Invoke();
    }
}
