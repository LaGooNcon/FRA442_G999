using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class BlockCodingUI : MonoBehaviour
{
    public static BlockCodingUI Instance { get; private set; }

    [Header("Panel & Theme")]
    public GameObject panelRoot;
    public TMP_FontAsset uiFont;
    public Sprite legoBlockSprite;

    [Header("Workspace & Drop Zones")]
    public RectTransform paletteContent;
    public RectTransform programViewport;
    public RectTransform programContent;
    public RectTransform trashDropZone;
    public TMP_Text trashLabelText;

    [Header("Controls & Status")]
    public TMP_Text statusText;
    public TMP_Text programHeaderText;
    public Button runStopButton;
    public TMP_Text runStopButtonText;
    public Button presetButton;
    public Button clearButton;
    public Button closeButton;

    private Canvas parentCanvas;
    private RectTransform ghostRect;
    private Image ghostImage;
    private TMP_Text ghostText;
    private RectTransform snapLineRect;

    private readonly List<RectTransform> workspaceRowRects = new List<RectTransform>();
    private readonly List<Image> rowBackgrounds = new List<Image>();
    private readonly List<TMP_Text> rowPointers = new List<TMP_Text>();

    private int cachedProgramHash = -1;
    private int cachedRunningIndex = -99;
    private bool cachedIsRunning = false;
    private bool cachedUnlocked = false;
    private bool paletteBuilt = false;

    private const int MaxBlocks = 40;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        parentCanvas = GetComponentInParent<Canvas>();
    }

    private void OnEnable()
    {
        SubscribeEvents();
    }

    private void Start()
    {
        WireStaticButtons();
        SubscribeEvents();
        EnsureDragVisuals();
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
        UpgradesUI.Instance?.ClosePanel();
        PlantPopupUI.Instance?.ClosePopup();

        EnsureDragVisuals();
        BuildPaletteOnce();
        cachedProgramHash = -1;
        panelRoot.SetActive(true);
        RefreshUI();
    }

    public void ClosePanel()
    {
        HideDragVisuals();
        if (panelRoot != null) panelRoot.SetActive(false);
    }

    private void OnClickRunOrUnlock()
    {
        bool unlocked = ShopManager.Instance != null && ShopManager.Instance.IsBotUnlocked;
        if (!unlocked)
        {
            ClosePanel();
            UpgradesUI.Instance?.OpenPanel();
            return;
        }
        FarmBotController.Instance?.ToggleRun();
    }

    private void EnsureDragVisuals()
    {
        if (panelRoot == null) return;
        if (uiFont == null) uiFont = TMP_Settings.defaultFontAsset;

        if (ghostRect == null)
        {
            var gGo = new GameObject("DraggingLegoGhost", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
            gGo.transform.SetParent(panelRoot.transform, false);
            ghostRect = gGo.GetComponent<RectTransform>();
            ghostRect.sizeDelta = new Vector2(310f, 52f);
            ghostImage = gGo.GetComponent<Image>();
            ApplyLegoSprite(ghostImage);

            var cg = gGo.GetComponent<CanvasGroup>();
            cg.alpha = 0.92f;
            cg.blocksRaycasts = false;
            cg.interactable = false;

            var tGo = new GameObject("GhostText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            tGo.transform.SetParent(gGo.transform, false);
            ghostText = tGo.GetComponent<TextMeshProUGUI>();
            ghostText.font = uiFont;
            ghostText.fontSize = 18f;
            ghostText.fontStyle = FontStyles.Bold;
            ghostText.alignment = TextAlignmentOptions.Left;
            ghostText.color = Color.white;
            ghostText.raycastTarget = false;
            var trt = ghostText.rectTransform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(18f, 6f);
            trt.offsetMax = new Vector2(-12f, -6f);

            gGo.SetActive(false);
        }

        if (snapLineRect == null && programViewport != null)
        {
            var sGo = new GameObject("SnapDropIndicator", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            sGo.transform.SetParent(panelRoot.transform, false);
            snapLineRect = sGo.GetComponent<RectTransform>();
            snapLineRect.sizeDelta = new Vector2(560f, 6f);
            var sImg = sGo.GetComponent<Image>();
            sImg.color = new Color(0.35f, 1f, 0.95f, 0.96f);
            sImg.raycastTarget = false;
            sGo.SetActive(false);
        }
    }

    private void HideDragVisuals()
    {
        if (ghostRect != null) ghostRect.gameObject.SetActive(false);
        if (snapLineRect != null) snapLineRect.gameObject.SetActive(false);
        if (trashDropZone != null)
        {
            var img = trashDropZone.GetComponent<Image>();
            if (img != null) img.color = new Color(0.34f, 0.16f, 0.18f, 0.95f);
        }
        if (trashLabelText != null)
        {
            trashLabelText.text = "TRASH BIN  —  Drag Block Here to Remove";
        }
    }

    private void ApplyLegoSprite(Image img)
    {
        if (img == null) return;
        if (legoBlockSprite != null)
        {
            img.sprite = legoBlockSprite;
            img.type = Image.Type.Sliced;
        }
    }

    // --- Drag and Drop Handlers ---
    public void HandleBeginBlockDrag(DraggableLegoBlock source, PointerEventData eventData)
    {
        EnsureDragVisuals();
        if (ghostRect == null) return;

        BlockType bt = source.isPaletteSource
            ? source.paletteBlockType
            : (FarmBotController.Instance != null && source.programIndex >= 0 && source.programIndex < FarmBotController.Instance.program.Count
                ? FarmBotController.Instance.program[source.programIndex].blockType
                : BlockType.WaitSeconds);

        ghostImage.color = BlockCodeHelper.GetBlockColor(bt);
        ghostText.text = source.isPaletteSource
            ? BlockCodeHelper.GetPaletteLabel(bt)
            : BlockCodeHelper.GetProgramBaseTitle(bt);

        ghostRect.SetAsLastSibling();
        ghostRect.gameObject.SetActive(true);
        HandleBlockDrag(eventData);
    }

    public void HandleBlockDrag(PointerEventData eventData)
    {
        if (ghostRect == null || !ghostRect.gameObject.activeSelf) return;
        Camera uiCam = parentCanvas != null && parentCanvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? parentCanvas.worldCamera
            : null;

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
            panelRoot.transform as RectTransform, eventData.position, uiCam, out Vector2 localPt))
        {
            ghostRect.anchoredPosition = localPt;
        }

        bool overTrash = IsScreenPointOver(trashDropZone, eventData.position, uiCam);
        bool overWorkspace = !overTrash && IsScreenPointOver(programViewport, eventData.position, uiCam);

        if (trashDropZone != null)
        {
            var img = trashDropZone.GetComponent<Image>();
            if (img != null)
            {
                img.color = overTrash
                    ? new Color(0.86f, 0.20f, 0.22f, 1f)
                    : new Color(0.34f, 0.16f, 0.18f, 0.95f);
            }
        }

        if (snapLineRect != null)
        {
            if (overWorkspace)
            {
                int insertIdx = CalculateDropInsertIndex(eventData.position, uiCam, out Vector2 snapLocalPos);
                snapLineRect.anchoredPosition = snapLocalPos;
                snapLineRect.SetAsLastSibling();
                ghostRect.SetAsLastSibling();
                snapLineRect.gameObject.SetActive(insertIdx >= 0);
            }
            else
            {
                snapLineRect.gameObject.SetActive(false);
            }
        }
    }

    public void HandleEndBlockDrag(DraggableLegoBlock source, PointerEventData eventData)
    {
        Camera uiCam = parentCanvas != null && parentCanvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? parentCanvas.worldCamera
            : null;

        bool overTrash = IsScreenPointOver(trashDropZone, eventData.position, uiCam);
        bool overPalette = IsScreenPointOver(paletteContent != null ? paletteContent.parent as RectTransform : null, eventData.position, uiCam);
        bool overWorkspace = !overTrash && IsScreenPointOver(programViewport, eventData.position, uiCam);

        var bot = FarmBotController.Instance;
        if (bot != null)
        {
            if (source.isPaletteSource)
            {
                if (overWorkspace)
                {
                    int insertIdx = CalculateDropInsertIndex(eventData.position, uiCam, out _);
                    InsertNewBlockFromPalette(source.paletteBlockType, insertIdx);
                }
            }
            else
            {
                // Dragged an existing block from the workspace
                if (overTrash || overPalette)
                {
                    cachedProgramHash = -1;
                    bot.RemoveBlockAt(source.programIndex);
                }
                else if (overWorkspace)
                {
                    int insertIdx = CalculateDropInsertIndex(eventData.position, uiCam, out _);
                    MoveBlockToInsertSlot(source.programIndex, insertIdx);
                }
            }
        }

        HideDragVisuals();
    }

    public void QuickAddFromPalette(BlockType bt)
    {
        var bot = FarmBotController.Instance;
        if (bot == null) return;
        InsertNewBlockFromPalette(bt, bot.program.Count);
    }

    public void InsertNewBlockFromPalette(BlockType bt, int insertIndex)
    {
        var bot = FarmBotController.Instance;
        if (bot == null) return;

        int needed = BlockCodeHelper.IsCondition(bt) ? 2 : 1;
        if (bot.program.Count + needed > MaxBlocks)
        {
            return;
        }

        cachedProgramHash = -1;
        int clamped = Mathf.Clamp(insertIndex, 0, bot.program.Count);
        bot.InsertBlockAt(clamped, new CodeBlockInstruction(bt));

        // KidBright / Scratch C-Block behavior: dropping an IF block automatically brings its matching END IF jaw!
        if (BlockCodeHelper.IsCondition(bt))
        {
            bot.InsertBlockAt(clamped + 1, new CodeBlockInstruction(BlockType.EndIf));
        }
    }

    public void MoveBlockToInsertSlot(int fromIndex, int targetInsertSlot)
    {
        var bot = FarmBotController.Instance;
        if (bot == null || fromIndex < 0 || fromIndex >= bot.program.Count) return;
        if (targetInsertSlot == fromIndex || targetInsertSlot == fromIndex + 1) return;

        cachedProgramHash = -1;
        bot.MoveBlockToSlot(fromIndex, targetInsertSlot);
    }

    private static bool IsScreenPointOver(RectTransform rt, Vector2 screenPos, Camera uiCam)
    {
        return rt != null && RectTransformUtility.RectangleContainsScreenPoint(rt, screenPos, uiCam);
    }

    private int CalculateDropInsertIndex(Vector2 screenPos, Camera uiCam, out Vector2 snapLinePanelLocalPos)
    {
        snapLinePanelLocalPos = Vector2.zero;
        RectTransform panelRt = panelRoot.transform as RectTransform;

        if (workspaceRowRects.Count == 0)
        {
            if (programViewport != null && panelRt != null)
            {
                Vector3[] corners = new Vector3[4];
                programViewport.GetWorldCorners(corners);
                Vector2 topCenterScreen = RectTransformUtility.WorldToScreenPoint(uiCam, (corners[1] + corners[2]) * 0.5f);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(panelRt, topCenterScreen, uiCam, out snapLinePanelLocalPos);
                snapLinePanelLocalPos.y -= 58f;
            }
            return 0;
        }

        Vector3[] rowCorners = new Vector3[4];
        for (int i = 0; i < workspaceRowRects.Count; i++)
        {
            RectTransform r = workspaceRowRects[i];
            if (r == null) continue;
            r.GetWorldCorners(rowCorners);
            Vector2 topScreen = RectTransformUtility.WorldToScreenPoint(uiCam, (rowCorners[1] + rowCorners[2]) * 0.5f);
            Vector2 botScreen = RectTransformUtility.WorldToScreenPoint(uiCam, (rowCorners[0] + rowCorners[3]) * 0.5f);
            float midY = (topScreen.y + botScreen.y) * 0.5f;

            if (screenPos.y >= midY)
            {
                RectTransformUtility.ScreenPointToLocalPointInRectangle(panelRt, topScreen, uiCam, out snapLinePanelLocalPos);
                return i;
            }
        }

        RectTransform last = workspaceRowRects[workspaceRowRects.Count - 1];
        if (last != null)
        {
            last.GetWorldCorners(rowCorners);
            Vector2 botScreen = RectTransformUtility.WorldToScreenPoint(uiCam, (rowCorners[0] + rowCorners[3]) * 0.5f);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(panelRt, botScreen, uiCam, out snapLinePanelLocalPos);
        }
        return workspaceRowRects.Count;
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
            var brickGo = new GameObject($"LegoPalette_{bt}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement), typeof(DraggableLegoBlock));
            brickGo.transform.SetParent(paletteContent, false);

            var img = brickGo.GetComponent<Image>();
            ApplyLegoSprite(img);
            img.color = BlockCodeHelper.GetBlockColor(bt);

            var le = brickGo.GetComponent<LayoutElement>();
            le.preferredHeight = 52f;
            le.minHeight = 52f;

            var drag = brickGo.GetComponent<DraggableLegoBlock>();
            drag.isPaletteSource = true;
            drag.paletteBlockType = bt;

            // Grip dots + label
            var txtGo = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            txtGo.transform.SetParent(brickGo.transform, false);
            var txt = txtGo.GetComponent<TextMeshProUGUI>();
            txt.font = uiFont;
            txt.text = $"::  {BlockCodeHelper.GetPaletteLabel(bt)}";
            txt.fontSize = 18f;
            txt.fontStyle = FontStyles.Bold;
            txt.alignment = TextAlignmentOptions.Left;
            txt.color = Color.white;
            txt.raycastTarget = false;

            var trt = txt.rectTransform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(14f, 6f);
            trt.offsetMax = new Vector2(-10f, -6f);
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
            statusText.text = $"Bot: {bot.StatusMessage}";
        }

        if (programHeaderText != null)
        {
            programHeaderText.text = $"LEGO / KIDBRIGHT WORKSPACE  ({bot.program.Count}/{MaxBlocks} Blocks — Drag to Snap or Reorder)";
        }

        if (runStopButton != null && runStopButtonText != null)
        {
            var rImg = runStopButton.GetComponent<Image>();
            if (!unlocked)
            {
                runStopButtonText.text = "Unlock Bot in Upgrades ($100)";
                if (rImg != null) rImg.color = new Color(0.16f, 0.52f, 0.65f, 1f);
            }
            else if (bot.IsRunning)
            {
                runStopButtonText.text = "STOP BOT";
                if (rImg != null) rImg.color = new Color(0.78f, 0.22f, 0.22f, 1f);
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
            h = h * 31 + list[i].itemTarget;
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
        workspaceRowRects.Clear();
        rowBackgrounds.Clear();
        rowPointers.Clear();

        // KidBright Start Hat Block at top of stack
        var hatGo = new GameObject("Hat_LoopStart", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
        hatGo.transform.SetParent(programContent, false);
        var hatImg = hatGo.GetComponent<Image>();
        ApplyLegoSprite(hatImg);
        hatImg.color = new Color(0.86f, 0.56f, 0.10f, 1f);
        var hatLe = hatGo.GetComponent<LayoutElement>();
        hatLe.preferredHeight = 50f;
        hatLe.minHeight = 50f;

        var hatTxt = CreateSmallText(hatGo.transform, "HatTitle", "WHEN BOT ON  —  LOOP FOREVER", 18f, Color.white, 0f);
        var hrt = hatTxt.rectTransform;
        hrt.anchorMin = Vector2.zero;
        hrt.anchorMax = Vector2.one;
        hrt.offsetMin = new Vector2(18f, 6f);
        hrt.offsetMax = new Vector2(-12f, -6f);

        int[] indents = BlockCodeHelper.ComputeIndentLevels(blocks);

        for (int i = 0; i < blocks.Count; i++)
        {
            int idx = i;
            CodeBlockInstruction instr = blocks[i];
            int depth = indents[i];

            var rowGo = new GameObject($"BrickRow_{i:00}", typeof(RectTransform), typeof(LayoutElement), typeof(HorizontalLayoutGroup));
            rowGo.transform.SetParent(programContent, false);
            var rowRt = rowGo.GetComponent<RectTransform>();
            workspaceRowRects.Add(rowRt);

            var rowLe = rowGo.GetComponent<LayoutElement>();
            rowLe.preferredHeight = 54f;
            rowLe.minHeight = 54f;

            var hlg = rowGo.GetComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(4, 4, 0, 0);
            hlg.spacing = 0f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = true;

            // Left KidBright C-Block vertical jaw spine bars for each active IF nesting level!
            for (int d = 0; d < depth; d++)
            {
                var spineGo = new GameObject($"CSpine_{d}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
                spineGo.transform.SetParent(rowGo.transform, false);
                spineGo.GetComponent<Image>().color = new Color(0.16f, 0.48f, 0.82f, 0.92f);
                var spLe = spineGo.GetComponent<LayoutElement>();
                spLe.preferredWidth = 18f;
                spLe.minWidth = 18f;

                var gapGo = new GameObject($"CGap_{d}", typeof(RectTransform), typeof(LayoutElement));
                gapGo.transform.SetParent(rowGo.transform, false);
                var gLe = gapGo.GetComponent<LayoutElement>();
                gLe.preferredWidth = 8f;
                gLe.minWidth = 8f;
            }

            // Main Interlocking Lego Brick Body (Draggable!)
            var brickGo = new GameObject("LegoBrick", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement), typeof(HorizontalLayoutGroup), typeof(DraggableLegoBlock));
            brickGo.transform.SetParent(rowGo.transform, false);
            var brickImg = brickGo.GetComponent<Image>();
            ApplyLegoSprite(brickImg);
            brickImg.color = BlockCodeHelper.GetBlockColor(instr.blockType);
            rowBackgrounds.Add(brickImg);

            var drag = brickGo.GetComponent<DraggableLegoBlock>();
            drag.isPaletteSource = false;
            drag.programIndex = idx;

            var brickLe = brickGo.GetComponent<LayoutElement>();
            brickLe.flexibleWidth = 1f;
            brickLe.preferredWidth = 460f;

            var brickHlg = brickGo.GetComponent<HorizontalLayoutGroup>();
            brickHlg.padding = new RectOffset(14, 12, 8, 8);
            brickHlg.spacing = 8f;
            brickHlg.childAlignment = TextAnchor.MiddleLeft;
            brickHlg.childControlWidth = true;
            brickHlg.childControlHeight = true;
            brickHlg.childForceExpandWidth = false;
            brickHlg.childForceExpandHeight = false;

            // Grip + Active pointer + Line number
            var numTxt = CreateSmallText(brickGo.transform, "LineNum", $"::{i + 1:00}", 16f, new Color(0.86f, 0.92f, 1f), 54f);
            rowPointers.Add(numTxt);

            // Block Base Title
            var titleTxt = CreateSmallText(brickGo.transform, "Title", BlockCodeHelper.GetProgramBaseTitle(instr.blockType), 18f, Color.white, 0f);
            titleTxt.GetComponent<LayoutElement>().flexibleWidth = 1f;

            // Clickable Item Pill (e.g. [Rice] / [Corn] / [Durian] / [Eggs] / [Milk])
            if (BlockCodeHelper.HasItemTarget(instr.blockType))
            {
                string itemLabel = $"[{BlockCodeHelper.GetItemName(instr.TargetEnum)}]";
                CreatePillButton(brickGo.transform, "ItemPill", itemLabel, new Color(0.07f, 0.11f, 0.18f, 0.88f), 104f, 34f, () =>
                {
                    cachedProgramHash = -1;
                    FarmBotController.Instance?.CycleBlockItemTarget(idx);
                });
            }

            // Clickable Numeric Threshold Pill (e.g. [2] / [$30] / [1s])
            if (BlockCodeHelper.HasNumericParam(instr.blockType))
            {
                string paramLabel = $"[{BlockCodeHelper.FormatParamChip(instr)}]";
                CreatePillButton(brickGo.transform, "ParamPill", paramLabel, new Color(0.07f, 0.11f, 0.18f, 0.88f), 80f, 34f, () =>
                {
                    cachedProgramHash = -1;
                    FarmBotController.Instance?.CycleBlockParam(idx);
                });
            }

            // Compact quick-remove button on right edge of brick
            CreatePillButton(brickGo.transform, "RemoveBtn", "X", new Color(0.45f, 0.14f, 0.16f, 0.92f), 36f, 32f, () =>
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
                    ? Color.Lerp(baseCol, new Color(0.45f, 1f, 0.65f, 1f), 0.45f)
                    : baseCol;
            }
            if (i < rowPointers.Count && rowPointers[i] != null)
            {
                rowPointers[i].text = active ? $">>{i + 1:00}" : $"::{i + 1:00}";
                rowPointers[i].color = active ? new Color(0.65f, 1f, 0.65f) : new Color(0.86f, 0.92f, 1f);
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

    private Button CreatePillButton(Transform parent, string name, string label, Color bg, float w, float h, UnityEngine.Events.UnityAction onClick)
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
        txt.fontSize = 16f;
        txt.fontStyle = FontStyles.Bold;
        txt.alignment = TextAlignmentOptions.Center;
        txt.color = new Color(1f, 0.95f, 0.65f);
        txt.raycastTarget = false;
        var trt = txt.rectTransform;
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = Vector2.zero;
        trt.offsetMax = Vector2.zero;

        return btn;
    }
}
