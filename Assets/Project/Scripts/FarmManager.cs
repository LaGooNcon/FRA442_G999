using System;
using UnityEngine;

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

    public bool TrySpendMoney(int amount)
    {
        if (money < amount) return false;
        money -= amount;
        NotifyUI();
        return true;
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
        money += riceCount * riceSellPrice;
        riceCount = 0;
        NotifyUI();
    }

    public void SellAllEggs()
    {
        if (eggCount <= 0) return;
        money += eggCount * eggSellPrice;
        eggCount = 0;
        NotifyUI();
    }

    private void NotifyUI()
    {
        OnDataChanged?.Invoke();
    }
}