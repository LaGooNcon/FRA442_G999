using TMPro;
using UnityEngine;

public class FarmHUD : MonoBehaviour
{
    [Header("Economy & Inventory UI")]
    public TMP_Text moneyText;
    public TMP_Text seedsSummaryText;
    public TMP_Text stockSummaryText;

    [Header("Legacy Optional Fields")]
    public TMP_Text riceText;
    public TMP_Text eggText;
    public TMP_Text sellRiceButtonText;
    public TMP_Text sellEggsButtonText;

    [Header("Day, Market & Goal UI")]
    public TMP_Text dayTimeText;
    public TMP_Text marketPriceText;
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

        if (moneyText != null)
            moneyText.text = $"Money: ${fm.money}";

        if (seedsSummaryText != null)
            seedsSummaryText.text = $"Seeds  R:{fm.riceSeedCount}  C:{fm.cornSeedCount}  D:{fm.durianSeedCount}";

        if (stockSummaryText != null)
            stockSummaryText.text = $"Stock  R:{fm.riceCount}  C:{fm.cornCount}  D:{fm.durianCount}  Egg:{fm.eggCount}  Milk:{fm.milkCount}";

        if (marketPriceText != null)
        {
            var mm = MarketManager.Instance;
            string rT = mm != null ? mm.GetCropTrendSymbol(CropType.Rice) : "";
            string cT = mm != null ? mm.GetCropTrendSymbol(CropType.Corn) : "";
            string dT = mm != null ? mm.GetCropTrendSymbol(CropType.Durian) : "";
            string eT = mm != null ? mm.GetEggTrendSymbol() : "";
            string mT = mm != null ? mm.GetMilkTrendSymbol() : "";
            marketPriceText.text = $"Sell Prices | R:${fm.riceSellPrice}{rT} C:${fm.cornSellPrice}{cT} D:${fm.durianSellPrice}{dT} Egg:${fm.eggSellPrice}{eT} Milk:${fm.milkSellPrice}{mT}";
        }

        if (milestoneText != null && MissionManager.Instance != null)
        {
            milestoneText.text = MissionManager.Instance.GetBannerStatusText();
        }
    }

    private void RefreshDayTime()
    {
        if (dayTimeText == null || DayCycleManager.Instance == null) return;
        dayTimeText.text = $"Day {DayCycleManager.Instance.CurrentDay} | {DayCycleManager.Instance.FormattedTime}";
    }

    public void OnClickSellRice()
    {
        if (DayCycleManager.Instance != null && !DayCycleManager.Instance.IsDayRunning) return;
        FarmManager.Instance?.SellAllRice();
    }

    public void OnClickSellEggs()
    {
        if (DayCycleManager.Instance != null && !DayCycleManager.Instance.IsDayRunning) return;
        FarmManager.Instance?.SellAllEggs();
    }

    public void OnClickSellAllProduce()
    {
        if (DayCycleManager.Instance != null && !DayCycleManager.Instance.IsDayRunning) return;
        FarmManager.Instance?.SellAllProduce();
    }

    public void OnClickShop()
    {
        ShopUI.Instance?.ToggleShop();
    }

    public void OnClickUpgrades()
    {
        UpgradesUI.Instance?.TogglePanel();
    }

    public void OnClickCodeBot()
    {
        BlockCodingUI.Instance?.TogglePanel();
    }

    public void OnClickMenu()
    {
        GameMenuUI.Instance?.ToggleMenu();
    }

    public void OnClickEndDay()
    {
        DayCycleManager.Instance?.EndDayNow();
    }
}
