using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class GameMenuUI : MonoBehaviour
{
    public static GameMenuUI Instance { get; private set; }

    [Header("Pause / Farm Menu Panel")]
    public GameObject menuPanelRoot;
    public TMP_Text saveInfoText;
    public TMP_Text feedbackText;
    public Button resumeButton;
    public Button saveButton;
    public Button loadButton;
    public Button newGameButton;

    [Header("Tycoon Victory Panel")]
    public GameObject victoryPanelRoot;
    public TMP_Text victoryBodyText;
    public Button keepPlayingButton;
    public Button victoryNewGameButton;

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
        if (menuPanelRoot != null) menuPanelRoot.SetActive(false);
        if (victoryPanelRoot != null) victoryPanelRoot.SetActive(false);
    }

    private void OnDisable()
    {
        if (MissionManager.Instance != null)
            MissionManager.Instance.OnTycoonVictoryAchieved -= ShowVictoryPanel;
        if (SaveManager.Instance != null)
            SaveManager.Instance.OnSaveStateChanged -= RefreshMenuState;
        if (DayCycleManager.Instance != null)
            DayCycleManager.Instance.OnDayEnded -= HandleDayEnded;
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            ToggleMenu();
        }
    }

    private void WireButtons()
    {
        if (resumeButton != null)
        {
            resumeButton.onClick.RemoveAllListeners();
            resumeButton.onClick.AddListener(CloseMenu);
        }
        if (saveButton != null)
        {
            saveButton.onClick.RemoveAllListeners();
            saveButton.onClick.AddListener(OnClickSave);
        }
        if (loadButton != null)
        {
            loadButton.onClick.RemoveAllListeners();
            loadButton.onClick.AddListener(OnClickLoad);
        }
        if (newGameButton != null)
        {
            newGameButton.onClick.RemoveAllListeners();
            newGameButton.onClick.AddListener(OnClickNewGame);
        }
        if (keepPlayingButton != null)
        {
            keepPlayingButton.onClick.RemoveAllListeners();
            keepPlayingButton.onClick.AddListener(CloseVictoryPanel);
        }
        if (victoryNewGameButton != null)
        {
            victoryNewGameButton.onClick.RemoveAllListeners();
            victoryNewGameButton.onClick.AddListener(OnClickNewGame);
        }
    }

    private void SubscribeEvents()
    {
        if (MissionManager.Instance != null)
        {
            MissionManager.Instance.OnTycoonVictoryAchieved -= ShowVictoryPanel;
            MissionManager.Instance.OnTycoonVictoryAchieved += ShowVictoryPanel;
        }
        if (SaveManager.Instance != null)
        {
            SaveManager.Instance.OnSaveStateChanged -= RefreshMenuState;
            SaveManager.Instance.OnSaveStateChanged += RefreshMenuState;
        }
        if (DayCycleManager.Instance != null)
        {
            DayCycleManager.Instance.OnDayEnded -= HandleDayEnded;
            DayCycleManager.Instance.OnDayEnded += HandleDayEnded;
        }
    }

    private void HandleDayEnded(int day)
    {
        if (menuPanelRoot != null && menuPanelRoot.activeSelf)
        {
            menuPanelRoot.SetActive(false);
        }
    }

    public void ToggleMenu()
    {
        if (menuPanelRoot == null) return;
        if (menuPanelRoot.activeSelf) CloseMenu();
        else OpenMenu();
    }

    public void OpenMenu()
    {
        if (DayCycleManager.Instance != null && !DayCycleManager.Instance.IsDayRunning) return;
        if (menuPanelRoot == null) return;

        ShopUI.Instance?.CloseShop();
        UpgradesUI.Instance?.ClosePanel();
        BlockCodingUI.Instance?.ClosePanel();
        PlantPopupUI.Instance?.ClosePopup();

        if (feedbackText != null) feedbackText.text = "";
        menuPanelRoot.SetActive(true);
        Time.timeScale = 0f;
        RefreshMenuState();
    }

    public void CloseMenu()
    {
        if (menuPanelRoot != null)
            menuPanelRoot.SetActive(false);

        if ((victoryPanelRoot == null || !victoryPanelRoot.activeSelf) &&
            (DayCycleManager.Instance == null || DayCycleManager.Instance.IsDayRunning))
        {
            Time.timeScale = 1f;
        }
    }

    public void ShowVictoryPanel()
    {
        if (victoryPanelRoot == null) return;

        ShopUI.Instance?.CloseShop();
        UpgradesUI.Instance?.ClosePanel();
        BlockCodingUI.Instance?.ClosePanel();
        PlantPopupUI.Instance?.ClosePopup();
        if (menuPanelRoot != null) menuPanelRoot.SetActive(false);

        int day = DayCycleManager.Instance != null ? DayCycleManager.Instance.CurrentDay : 1;
        int money = FarmManager.Instance != null ? FarmManager.Instance.money : 1000;
        int sales = FarmManager.Instance != null ? FarmManager.Instance.TotalRevenueEarned : 0;

        if (victoryBodyText != null)
        {
            victoryBodyText.text =
                $"Congratulations, FIBO Engineer!\n\n" +
                $"You modernized Grandpa's farm into a smart 5G automated enterprise and reached ${money} on Day {day} (Total Sales: ${sales})!\n\n" +
                $"You are officially a 5G Farm Tycoon! Keep expanding and optimizing your code in Endless Mode!";
        }

        victoryPanelRoot.SetActive(true);
        Time.timeScale = 0f;
    }

    public void CloseVictoryPanel()
    {
        if (victoryPanelRoot != null)
            victoryPanelRoot.SetActive(false);

        if (DayCycleManager.Instance == null || DayCycleManager.Instance.IsDayRunning)
        {
            Time.timeScale = 1f;
        }
    }

    private void OnClickSave()
    {
        if (SaveManager.Instance != null && SaveManager.Instance.SaveGame())
        {
            if (feedbackText != null) feedbackText.text = "Farm progress & block program saved!";
            RefreshMenuState();
        }
    }

    private void OnClickLoad()
    {
        if (SaveManager.Instance != null && SaveManager.Instance.LoadGame())
        {
            if (feedbackText != null) feedbackText.text = "Loaded saved farm!";
            CloseMenu();
        }
    }

    private void OnClickNewGame()
    {
        SaveManager.Instance?.StartFreshNewGame();
    }

    public void RefreshMenuState()
    {
        if (saveInfoText != null && SaveManager.Instance != null)
        {
            saveInfoText.text = SaveManager.Instance.GetSaveSummaryText();
        }

        bool hasSave = SaveManager.Instance != null && SaveManager.Instance.HasSaveFile();
        if (loadButton != null)
        {
            loadButton.interactable = hasSave;
            var img = loadButton.GetComponent<Image>();
            if (img != null)
            {
                img.color = hasSave
                    ? new Color(0.18f, 0.52f, 0.68f, 1f)
                    : new Color(0.26f, 0.28f, 0.34f, 1f);
            }
        }
    }
}
