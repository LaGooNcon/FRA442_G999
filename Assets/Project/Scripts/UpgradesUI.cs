using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public class UpgradeRowRefs
{
    public TMP_Text titleText;
    public TMP_Text descriptionText;
    public Button buyButton;
    public TMP_Text buyButtonText;
}

public class UpgradesUI : MonoBehaviour
{
    public static UpgradesUI Instance { get; private set; }

    [Header("Panel")]
    public GameObject panelRoot;
    public TMP_Text headerBalanceText;
    public Button closeButton;

    [Header("Upgrade Rows")]
    public UpgradeRowRefs plotRow;
    public UpgradeRowRefs cropRow;
    public UpgradeRowRefs coopRow;
    public UpgradeRowRefs cowRow;
    public UpgradeRowRefs botUnlockRow;
    public UpgradeRowRefs botUpgradeRow;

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
        WireButtons();
        SubscribeEvents();
        if (panelRoot != null) panelRoot.SetActive(false);
    }

    private void OnDisable()
    {
        if (FarmManager.Instance != null)
            FarmManager.Instance.OnDataChanged -= RefreshUI;
        if (ShopManager.Instance != null)
            ShopManager.Instance.OnShopStateChanged -= RefreshUI;
        if (DayCycleManager.Instance != null)
            DayCycleManager.Instance.OnDayEnded -= HandleDayEnded;
    }

    private void WireButtons()
    {
        if (closeButton != null)
        {
            closeButton.onClick.RemoveAllListeners();
            closeButton.onClick.AddListener(ClosePanel);
        }

        WireRow(plotRow, () => ShopManager.Instance?.TryBuyNextPlot());
        WireRow(cropRow, () => ShopManager.Instance?.TryBuyCropUpgrade());
        WireRow(coopRow, () => ShopManager.Instance?.TryBuyCoopUpgrade());
        WireRow(cowRow, () => ShopManager.Instance?.TryBuyCowUpgrade());
        WireRow(botUnlockRow, () => ShopManager.Instance?.TryUnlockBot());
        WireRow(botUpgradeRow, () => ShopManager.Instance?.TryBuyBotUpgrade());
    }

    private static void WireRow(UpgradeRowRefs row, Action onClick)
    {
        if (row == null || row.buyButton == null) return;
        row.buyButton.onClick.RemoveAllListeners();
        row.buyButton.onClick.AddListener(() => onClick?.Invoke());
    }

    private void SubscribeEvents()
    {
        if (FarmManager.Instance != null)
        {
            FarmManager.Instance.OnDataChanged -= RefreshUI;
            FarmManager.Instance.OnDataChanged += RefreshUI;
        }
        if (ShopManager.Instance != null)
        {
            ShopManager.Instance.OnShopStateChanged -= RefreshUI;
            ShopManager.Instance.OnShopStateChanged += RefreshUI;
        }
        if (DayCycleManager.Instance != null)
        {
            DayCycleManager.Instance.OnDayEnded -= HandleDayEnded;
            DayCycleManager.Instance.OnDayEnded += HandleDayEnded;
        }
    }

    private void HandleDayEnded(int day) => ClosePanel();

    public void TogglePanel()
    {
        if (panelRoot == null) return;
        if (panelRoot.activeSelf) ClosePanel();
        else OpenPanel();
    }

    public void OpenPanel()
    {
        if (DayCycleManager.Instance != null && !DayCycleManager.Instance.IsDayRunning) return;
        if (panelRoot == null) return;

        ShopUI.Instance?.CloseShop();
        BlockCodingUI.Instance?.ClosePanel();
        PlantPopupUI.Instance?.ClosePopup();

        panelRoot.SetActive(true);
        RefreshUI();
    }

    public void ClosePanel()
    {
        if (panelRoot != null) panelRoot.SetActive(false);
    }

    public void RefreshUI()
    {
        if (panelRoot == null || !panelRoot.activeSelf) return;

        var fm = FarmManager.Instance;
        var sm = ShopManager.Instance;
        if (fm == null || sm == null) return;

        if (headerBalanceText != null)
            headerBalanceText.text = $"Balance: ${fm.money}";

        int plotCost = sm.GetNextPlotCost();
        UpdateRow(
            plotRow,
            $"Expand Farm Plots  ({sm.UnlockedPlotCount}/{sm.MaxPlotCount} Plots)",
            sm.UnlockedPlotCount >= sm.MaxPlotCount
                ? "All 6 crop plots unlocked across both fields."
                : $"Unlock Plot #{sm.UnlockedPlotCount + 1} for growing Rice, Corn, or Durian.",
            plotCost, fm.money,
            sm.UnlockedPlotCount >= sm.MaxPlotCount ? "MAXED" : $"Unlock (${plotCost})"
        );

        int cropCost = sm.GetNextCropUpgradeCost();
        int yieldAmt = 1 + sm.GetCropBonusYield();
        int speedPct = Mathf.RoundToInt((1f - sm.GetCropGrowMultiplier()) * 100f);
        UpdateRow(
            cropRow,
            $"5G Smart Irrigation  (Lv.{sm.CropUpgradeLevel}/{ShopManager.MaxCropLevel})",
            $"All crops grow {speedPct}% faster and yield +{yieldAmt} produce per harvest.",
            cropCost, fm.money,
            sm.CropUpgradeLevel >= ShopManager.MaxCropLevel ? "MAXED" : $"Upgrade (${cropCost})"
        );

        int coopCost = sm.GetNextCoopUpgradeCost();
        float eggSec = sm.chickenCoop != null ? sm.chickenCoop.EffectiveSecondsPerEgg : 4f;
        int eggMax = sm.chickenCoop != null ? sm.chickenCoop.EffectiveMaxEggs : 10;
        int hens = sm.chickenCoop != null ? sm.chickenCoop.TotalChickenCount : 3;
        UpdateRow(
            coopRow,
            $"Modern Chicken Coop  (Lv.{sm.CoopUpgradeLevel}/{ShopManager.MaxCoopLevel})",
            $"Current: {hens} hens, 1 egg/{eggSec:F1}s (when fed Rice), max {eggMax} eggs.",
            coopCost, fm.money,
            sm.CoopUpgradeLevel >= ShopManager.MaxCoopLevel ? "MAXED" : $"Upgrade (${coopCost})"
        );

        int cowUpCost = sm.GetNextCowUpgradeCost();
        float milkSec = sm.cowBarn != null ? sm.cowBarn.EffectiveSecondsPerMilk : 6f;
        int milkMax = sm.cowBarn != null ? sm.cowBarn.EffectiveMaxMilk : 8;
        int cows = sm.cowBarn != null ? sm.cowBarn.TotalCowCount : 0;
        string cowBtn = !sm.IsCowUnlocked
            ? "Buy in Shop"
            : (sm.CowUpgradeLevel >= ShopManager.MaxCowLevel ? "MAXED" : $"Upgrade (${cowUpCost})");
        UpdateRow(
            cowRow,
            $"Modern Cow Barn  (Lv.{sm.CowUpgradeLevel}/{ShopManager.MaxCowLevel})",
            !sm.IsCowUnlocked
                ? "Buy Dairy Cow & Pasture in Shop ($180) first to unlock milk production."
                : $"Current: {cows} cows, 1 milk/{milkSec:F1}s (when fed Corn), max {milkMax} milk.",
            cowUpCost, fm.money,
            cowBtn
        );

        int botCost = sm.GetBotUnlockCost();
        UpdateRow(
            botUnlockRow,
            sm.IsBotUnlocked ? "FIBO Farm Bot 5G  (UNLOCKED)" : "FIBO Farm Bot 5G  (Automation)",
            sm.IsBotUnlocked
                ? "Unlocked! Click 'Code Bot' to snap Lego/KidBright blocks together."
                : "Unlocks autonomous 5G drone & drag-and-drop Lego/KidBright Block Coding.",
            botCost, fm.money,
            sm.IsBotUnlocked ? "OWNED" : $"Unlock (${botCost})"
        );

        int botUpCost = sm.GetNextBotUpgradeCost();
        string botBtn = !sm.IsBotUnlocked
            ? "Need Bot"
            : (sm.BotUpgradeLevel >= ShopManager.MaxBotLevel ? "MAXED" : $"Upgrade (${botUpCost})");
        UpdateRow(
            botUpgradeRow,
            $"Bot 5G Overclock  (Lv.{sm.BotUpgradeLevel}/{ShopManager.MaxBotLevel})",
            $"Faster drone flight ({sm.GetBotMoveSpeed():F0} u/s) and lower power usage per task.",
            botUpCost, fm.money,
            botBtn
        );
    }

    private static void UpdateRow(UpgradeRowRefs row, string title, string desc, int cost, int money, string btnLabel)
    {
        if (row == null) return;
        if (row.titleText != null) row.titleText.text = title;
        if (row.descriptionText != null) row.descriptionText.text = desc;
        if (row.buyButtonText != null) row.buyButtonText.text = btnLabel;

        bool canBuy = cost >= 0 && money >= cost;
        if (row.buyButton != null)
        {
            row.buyButton.interactable = canBuy;
            var img = row.buyButton.GetComponent<Image>();
            if (img != null)
            {
                img.color = cost < 0
                    ? new Color(0.26f, 0.30f, 0.36f, 1f)
                    : (canBuy ? new Color(0.18f, 0.65f, 0.34f, 1f) : new Color(0.40f, 0.24f, 0.24f, 1f));
            }
        }
    }
}
