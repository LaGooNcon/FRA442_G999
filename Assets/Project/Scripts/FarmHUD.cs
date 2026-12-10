using TMPro;
using UnityEngine;

public class FarmHUD : MonoBehaviour
{
    [Header("Economy UI")]
    public TMP_Text moneyText;
    public TMP_Text riceText;
    public TMP_Text eggText;

    [Header("Day, Market & Goal UI")]
    public TMP_Text dayTimeText;
    public TMP_Text marketPriceText;
    public TMP_Text sellRiceButtonText;
    public TMP_Text sellEggsButtonText;
    public TMP_Text milestoneText;

    private void OnEnable()
    {
        SubscribeAll();
    }

    private void Start()
    {
        SubscribeAll();
    }

    private void OnDisable()
    {
        if (FarmManager.Instance != null)
            FarmManager.Instance.OnDataChanged -= RefreshUI;
        if (DayCycleManager.Instance != null)
            DayCycleManager.Instance.OnTimeUpdated -= RefreshDayTime;
        if (MarketManager.Instance != null)
            MarketManager.Instance.OnMarketPricesChanged -= RefreshUI;
        if (MissionManager.Instance != null)
            MissionManager.Instance.OnMissionChanged -= RefreshUI;
    }

    private void SubscribeAll()
    {
        if (FarmManager.Instance != null)
        {
            FarmManager.Instance.OnDataChanged -= RefreshUI;
            FarmManager.Instance.OnDataChanged += RefreshUI;
        }

        if (DayCycleManager.Instance != null)
        {
            DayCycleManager.Instance.OnTimeUpdated -= RefreshDayTime;
            DayCycleManager.Instance.OnTimeUpdated += RefreshDayTime;
        }

        if (MarketManager.Instance != null)
        {
            MarketManager.Instance.OnMarketPricesChanged -= RefreshUI;
            MarketManager.Instance.OnMarketPricesChanged += RefreshUI;
        }

        if (MissionManager.Instance != null)
        {
            MissionManager.Instance.OnMissionChanged -= RefreshUI;
            MissionManager.Instance.OnMissionChanged += RefreshUI;
        }

        RefreshUI();
        RefreshDayTime();
    }

    public void RefreshUI()
    {
        var fm = FarmManager.Instance;
        if (fm == null) return;

        if (moneyText != null) moneyText.text = $"Money: ${fm.money}";
        if (riceText != null) riceText.text = $"Rice: {fm.riceCount}";
        if (eggText != null) eggText.text = $"Eggs: {fm.eggCount}";

        if (sellRiceButtonText != null)
            sellRiceButtonText.text = $"Sell Rice (${fm.riceSellPrice})";
        if (sellEggsButtonText != null)
            sellEggsButtonText.text = $"Sell Eggs (${fm.eggSellPrice})";

        if (marketPriceText != null)
        {
            string riceTrend = MarketManager.Instance != null ? MarketManager.Instance.GetRiceTrendSymbol() : "";
            string eggTrend = MarketManager.Instance != null ? MarketManager.Instance.GetEggTrendSymbol() : "";
            marketPriceText.text = $"Market  |  Rice: ${fm.riceSellPrice}{riceTrend}   Egg: ${fm.eggSellPrice}{eggTrend}";
        }

        if (milestoneText != null && MissionManager.Instance != null)
        {
            milestoneText.text = MissionManager.Instance.GetBannerStatusText();
        }
    }

    private void RefreshDayTime()
    {
        if (dayTimeText == null || DayCycleManager.Instance == null) return;
        dayTimeText.text = $"Day {DayCycleManager.Instance.CurrentDay}  |  {DayCycleManager.Instance.FormattedTime}";
    }

    public void OnClickSellRice()
    {
        if (DayCycleManager.Instance != null && !DayCycleManager.Instance.IsDayRunning) return;
        if (FarmManager.Instance != null)
            FarmManager.Instance.SellAllRice();
    }

    public void OnClickSellEggs()
    {
        if (DayCycleManager.Instance != null && !DayCycleManager.Instance.IsDayRunning) return;
        if (FarmManager.Instance != null)
            FarmManager.Instance.SellAllEggs();
    }

    public void OnClickShop()
    {
        if (ShopUI.Instance != null)
            ShopUI.Instance.ToggleShop();
    }

    public void OnClickCodeBot()
    {
        if (BlockCodingUI.Instance != null)
            BlockCodingUI.Instance.TogglePanel();
    }

    public void OnClickMenu()
    {
        if (GameMenuUI.Instance != null)
            GameMenuUI.Instance.ToggleMenu();
    }

    public void OnClickEndDay()
    {
        if (DayCycleManager.Instance != null)
            DayCycleManager.Instance.EndDayNow();
    }
}
