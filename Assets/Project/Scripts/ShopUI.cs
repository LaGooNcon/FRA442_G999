using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public class SeedShopRowRefs
{
    public TMP_Text titleText;
    public TMP_Text detailText;
    public Button buy1Button;
    public TMP_Text buy1ButtonText;
    public Button buy5Button;
    public TMP_Text buy5ButtonText;
}

[Serializable]
public class ProduceSellRowRefs
{
    public TMP_Text infoText;
    public Button sellButton;
    public TMP_Text sellButtonText;
}

public class ShopUI : MonoBehaviour
{
    public static ShopUI Instance { get; private set; }

    [Header("Panel")]
    public GameObject panelRoot;
    public TMP_Text headerBalanceText;
    public Button closeButton;

    [Header("Left Column: Buy Seeds & Livestock")]
    public SeedShopRowRefs riceSeedRow;
    public SeedShopRowRefs cornSeedRow;
    public SeedShopRowRefs durianSeedRow;

    public TMP_Text cowTitleText;
    public TMP_Text cowDetailText;
    public Button buyCowButton;
    public TMP_Text buyCowButtonText;

    [Header("Right Column: Sell Produce")]
    public ProduceSellRowRefs riceSellRow;
    public ProduceSellRowRefs cornSellRow;
    public ProduceSellRowRefs durianSellRow;
    public ProduceSellRowRefs eggSellRow;
    public ProduceSellRowRefs milkSellRow;
    public Button sellAllProduceButton;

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
            FarmManager.Instance.OnDataChanged -= RefreshShopUI;
        if (ShopManager.Instance != null)
            ShopManager.Instance.OnShopStateChanged -= RefreshShopUI;
        if (MarketManager.Instance != null)
            MarketManager.Instance.OnMarketPricesChanged -= RefreshShopUI;
        if (DayCycleManager.Instance != null)
            DayCycleManager.Instance.OnDayEnded -= HandleDayEnded;
    }

    private void WireButtons()
    {
        if (closeButton != null)
        {
            closeButton.onClick.RemoveAllListeners();
            closeButton.onClick.AddListener(CloseShop);
        }

        WireSeedRow(riceSeedRow, CropType.Rice);
        WireSeedRow(cornSeedRow, CropType.Corn);
        WireSeedRow(durianSeedRow, CropType.Durian);

        if (buyCowButton != null)
        {
            buyCowButton.onClick.RemoveAllListeners();
            buyCowButton.onClick.AddListener(() => ShopManager.Instance?.TryUnlockCowBarn());
        }

        WireSellRow(riceSellRow, () => FarmManager.Instance?.SellAllRice());
        WireSellRow(cornSellRow, () => FarmManager.Instance?.SellAllCorn());
        WireSellRow(durianSellRow, () => FarmManager.Instance?.SellAllDurian());
        WireSellRow(eggSellRow, () => FarmManager.Instance?.SellAllEggs());
        WireSellRow(milkSellRow, () => FarmManager.Instance?.SellAllMilk());

        if (sellAllProduceButton != null)
        {
            sellAllProduceButton.onClick.RemoveAllListeners();
            sellAllProduceButton.onClick.AddListener(() => FarmManager.Instance?.SellAllProduce());
        }
    }

    private static void WireSeedRow(SeedShopRowRefs row, CropType type)
    {
        if (row == null) return;
        if (row.buy1Button != null)
        {
            row.buy1Button.onClick.RemoveAllListeners();
            row.buy1Button.onClick.AddListener(() => FarmManager.Instance?.TryBuySeed(type, 1));
        }
        if (row.buy5Button != null)
        {
            row.buy5Button.onClick.RemoveAllListeners();
            row.buy5Button.onClick.AddListener(() => FarmManager.Instance?.TryBuySeed(type, 5));
        }
    }

    private static void WireSellRow(ProduceSellRowRefs row, Action action)
    {
        if (row == null || row.sellButton == null) return;
        row.sellButton.onClick.RemoveAllListeners();
        row.sellButton.onClick.AddListener(() => action?.Invoke());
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
        if (MarketManager.Instance != null)
        {
            MarketManager.Instance.OnMarketPricesChanged -= RefreshShopUI;
            MarketManager.Instance.OnMarketPricesChanged += RefreshShopUI;
        }
        if (DayCycleManager.Instance != null)
        {
            DayCycleManager.Instance.OnDayEnded -= HandleDayEnded;
            DayCycleManager.Instance.OnDayEnded += HandleDayEnded;
        }
    }

    private void HandleDayEnded(int day) => CloseShop();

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

        UpgradesUI.Instance?.ClosePanel();
        BlockCodingUI.Instance?.ClosePanel();
        PlantPopupUI.Instance?.ClosePopup();

        panelRoot.SetActive(true);
        RefreshShopUI();
    }

    public void CloseShop()
    {
        if (panelRoot != null) panelRoot.SetActive(false);
    }

    public void RefreshShopUI()
    {
        if (panelRoot == null || !panelRoot.activeSelf) return;

        var fm = FarmManager.Instance;
        var sm = ShopManager.Instance;
        var mm = MarketManager.Instance;
        if (fm == null || sm == null) return;

        if (headerBalanceText != null)
            headerBalanceText.text = $"Balance: ${fm.money}";

        UpdateSeedRow(riceSeedRow, CropType.Rice, "15s grow | Feeds Chickens", fm, mm);
        UpdateSeedRow(cornSeedRow, CropType.Corn, "25s grow | Feeds Cows", fm, mm);
        UpdateSeedRow(durianSeedRow, CropType.Durian, "45s grow | High-value fruit", fm, mm);

        // Dairy Cow unlock in Shop
        int cowCost = sm.GetCowUnlockCost();
        if (cowTitleText != null)
            cowTitleText.text = sm.IsCowUnlocked ? "Dairy Cow & Pasture (OWNED)" : "Dairy Cow & Pasture";
        if (cowDetailText != null)
        {
            cowDetailText.text = sm.IsCowUnlocked
                ? "Unlocked! Feed Corn (90s) to produce Milk. Upgrade capacity in Upgrades."
                : "Adds a Dairy Cow Pasture! Eats 1 Corn (lasts 90s) and produces high-value Milk.";
        }
        if (buyCowButton != null && buyCowButtonText != null)
        {
            bool canBuyCow = cowCost > 0 && fm.money >= cowCost;
            buyCowButton.interactable = canBuyCow;
            buyCowButtonText.text = sm.IsCowUnlocked ? "OWNED" : $"Buy (${cowCost})";
            var img = buyCowButton.GetComponent<Image>();
            if (img != null)
            {
                img.color = sm.IsCowUnlocked
                    ? new Color(0.26f, 0.30f, 0.36f, 1f)
                    : (canBuyCow ? new Color(0.18f, 0.65f, 0.34f, 1f) : new Color(0.42f, 0.24f, 0.24f, 1f));
            }
        }

        // Right side: Sell produce rows
        string rTr = mm != null ? mm.GetCropTrendSymbol(CropType.Rice) : "";
        string cTr = mm != null ? mm.GetCropTrendSymbol(CropType.Corn) : "";
        string dTr = mm != null ? mm.GetCropTrendSymbol(CropType.Durian) : "";
        string eTr = mm != null ? mm.GetEggTrendSymbol() : "";
        string mTr = mm != null ? mm.GetMilkTrendSymbol() : "";

        UpdateSellRow(riceSellRow, "Rice (Chicken Feed)", fm.riceCount, fm.riceSellPrice, rTr);
        UpdateSellRow(cornSellRow, "Corn (Cow Feed)", fm.cornCount, fm.cornSellPrice, cTr);
        UpdateSellRow(durianSellRow, "Durian", fm.durianCount, fm.durianSellPrice, dTr);
        UpdateSellRow(eggSellRow, "Eggs", fm.eggCount, fm.eggSellPrice, eTr);
        UpdateSellRow(milkSellRow, "Milk", fm.milkCount, fm.milkSellPrice, mTr);
    }

    private static void UpdateSeedRow(SeedShopRowRefs row, CropType type, string subtitle, FarmManager fm, MarketManager mm)
    {
        if (row == null) return;
        string name = FarmManager.GetCropDisplayName(type);
        int cost = fm.GetSeedCost(type);
        int owned = fm.GetSeedCount(type);
        string trend = mm != null ? mm.GetSeedTrendSymbol(type) : "";

        if (row.titleText != null)
            row.titleText.text = $"{name} Seed  —  ${cost}{trend}   (Owned: {owned})";
        if (row.detailText != null)
            row.detailText.text = subtitle;

        SetBuyBtn(row.buy1Button, row.buy1ButtonText, $"+1 (${cost})", fm.money >= cost);
        SetBuyBtn(row.buy5Button, row.buy5ButtonText, $"+5 (${cost * 5})", fm.money >= cost * 5);
    }

    private static void SetBuyBtn(Button btn, TMP_Text txt, string label, bool affordable)
    {
        if (txt != null) txt.text = label;
        if (btn != null)
        {
            btn.interactable = affordable;
            var img = btn.GetComponent<Image>();
            if (img != null)
            {
                img.color = affordable
                    ? new Color(0.18f, 0.64f, 0.34f, 1f)
                    : new Color(0.38f, 0.24f, 0.24f, 1f);
            }
        }
    }

    private static void UpdateSellRow(ProduceSellRowRefs row, string name, int stock, int unitPrice, string trend)
    {
        if (row == null) return;
        if (row.infoText != null)
        {
            row.infoText.text = $"{name}\nStock: {stock}   |   Today: ${unitPrice}{trend}";
        }
        if (row.sellButton != null && row.sellButtonText != null)
        {
            bool canSell = stock > 0;
            row.sellButton.interactable = canSell;
            row.sellButtonText.text = canSell ? $"Sell (+${stock * unitPrice})" : "Empty";
            var img = row.sellButton.GetComponent<Image>();
            if (img != null)
            {
                img.color = canSell
                    ? new Color(0.78f, 0.48f, 0.14f, 1f)
                    : new Color(0.25f, 0.28f, 0.34f, 1f);
            }
        }
    }
}
