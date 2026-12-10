using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public class ShopItemRowRefs
{
    public TMP_Text titleText;
    public TMP_Text descriptionText;
    public Button buyButton;
    public TMP_Text buyButtonText;
}

public class ShopUI : MonoBehaviour
{
    public static ShopUI Instance { get; private set; }

    [Header("Panel")]
    public GameObject panelRoot;
    public TMP_Text headerBalanceText;
    public Button closeButton;

    [Header("Upgrade Rows")]
    public ShopItemRowRefs plotRow;
    public ShopItemRowRefs cropRow;
    public ShopItemRowRefs coopRow;
    public ShopItemRowRefs botUnlockRow;
    public ShopItemRowRefs botUpgradeRow;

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
        if (panelRoot != null)
        {
            panelRoot.SetActive(false);
        }
    }

    private void OnDisable()
    {
        if (FarmManager.Instance != null)
            FarmManager.Instance.OnDataChanged -= RefreshShopUI;
        if (ShopManager.Instance != null)
            ShopManager.Instance.OnShopStateChanged -= RefreshShopUI;
        if (DayCycleManager.Instance != null)
            DayCycleManager.Instance.OnDayEnded -= HandleDayEnded;
    }

    private void WireButtons()
    {
        if (closeButton != null)
        {
            closeButton.onClick.RemoveListener(CloseShop);
            closeButton.onClick.AddListener(CloseShop);
        }

        WireRowButton(plotRow, () => ShopManager.Instance?.TryBuyNextPlot());
        WireRowButton(cropRow, () => ShopManager.Instance?.TryBuyCropUpgrade());
        WireRowButton(coopRow, () => ShopManager.Instance?.TryBuyCoopUpgrade());
        WireRowButton(botUnlockRow, () => ShopManager.Instance?.TryUnlockBot());
        WireRowButton(botUpgradeRow, () => ShopManager.Instance?.TryBuyBotUpgrade());
    }

    private static void WireRowButton(ShopItemRowRefs row, Action onClick)
    {
        if (row == null || row.buyButton == null) return;
        row.buyButton.onClick.RemoveAllListeners();
        row.buyButton.onClick.AddListener(() => onClick?.Invoke());
    }

    private void SubscribeEvents()
    {
        if (FarmManager.Instance != null)
        {
            FarmManager.Instance.OnDataChanged -= RefreshShopUI;
            FarmManager.Instance.OnDataChanged += RefreshShopUI;
        }
        if (ShopManager.Instance != null)
        {
            ShopManager.Instance.OnShopStateChanged -= RefreshShopUI;
            ShopManager.Instance.OnShopStateChanged += RefreshShopUI;
        }
        if (DayCycleManager.Instance != null)
        {
            DayCycleManager.Instance.OnDayEnded -= HandleDayEnded;
            DayCycleManager.Instance.OnDayEnded += HandleDayEnded;
        }
    }

    private void HandleDayEnded(int day)
    {
        CloseShop();
    }

    public void ToggleShop()
    {
        if (panelRoot == null) return;
        if (panelRoot.activeSelf) CloseShop();
        else OpenShop();
    }

    public void OpenShop()
    {
        if (DayCycleManager.Instance != null && !DayCycleManager.Instance.IsDayRunning) return;
        if (panelRoot == null) return;
        panelRoot.SetActive(true);
        RefreshShopUI();
    }

    public void CloseShop()
    {
        if (panelRoot != null)
        {
            panelRoot.SetActive(false);
        }
    }

    public void RefreshShopUI()
    {
        if (panelRoot == null || !panelRoot.activeSelf) return;

        var fm = FarmManager.Instance;
        var sm = ShopManager.Instance;
        if (fm == null || sm == null) return;

        if (headerBalanceText != null)
        {
            headerBalanceText.text = $"Balance: ${fm.money}";
        }

        // 1. Expand Rice Field
        int plotCost = sm.GetNextPlotCost();
        UpdateRow(
            plotRow,
            $"Expand Rice Field  ({sm.UnlockedPlotCount}/{sm.MaxPlotCount} Plots)",
            sm.UnlockedPlotCount >= sm.MaxPlotCount
                ? "All 6 rice plots unlocked across both farm fields."
                : $"Unlock Plot #{sm.UnlockedPlotCount + 1} so you and your bot can grow more rice.",
            plotCost,
            fm.money,
            sm.UnlockedPlotCount >= sm.MaxPlotCount ? "MAXED" : $"Buy (${plotCost})"
        );

        // 2. Smart Seeds & Irrigation
        int cropCost = sm.GetNextCropUpgradeCost();
        float curDur = 5f * sm.GetCropGrowMultiplier();
        int curYield = 1 + sm.GetCropBonusYield();
        UpdateRow(
            cropRow,
            $"5G Irrigation & Seeds  (Lv.{sm.CropUpgradeLevel}/{ShopManager.MaxCropLevel})",
            $"Current: {curDur:F1}s grow time, +{curYield} rice/harvest. Upgrades speed & yield.",
            cropCost,
            fm.money,
            sm.CropUpgradeLevel >= ShopManager.MaxCropLevel ? "MAXED" : $"Upgrade (${cropCost})"
        );

        // 3. Modern Chicken Coop
        int coopCost = sm.GetNextCoopUpgradeCost();
        float eggSec = sm.chickenCoop != null ? sm.chickenCoop.EffectiveSecondsPerEgg : 3f;
        int eggMax = sm.chickenCoop != null ? sm.chickenCoop.EffectiveMaxEggs : 10;
        int hens = sm.chickenCoop != null ? sm.chickenCoop.TotalChickenCount : 3;
        UpdateRow(
            coopRow,
            $"Modern Chicken Coop  (Lv.{sm.CoopUpgradeLevel}/{ShopManager.MaxCoopLevel})",
            $"Current: {hens} hens, 1 egg/{eggSec:F1}s, max {eggMax} eggs stored.",
            coopCost,
            fm.money,
            sm.CoopUpgradeLevel >= ShopManager.MaxCoopLevel ? "MAXED" : $"Upgrade (${coopCost})"
        );

        // 4. FIBO Farm Bot 5G Unlock
        int botCost = sm.GetBotUnlockCost();
        UpdateRow(
            botUnlockRow,
            sm.IsBotUnlocked ? "FIBO Farm Bot 5G  (UNLOCKED)" : "FIBO Farm Bot 5G  (Automation)",
            sm.IsBotUnlocked
                ? "Ready! Click 'Code Bot' on the top bar to program automatic farming."
                : "Unlocks the programmable FIBO drone & Block Code Editor for hands-free farming.",
            botCost,
            fm.money,
            sm.IsBotUnlocked ? "OWNED" : $"Unlock (${botCost})"
        );

        // 5. Bot Overclock
        int botUpCost = sm.GetNextBotUpgradeCost();
        string botBtnLabel = !sm.IsBotUnlocked
            ? "Need Bot"
            : (sm.BotUpgradeLevel >= ShopManager.MaxBotLevel ? "MAXED" : $"Upgrade (${botUpCost})");
        UpdateRow(
            botUpgradeRow,
            $"Bot 5G Overclock  (Lv.{sm.BotUpgradeLevel}/{ShopManager.MaxBotLevel})",
            $"Faster drone movement ({sm.GetBotMoveSpeed():F0} u/s) and lower power cost per action.",
            botUpCost,
            fm.money,
            botBtnLabel
        );
    }

    private static void UpdateRow(ShopItemRowRefs row, string title, string desc, int cost, int money, string btnLabel)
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
                    ? new Color(0.28f, 0.32f, 0.38f, 1f)
                    : (canBuy ? new Color(0.18f, 0.65f, 0.34f, 1f) : new Color(0.42f, 0.25f, 0.25f, 1f));
            }
        }
    }
}
