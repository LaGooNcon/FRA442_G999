using System;
using UnityEngine;

public class MarketManager : MonoBehaviour
{
    public static MarketManager Instance { get; private set; }

    [Header("Base Seed Prices (Day 1)")]
    public int baseRiceSeedPrice = 5;
    public int baseCornSeedPrice = 14;
    public int baseDurianSeedPrice = 35;

    [Header("Daily Seed Price Ranges (Day 2+)")]
    public int riceSeedMin = 3, riceSeedMax = 8;
    public int cornSeedMin = 10, cornSeedMax = 20;
    public int durianSeedMin = 25, durianSeedMax = 50;

    [Header("Base Produce Sell Prices (Day 1)")]
    public int baseRicePrice = 16;
    public int baseCornPrice = 38;
    public int baseDurianPrice = 95;
    public int baseEggPrice = 25;
    public int baseMilkPrice = 55;

    [Header("Daily Produce Sell Ranges (Day 2+)")]
    public int riceMinPrice = 12, riceMaxPrice = 24;
    public int cornMinPrice = 28, cornMaxPrice = 52;
    public int durianMinPrice = 75, durianMaxPrice = 135;
    public int eggMinPrice = 18, eggMaxPrice = 36;
    public int milkMinPrice = 42, milkMaxPrice = 75;

    public int CurrentRiceSeedPrice { get; private set; }
    public int CurrentCornSeedPrice { get; private set; }
    public int CurrentDurianSeedPrice { get; private set; }
    public int PrevRiceSeedPrice { get; private set; }
    public int PrevCornSeedPrice { get; private set; }
    public int PrevDurianSeedPrice { get; private set; }

    public int CurrentRicePrice { get; private set; }
    public int CurrentCornPrice { get; private set; }
    public int CurrentDurianPrice { get; private set; }
    public int CurrentEggPrice { get; private set; }
    public int CurrentMilkPrice { get; private set; }

    public int PreviousRicePrice { get; private set; }
    public int PreviousCornPrice { get; private set; }
    public int PreviousDurianPrice { get; private set; }
    public int PreviousEggPrice { get; private set; }
    public int PreviousMilkPrice { get; private set; }

    public event Action OnMarketPricesChanged;

