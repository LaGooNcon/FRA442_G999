using System;
using UnityEngine;

public class MarketManager : MonoBehaviour
{
    public static MarketManager Instance { get; private set; }

    [Header("Base Prices (Day 1)")]
    public int baseRicePrice = 15;
    public int baseEggPrice = 25;

    [Header("Daily Price Range (Day 2+)")]
    public int riceMinPrice = 10;
    public int riceMaxPrice = 24;
    public int eggMinPrice = 18;
    public int eggMaxPrice = 36;

    public int CurrentRicePrice { get; private set; }
    public int CurrentEggPrice { get; private set; }
    public int PreviousRicePrice { get; private set; }
    public int PreviousEggPrice { get; private set; }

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

        CurrentRicePrice = baseRicePrice;
        CurrentEggPrice = baseEggPrice;
        PreviousRicePrice = baseRicePrice;
        PreviousEggPrice = baseEggPrice;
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
            PreviousRicePrice = baseRicePrice;
            PreviousEggPrice = baseEggPrice;
            CurrentRicePrice = baseRicePrice;
            CurrentEggPrice = baseEggPrice;
            ApplyPricesToFarmManager();
            return;
        }

        RollNewDayPrices();
    }

    public void RollNewDayPrices()
    {
        PreviousRicePrice = CurrentRicePrice;
        PreviousEggPrice = CurrentEggPrice;

        CurrentRicePrice = RollDifferentPrice(PreviousRicePrice, riceMinPrice, riceMaxPrice);
        CurrentEggPrice = RollDifferentPrice(PreviousEggPrice, eggMinPrice, eggMaxPrice);

        ApplyPricesToFarmManager();
    }

    private int RollDifferentPrice(int previous, int minInclusive, int maxInclusive)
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
            FarmManager.Instance.SetMarketPrices(CurrentRicePrice, CurrentEggPrice);
        }

        OnMarketPricesChanged?.Invoke();
    }

    public string GetRiceTrendSymbol() => GetTrendSymbol(CurrentRicePrice, PreviousRicePrice);
    public string GetEggTrendSymbol() => GetTrendSymbol(CurrentEggPrice, PreviousEggPrice);

    private static string GetTrendSymbol(int current, int previous)
    {
        if (current > previous) return "(+)";
        if (current < previous) return "(-)";
        return "";
    }
}
