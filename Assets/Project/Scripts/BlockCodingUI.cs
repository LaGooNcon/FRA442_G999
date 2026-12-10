using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BlockCodingUI : MonoBehaviour
{
    public static BlockCodingUI Instance { get; private set; }

    [Header("Panel References")]
    public GameObject panelRoot;
    public TMP_FontAsset uiFont;
    public RectTransform paletteContent;
    public RectTransform programContent;
    public TMP_Text statusText;
    public TMP_Text programHeaderText;
    public Button runStopButton;
    public TMP_Text runStopButtonText;
    public Button presetButton;
    public Button clearButton;
    public Button closeButton;

    private int cachedProgramHash = -1;
    private int cachedRunningIndex = -99;
    private bool cachedIsRunning = false;
    private bool cachedUnlocked = false;
    private bool paletteBuilt = false;

    private readonly List<Image> rowBackgrounds = new List<Image>();
    private readonly List<TMP_Text> rowPointers = new List<TMP_Text>();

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
        WireStaticButtons();
        SubscribeEvents();
        BuildPaletteOnce();
        if (panelRoot != null)
        {
            panelRoot.SetActive(false);
        }
    }

    private void OnDisable()
    {
        if (FarmBotController.Instance != null)
            FarmBotController.Instance.OnBotStateChanged -= RefreshUI;
        if (ShopManager.Instance != null)
            ShopManager.Instance.OnShopStateChanged -= RefreshUI;
        if (DayCycleManager.Instance != null)
            DayCycleManager.Instance.OnDayEnded -= HandleDayEnded;
    }

    private void WireStaticButtons()
    {
        if (closeButton != null)
        {
            closeButton.onClick.RemoveAllListeners();
            closeButton.onClick.AddListener(ClosePanel);
        }
        if (runStopButton != null)
        {
            runStopButton.onClick.RemoveAllListeners();
            runStopButton.onClick.AddListener(OnClickRunOrUnlock);
        }
        if (presetButton != null)
        {
            presetButton.onClick.RemoveAllListeners();
            presetButton.onClick.AddListener(() =>
            {
                cachedProgramHash = -1;
                FarmBotController.Instance?.LoadStarterPreset();
            });
        }
        if (clearButton != null)
        {
            clearButton.onClick.RemoveAllListeners();
            clearButton.onClick.AddListener(() =>
            {
                cachedProgramHash = -1;
                FarmBotController.Instance?.ClearProgram();
            });
        }
    }

    private void SubscribeEvents()
    {
        if (FarmBotController.Instance != null)
        {
            FarmBotController.Instance.OnBotStateChanged -= RefreshUI;
            FarmBotController.Instance.OnBotStateChanged += RefreshUI;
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

    private void HandleDayEnded(int day)
    {
        ClosePanel();
    }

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

        if (ShopUI.Instance != null) ShopUI.Instance.CloseShop();

        BuildPaletteOnce();
        cachedProgramHash = -1;
        panelRoot.SetActive(true);
        RefreshUI();
    }

    public void ClosePanel()
    {
        if (panelRoot != null)
            panelRoot.SetActive(false);
    }

    private void OnClickRunOrUnlock()
    {
        bool unlocked = ShopManager.Instance != null && ShopManager.Instance.IsBotUnlocked;
        if (!unlocked)
        {
            ClosePanel();
            ShopUI.Instance?.OpenShop();
            return;
        }

        FarmBotController.Instance?.ToggleRun();
    }

    private void BuildPaletteOnce()
    {
        if (paletteBuilt || paletteContent == null) return;
        paletteBuilt = true;

        for (int i = paletteContent.childCount - 1; i >= 0; i--)
        {
            Destroy(paletteContent.GetChild(i).gameObject);
        }

        if (uiFont == null) uiFont = TMP_Settings.defaultFontAsset;

        foreach (BlockType bt in BlockCodeHelper.PaletteOrder)
        {
            BlockType captured = bt;
            var btnGo = new GameObject($"Palette_{bt}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(LayoutElement));
            btnGo.transform.SetParent(paletteContent, false);

            var img = btnGo.GetComponent<Image>();
            img.color = BlockCodeHelper.GetBlockColor(bt);

            var le = btnGo.GetComponent<LayoutElement>();
            le.preferredHeight = 44f;
            le.minHeight = 44f;

            var btn = btnGo.GetComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() =>
            {
                cachedProgramHash = -1;
                FarmBotController.Instance?.AddBlock(captured);
            });

            var txtGo = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            txtGo.transform.SetParent(btnGo.transform, false);
            var txt = txtGo.GetComponent<TextMeshProUGUI>();
            txt.font = uiFont;
            txt.text = BlockCodeHelper.GetPaletteLabel(bt);
            txt.fontSize = 18f;
            txt.fontStyle = FontStyles.Bold;
            txt.alignment = TextAlignmentOptions.Left;
            txt.color = Color.white;
            txt.raycastTarget = false;

            var trt = txt.rectTransform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(14f, 0f);
            trt.offsetMax = new Vector2(-10f, 0f);
        }
    }

    public void RefreshUI()
    {
        if (panelRoot == null || !panelRoot.activeSelf) return;

        var bot = FarmBotController.Instance;
        if (bot == null) return;

        bool unlocked = ShopManager.Instance != null && ShopManager.Instance.IsBotUnlocked;

        if (statusText != null)
        {
            statusText.text = $"Status: {bot.StatusMessage}";
        }

        if (programHeaderText != null)
        {
            programHeaderText.text = $"YOUR BOT PROGRAM  ({bot.program.Count}/32 Blocks - Loops Automatically)";
        }

        if (runStopButton != null && runStopButtonText != null)
        {
            var rImg = runStopButton.GetComponent<Image>();
            if (!unlocked)
            {
                runStopButtonText.text = "Unlock Bot in Shop ($100)";
                if (rImg != null) rImg.color = new Color(0.16f, 0.52f, 0.65f, 1f);
            }
            else if (bot.IsRunning)
            {
                runStopButtonText.text = "STOP BOT";
                if (rImg != null) rImg.color = new Color(0.76f, 0.22f, 0.22f, 1f);
            }
            else
            {
                runStopButtonText.text = "RUN BOT";
                if (rImg != null) rImg.color = new Color(0.18f, 0.66f, 0.34f, 1f);
            }
        }

        int newHash = ComputeProgramStructureHash(bot.program);
        if (newHash != cachedProgramHash || unlocked != cachedUnlocked)
        {
            cachedProgramHash = newHash;
            cachedUnlocked = unlocked;
            RebuildProgramRows(bot.program);
            UpdateActiveRowHighlight(bot.program, bot.IsRunning, bot.CurrentBlockIndex);
        }
        else if (cachedRunningIndex != bot.CurrentBlockIndex || cachedIsRunning != bot.IsRunning)
        {
            UpdateActiveRowHighlight(bot.program, bot.IsRunning, bot.CurrentBlockIndex);
        }
    }

    private static int ComputeProgramStructureHash(List<CodeBlockInstruction> list)
    {
        if (list == null) return 0;
        int h = 17;
        for (int i = 0; i < list.Count; i++)
        {
            h = h * 31 + (int)list[i].blockType;
            h = h * 31 + list[i].paramValue;
        }
        return h;
    }

    private void RebuildProgramRows(List<CodeBlockInstruction> blocks)
    {
        if (programContent == null) return;
        if (uiFont == null) uiFont = TMP_Settings.defaultFontAsset;

        for (int i = programContent.childCount - 1; i >= 0; i--)
        {
            Destroy(programContent.GetChild(i).gameObject);
        }
        rowBackgrounds.Clear();
        rowPointers.Clear();

        int[] indents = BlockCodeHelper.ComputeIndentLevels(blocks);

        for (int i = 0; i < blocks.Count; i++)
        {
            int idx = i;
            CodeBlockInstruction instr = blocks[i];
            int indentPx = indents[i] * 26;

            var rowGo = new GameObject($"Row_{i:00}", typeof(RectTransform), typeof(LayoutElement), typeof(HorizontalLayoutGroup));
            rowGo.transform.SetParent(programContent, false);
            var rowLe = rowGo.GetComponent<LayoutElement>();
            rowLe.preferredHeight = 46f;
            rowLe.minHeight = 46f;

            var hlg = rowGo.GetComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(indentPx, 4, 2, 2);
            hlg.spacing = 6f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = true;

            // Colored block body
            var cardGo = new GameObject("BlockBody", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement), typeof(HorizontalLayoutGroup));
            cardGo.transform.SetParent(rowGo.transform, false);
            var cardImg = cardGo.GetComponent<Image>();
            cardImg.color = BlockCodeHelper.GetBlockColor(instr.blockType);
            rowBackgrounds.Add(cardImg);

            var cardLe = cardGo.GetComponent<LayoutElement>();
            cardLe.flexibleWidth = 1f;
            cardLe.preferredWidth = 420f;

            var cardHlg = cardGo.GetComponent<HorizontalLayoutGroup>();
            cardHlg.padding = new RectOffset(10, 10, 4, 4);
            cardHlg.spacing = 8f;
            cardHlg.childAlignment = TextAnchor.MiddleLeft;
            cardHlg.childControlWidth = true;
            cardHlg.childControlHeight = true;
            cardHlg.childForceExpandWidth = false;
            cardHlg.childForceExpandHeight = false;

            // Active line pointer + line number
            var numTxt = CreateSmallText(cardGo.transform, "LineNum", $"{i + 1:00}", 17f, new Color(0.82f, 0.88f, 0.96f), 46f);
            rowPointers.Add(numTxt);

            // Title text
            var titleTxt = CreateSmallText(cardGo.transform, "Title", BlockCodeHelper.GetProgramBaseTitle(instr.blockType), 19f, Color.white, 0f);
            var titleLe = titleTxt.GetComponent<LayoutElement>();
            titleLe.flexibleWidth = 1f;

            // Clickable parameter chip if applicable
            if (BlockCodeHelper.HasParameter(instr.blockType))
            {
                CreateSmallButton(cardGo.transform, "ParamBtn", $"[{BlockCodeHelper.FormatParamChip(instr)}]", new Color(0.08f, 0.10f, 0.15f, 0.85f), 84f, 34f, () =>
                {
                    cachedProgramHash = -1;
                    FarmBotController.Instance?.CycleBlockParam(idx);
                });
            }

            // Up / Down / Delete controls
            CreateSmallButton(rowGo.transform, "UpBtn", "Up", new Color(0.24f, 0.28f, 0.36f, 1f), 48f, 40f, () =>
            {
                cachedProgramHash = -1;
                FarmBotController.Instance?.MoveBlock(idx, -1);
            });

            CreateSmallButton(rowGo.transform, "DownBtn", "Dn", new Color(0.24f, 0.28f, 0.36f, 1f), 48f, 40f, () =>
            {
                cachedProgramHash = -1;
                FarmBotController.Instance?.MoveBlock(idx, 1);
            });

            CreateSmallButton(rowGo.transform, "DelBtn", "X", new Color(0.58f, 0.20f, 0.22f, 1f), 44f, 40f, () =>
            {
                cachedProgramHash = -1;
                FarmBotController.Instance?.RemoveBlockAt(idx);
            });
        }
    }

    private void UpdateActiveRowHighlight(List<CodeBlockInstruction> blocks, bool isRunning, int activeIndex)
    {
        cachedIsRunning = isRunning;
        cachedRunningIndex = activeIndex;

        for (int i = 0; i < rowBackgrounds.Count && i < blocks.Count; i++)
        {
            bool active = isRunning && i == activeIndex;
            Color baseCol = BlockCodeHelper.GetBlockColor(blocks[i].blockType);
            if (rowBackgrounds[i] != null)
            {
                rowBackgrounds[i].color = active
                    ? Color.Lerp(baseCol, new Color(0.35f, 1f, 0.55f, 1f), 0.42f)
                    : baseCol;
            }
            if (i < rowPointers.Count && rowPointers[i] != null)
            {
                rowPointers[i].text = active ? $">{i + 1:00}" : $" {i + 1:00}";
                rowPointers[i].color = active ? new Color(0.55f, 1f, 0.60f) : new Color(0.80f, 0.86f, 0.94f);
            }
        }
    }

    private TMP_Text CreateSmallText(Transform parent, string name, string content, float size, Color color, float prefW)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI), typeof(LayoutElement));
        go.transform.SetParent(parent, false);
        var txt = go.GetComponent<TextMeshProUGUI>();
        txt.font = uiFont;
        txt.text = content;
        txt.fontSize = size;
        txt.fontStyle = FontStyles.Bold;
        txt.alignment = TextAlignmentOptions.Left;
        txt.color = color;
        txt.raycastTarget = false;
        var le = go.GetComponent<LayoutElement>();
        if (prefW > 0f) le.preferredWidth = prefW;
        le.preferredHeight = 34f;
        return txt;
    }

    private Button CreateSmallButton(Transform parent, string name, string label, Color bg, float w, float h, UnityEngine.Events.UnityAction onClick)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(LayoutElement));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.color = bg;
        var le = go.GetComponent<LayoutElement>();
        le.preferredWidth = w;
        le.minWidth = w;
        le.preferredHeight = h;
        var btn = go.GetComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(onClick);

        var tGo = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        tGo.transform.SetParent(go.transform, false);
        var txt = tGo.GetComponent<TextMeshProUGUI>();
        txt.font = uiFont;
        txt.text = label;
        txt.fontSize = 17f;
        txt.fontStyle = FontStyles.Bold;
        txt.alignment = TextAlignmentOptions.Center;
        txt.color = Color.white;
        txt.raycastTarget = false;
        var trt = txt.rectTransform;
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = Vector2.zero;
        trt.offsetMax = Vector2.zero;

        return btn;
    }
}
