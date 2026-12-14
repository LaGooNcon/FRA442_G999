using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PlantPopupUI : MonoBehaviour
{
    public static PlantPopupUI Instance { get; private set; }

    [Header("Popup References")]
    public GameObject panelRoot;
    public TMP_Text headerText;

    public TMP_Text riceInfoText;
    public Button plantRiceButton;
    public TMP_Text cornInfoText;
    public Button plantCornButton;
    public TMP_Text durianInfoText;
    public Button plantDurianButton;

    public Button openShopButton;
    public Button closeButton;

    private FarmPlot targetPlot;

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
        if (FarmManager.Instance != null)
            FarmManager.Instance.OnDataChanged += RefreshPopup;
        if (DayCycleManager.Instance != null)
            DayCycleManager.Instance.OnDayEnded += HandleDayEnded;
    }

    private void Start()
    {
        WireButtons();
        if (panelRoot != null) panelRoot.SetActive(false);
    }

    private void OnDisable()
    {
        if (FarmManager.Instance != null)
            FarmManager.Instance.OnDataChanged -= RefreshPopup;
        if (DayCycleManager.Instance != null)
            DayCycleManager.Instance.OnDayEnded -= HandleDayEnded;
    }

    private void WireButtons()
    {
        if (plantRiceButton != null)
        {
            plantRiceButton.onClick.RemoveAllListeners();
            plantRiceButton.onClick.AddListener(() => TryPlantSelected(CropType.Rice));
        }
        if (plantCornButton != null)
        {
            plantCornButton.onClick.RemoveAllListeners();
            plantCornButton.onClick.AddListener(() => TryPlantSelected(CropType.Corn));
        }
        if (plantDurianButton != null)
        {
            plantDurianButton.onClick.RemoveAllListeners();
            plantDurianButton.onClick.AddListener(() => TryPlantSelected(CropType.Durian));
        }
        if (openShopButton != null)
        {
            openShopButton.onClick.RemoveAllListeners();
            openShopButton.onClick.AddListener(() =>
            {
                ClosePopup();
                ShopUI.Instance?.OpenShop();
            });
        }
        if (closeButton != null)
        {
            closeButton.onClick.RemoveAllListeners();
            closeButton.onClick.AddListener(ClosePopup);
        }
    }

    private void HandleDayEnded(int day) => ClosePopup();

    public void OpenForPlot(FarmPlot plot)
    {
        if (plot == null || !plot.IsEmpty()) return;
        if (DayCycleManager.Instance != null && !DayCycleManager.Instance.IsDayRunning) return;

        targetPlot = plot;
        if (panelRoot != null) panelRoot.SetActive(true);
        RefreshPopup();
    }

    public void ClosePopup()
    {
        targetPlot = null;
        if (panelRoot != null) panelRoot.SetActive(false);
    }

    private void TryPlantSelected(CropType crop)
    {
        if (targetPlot == null || !targetPlot.IsEmpty())
        {
            ClosePopup();
            return;
        }

        if (targetPlot.Plant(crop))
        {
            ClosePopup();
        }
        else
        {
            RefreshPopup();
        }
    }

    public void RefreshPopup()
    {
        if (panelRoot == null || !panelRoot.activeSelf) return;
        var fm = FarmManager.Instance;
        if (fm == null) return;

        if (headerText != null && targetPlot != null)
        {
            headerText.text = $"PLANT CROP ON PLOT #{targetPlot.plotIndex}";
        }

        float mult = ShopManager.Instance != null ? ShopManager.Instance.GetCropGrowMultiplier() : 1f;
        int yieldAmt = 1 + (ShopManager.Instance != null ? ShopManager.Instance.GetCropBonusYield() : 0);

        UpdateCropRow(CropType.Rice, riceInfoText, plantRiceButton, fm, mult, yieldAmt);
        UpdateCropRow(CropType.Corn, cornInfoText, plantCornButton, fm, mult, yieldAmt);
        UpdateCropRow(CropType.Durian, durianInfoText, plantDurianButton, fm, mult, yieldAmt);
    }

    private static void UpdateCropRow(CropType crop, TMP_Text info, Button btn, FarmManager fm, float mult, int yieldAmt)
    {
        int seeds = fm.GetSeedCount(crop);
        float sec = Mathf.Max(2f, FarmManager.GetBaseGrowSeconds(crop) * mult);
        int sell = fm.GetCropSellPrice(crop);
        string name = FarmManager.GetCropDisplayName(crop);

        if (info != null)
        {
            info.text = $"{name}   |   Seeds Owned: {seeds}\nGrow: {sec:F0}s  |  Yield: +{yieldAmt}  |  Sell: ${sell}/ea";
        }

        if (btn != null)
        {
            bool canPlant = seeds > 0;
            btn.interactable = canPlant;
            var img = btn.GetComponent<Image>();
            if (img != null)
            {
                img.color = canPlant
                    ? new Color(0.18f, 0.65f, 0.34f, 1f)
                    : new Color(0.35f, 0.24f, 0.24f, 1f);
            }
            var lbl = btn.GetComponentInChildren<TMP_Text>();
            if (lbl != null)
            {
                lbl.text = canPlant ? $"Plant {name}" : "No Seeds";
            }
        }
    }
}
