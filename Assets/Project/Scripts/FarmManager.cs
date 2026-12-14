using System;
using UnityEngine;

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
    public int eggsSold;
    public int cropsPlanted;
    public int botActionsExecuted;
    public bool isBankrupt;
}

public class FarmManager : MonoBehaviour
{
    public static FarmManager Instance { get; private set; }

    [Header("Economy & Inventory")]
    public int money = 100;
    public int riceCount = 0;
    public int eggCount = 0;

    [Header("Prices")]
    public int riceSeedCost = 5;
    public int riceSellPrice = 15;
    public int eggSellPrice = 25;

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
    public int DailyEggsSold { get; private set; }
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

    public void SetMarketPrices(int newRiceSellPrice, int newEggSellPrice)
    {
        riceSellPrice = Mathf.Max(1, newRiceSellPrice);
        eggSellPrice = Mathf.Max(1, newEggSellPrice);
        NotifyUI();
    }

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

    public bool TryBuyRiceSeed()
    {
        if (!TrySpendMoney(riceSeedCost)) return false;
        DailySeedExpense += riceSeedCost;
        DailyCropsPlanted++;
        return true;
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

    public void AddRice(int amount)
    {
        riceCount += amount;
        NotifyUI();
    }

    public void AddEggs(int amount)
    {
        eggCount += amount;
        NotifyUI();
    }

    public void SellAllRice()
    {
        if (riceCount <= 0) return;
        int earned = riceCount * riceSellPrice;
        DailyRiceSold += riceCount;
        DailyRevenue += earned;
        TotalRevenueEarned += earned;
        money += earned;
        riceCount = 0;
        NotifyUI();
    }

    public void SellAllEggs()
    {
        if (eggCount <= 0) return;
        int earned = eggCount * eggSellPrice;
        DailyEggsSold += eggCount;
        DailyRevenue += earned;
        TotalRevenueEarned += earned;
        money += earned;
        eggCount = 0;
        NotifyUI();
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
            eggsSold = DailyEggsSold,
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
        DailyEggsSold = 0;
        DailyCropsPlanted = 0;
        DailyBotActions = 0;
    }

    public void ApplyLoadedEconomy(int loadedMoney, int loadedRice, int loadedEggs, int loadedTotalRevenue)
    {
        money = loadedMoney;
        riceCount = Mathf.Max(0, loadedRice);
        eggCount = Mathf.Max(0, loadedEggs);
        TotalRevenueEarned = Mathf.Max(0, loadedTotalRevenue);
        ResetDailyStats();
        NotifyUI();
    }

    public void NotifyExternalChange()
    {
        NotifyUI();
    }

    private void NotifyUI()
    {
        OnDataChanged?.Invoke();
    }
}