    private bool initialized = false;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        ResetToBasePrices();
    }

    private void ResetToBasePrices()
    {
        CurrentRiceSeedPrice = PrevRiceSeedPrice = baseRiceSeedPrice;
        CurrentCornSeedPrice = PrevCornSeedPrice = baseCornSeedPrice;
        CurrentDurianSeedPrice = PrevDurianSeedPrice = baseDurianSeedPrice;

        CurrentRicePrice = PreviousRicePrice = baseRicePrice;
        CurrentCornPrice = PreviousCornPrice = baseCornPrice;
        CurrentDurianPrice = PreviousDurianPrice = baseDurianPrice;
        CurrentEggPrice = PreviousEggPrice = baseEggPrice;
        CurrentMilkPrice = PreviousMilkPrice = baseMilkPrice;
    }

    private void OnEnable()
    {
        SubscribeToDayCycle();
    }

    private void Start()
    {
        SubscribeToDayCycle();
        if (!initialized)
        {
            ApplyPricesToFarmManager();
            initialized = true;
        }
    }

    private void OnDisable()
    {
        if (DayCycleManager.Instance != null)
        {
            DayCycleManager.Instance.OnDayStarted -= HandleDayStarted;
        }
    }

    private void SubscribeToDayCycle()
    {
        if (DayCycleManager.Instance == null) return;
        DayCycleManager.Instance.OnDayStarted -= HandleDayStarted;
        DayCycleManager.Instance.OnDayStarted += HandleDayStarted;
    }

    private void HandleDayStarted(int day)
    {
        initialized = true;
        if (day <= 1)
        {
            ResetToBasePrices();
            ApplyPricesToFarmManager();
            return;
        }

        RollNewDayPrices();
    }

    public void RollNewDayPrices()
    {
        PrevRiceSeedPrice = CurrentRiceSeedPrice;
        PrevCornSeedPrice = CurrentCornSeedPrice;
        PrevDurianSeedPrice = CurrentDurianSeedPrice;

        CurrentRiceSeedPrice = RollDifferentPrice(PrevRiceSeedPrice, riceSeedMin, riceSeedMax);
        CurrentCornSeedPrice = RollDifferentPrice(PrevCornSeedPrice, cornSeedMin, cornSeedMax);
        CurrentDurianSeedPrice = RollDifferentPrice(PrevDurianSeedPrice, durianSeedMin, durianSeedMax);

        PreviousRicePrice = CurrentRicePrice;
        PreviousCornPrice = CurrentCornPrice;
        PreviousDurianPrice = CurrentDurianPrice;
        PreviousEggPrice = CurrentEggPrice;
        PreviousMilkPrice = CurrentMilkPrice;

        CurrentRicePrice = RollDifferentPrice(PreviousRicePrice, riceMinPrice, riceMaxPrice);
        CurrentCornPrice = RollDifferentPrice(PreviousCornPrice, cornMinPrice, cornMaxPrice);
        CurrentDurianPrice = RollDifferentPrice(PreviousDurianPrice, durianMinPrice, durianMaxPrice);
        CurrentEggPrice = RollDifferentPrice(PreviousEggPrice, eggMinPrice, eggMaxPrice);
        CurrentMilkPrice = RollDifferentPrice(PreviousMilkPrice, milkMinPrice, milkMaxPrice);

        ApplyPricesToFarmManager();
    }

    public void ApplyLoadedPrices(int rSeed, int cSeed, int dSeed, int rSell, int cSell, int dSell, int eSell, int mSell)
    {
        CurrentRiceSeedPrice = PrevRiceSeedPrice = Mathf.Max(1, rSeed);
        CurrentCornSeedPrice = PrevCornSeedPrice = Mathf.Max(1, cSeed);
        CurrentDurianSeedPrice = PrevDurianSeedPrice = Mathf.Max(1, dSeed);

        CurrentRicePrice = PreviousRicePrice = Mathf.Max(1, rSell);
        CurrentCornPrice = PreviousCornPrice = Mathf.Max(1, cSell);
        CurrentDurianPrice = PreviousDurianPrice = Mathf.Max(1, dSell);
        CurrentEggPrice = PreviousEggPrice = Mathf.Max(1, eSell);
        CurrentMilkPrice = PreviousMilkPrice = Mathf.Max(1, mSell);

        ApplyPricesToFarmManager();
    }

    private static int RollDifferentPrice(int previous, int minInclusive, int maxInclusive)
    {
        int low = Mathf.Min(minInclusive, maxInclusive);
        int high = Mathf.Max(minInclusive, maxInclusive);
        if (low == high) return low;

        int next = UnityEngine.Random.Range(low, high + 1);
        if (next == previous)
        {
            next = previous < high ? previous + 1 : previous - 1;
        }
        return next;
    }

    private void ApplyPricesToFarmManager()
    {
        if (FarmManager.Instance != null)
        {
            FarmManager.Instance.SetAllMarketPrices(
                CurrentRiceSeedPrice, CurrentCornSeedPrice, CurrentDurianSeedPrice,
                CurrentRicePrice, CurrentCornPrice, CurrentDurianPrice,
                CurrentEggPrice, CurrentMilkPrice
            );
        }

        OnMarketPricesChanged?.Invoke();
    }

    public string GetSeedTrendSymbol(CropType type) => type switch
    {
        CropType.Rice => GetTrendSymbol(CurrentRiceSeedPrice, PrevRiceSeedPrice),
        CropType.Corn => GetTrendSymbol(CurrentCornSeedPrice, PrevCornSeedPrice),
        CropType.Durian => GetTrendSymbol(CurrentDurianSeedPrice, PrevDurianSeedPrice),
        _ => ""
    };

    public string GetCropTrendSymbol(CropType type) => type switch
    {
        CropType.Rice => GetTrendSymbol(CurrentRicePrice, PreviousRicePrice),
        CropType.Corn => GetTrendSymbol(CurrentCornPrice, PreviousCornPrice),
        CropType.Durian => GetTrendSymbol(CurrentDurianPrice, PreviousDurianPrice),
        _ => ""
    };

    public string GetRiceTrendSymbol() => GetTrendSymbol(CurrentRicePrice, PreviousRicePrice);
    public string GetEggTrendSymbol() => GetTrendSymbol(CurrentEggPrice, PreviousEggPrice);
    public string GetMilkTrendSymbol() => GetTrendSymbol(CurrentMilkPrice, PreviousMilkPrice);

    private static string GetTrendSymbol(int current, int previous)
    {
        if (current > previous) return "(+)";
        if (current < previous) return "(-)";
        return "";
    }
}
