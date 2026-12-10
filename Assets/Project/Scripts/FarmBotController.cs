using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class FarmBotController : MonoBehaviour
{
    public static FarmBotController Instance { get; private set; }

    private enum ExecState
    {
        Idle,
        Evaluating,
        MovingToTarget,
        Waiting
    }

    private enum PendingTaskType
    {
        None,
        PlantPlot,
        HarvestPlot,
        CollectEggs
    }

    [Header("World References")]
    public Transform dockTransform;
    public TMP_Text dockStatusLabel;
    public GameObject botVisualRoot;
    public TMP_Text botWorldLabel;
    public Transform[] rotorTransforms;

    [Header("Program")]
    public List<CodeBlockInstruction> program = new List<CodeBlockInstruction>();

    public bool IsRunning { get; private set; } = false;
    public int CurrentBlockIndex { get; private set; } = -1;
    public string StatusMessage { get; private set; } = "Locked - Unlock FIBO Bot in Shop";
    public bool HasEverRunBot { get; private set; } = false;

    public event Action OnBotStateChanged;

    private ExecState execState = ExecState.Idle;
    private PendingTaskType pendingTask = PendingTaskType.None;
    private FarmPlot targetPlot;
    private Vector3 targetPosition;
    private float waitTimer = 0f;
    private int actionsInCurrentCycle = 0;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (program == null || program.Count == 0)
        {
            program = BlockCodeHelper.CreateSmartStarterProgram();
        }
    }

    private void OnEnable()
    {
        SubscribeEvents();
    }

    private void Start()
    {
        SubscribeEvents();
        SyncUnlockVisuals();
    }

    private void OnDisable()
    {
        if (ShopManager.Instance != null)
            ShopManager.Instance.OnShopStateChanged -= SyncUnlockVisuals;
        if (DayCycleManager.Instance != null)
            DayCycleManager.Instance.OnDayStarted -= HandleDayStarted;
    }

    private void SubscribeEvents()
    {
        if (ShopManager.Instance != null)
        {
            ShopManager.Instance.OnShopStateChanged -= SyncUnlockVisuals;
            ShopManager.Instance.OnShopStateChanged += SyncUnlockVisuals;
        }
        if (DayCycleManager.Instance != null)
        {
            DayCycleManager.Instance.OnDayStarted -= HandleDayStarted;
            DayCycleManager.Instance.OnDayStarted += HandleDayStarted;
        }
    }

    private void HandleDayStarted(int day)
    {
        if (IsRunning && dockTransform != null)
        {
            UpdateStatus($"Day {day}: Running program...");
        }
    }

    public void SyncUnlockVisuals()
    {
        bool unlocked = ShopManager.Instance != null && ShopManager.Instance.IsBotUnlocked;

        if (botVisualRoot != null)
        {
            botVisualRoot.SetActive(unlocked);
        }

        if (dockStatusLabel != null)
        {
            dockStatusLabel.text = unlocked ? "FIBO 5G DOCK" : "5G Dock\n[Buy Bot in Shop]";
            dockStatusLabel.color = unlocked
                ? new Color(0.45f, 0.95f, 1f)
                : new Color(0.75f, 0.78f, 0.82f, 0.85f);
        }

        if (!unlocked)
        {
            if (IsRunning) StopProgram();
            StatusMessage = "Locked - Buy FIBO Farm Bot in Shop ($100)";
        }
        else if (!IsRunning)
        {
            StatusMessage = "Bot Ready (Stopped)";
            UpdateWorldLabel("FIBO Bot\nIdle");
        }

        OnBotStateChanged?.Invoke();
    }

    public bool ToggleRun()
    {
        if (IsRunning)
        {
            StopProgram();
            return false;
        }
        return StartProgram();
    }

    public bool StartProgram()
    {
        if (ShopManager.Instance == null || !ShopManager.Instance.IsBotUnlocked)
        {
            UpdateStatus("Unlock FIBO Farm Bot in Shop first!");
            return false;
        }

        if (program == null || program.Count == 0)
        {
            UpdateStatus("Program is empty! Add blocks from the left palette.");
            return false;
        }

        IsRunning = true;
        HasEverRunBot = true;
        CurrentBlockIndex = 0;
        actionsInCurrentCycle = 0;
        pendingTask = PendingTaskType.None;
        execState = ExecState.Evaluating;
        UpdateStatus("Running block program...");
        UpdateWorldLabel("FIBO Bot\nRunning");
        OnBotStateChanged?.Invoke();
        return true;
    }

    public void StopProgram()
    {
        IsRunning = false;
        CurrentBlockIndex = -1;
        execState = ExecState.Idle;
        pendingTask = PendingTaskType.None;
        targetPlot = null;
        UpdateStatus("Bot Stopped.");
        UpdateWorldLabel("FIBO Bot\nIdle");
        OnBotStateChanged?.Invoke();
    }

    public void LoadStarterPreset()
    {
        bool wasRunning = IsRunning;
        if (wasRunning) StopProgram();
        program = BlockCodeHelper.CreateSmartStarterProgram();
        UpdateStatus("Loaded Smart Farm Starter Preset (18 blocks).");
        OnBotStateChanged?.Invoke();
    }

    public void ClearProgram()
    {
        if (IsRunning) StopProgram();
        program.Clear();
        UpdateStatus("Program cleared.");
        OnBotStateChanged?.Invoke();
    }

    public void AddBlock(BlockType type)
    {
        if (program.Count >= 32)
        {
            UpdateStatus("Max 32 blocks reached.");
            return;
        }
        program.Add(new CodeBlockInstruction(type));
        OnBotStateChanged?.Invoke();
    }

    public void CycleBlockParam(int index)
    {
        if (index < 0 || index >= program.Count) return;
        var b = program[index];
        if (!BlockCodeHelper.HasParameter(b.blockType)) return;
        b.paramValue = BlockCodeHelper.GetNextParamValue(b.blockType, b.paramValue);
        OnBotStateChanged?.Invoke();
    }

    public void MoveBlock(int index, int delta)
    {
        int newIdx = index + delta;
        if (index < 0 || index >= program.Count || newIdx < 0 || newIdx >= program.Count) return;
        var item = program[index];
        program.RemoveAt(index);
        program.Insert(newIdx, item);
        if (IsRunning && CurrentBlockIndex == index)
        {
            CurrentBlockIndex = newIdx;
        }
        OnBotStateChanged?.Invoke();
    }

    public void RemoveBlockAt(int index)
    {
        if (index < 0 || index >= program.Count) return;
        program.RemoveAt(index);
        if (program.Count == 0 && IsRunning)
        {
            StopProgram();
            return;
        }
        if (IsRunning && CurrentBlockIndex >= program.Count)
        {
            CurrentBlockIndex = 0;
        }
        OnBotStateChanged?.Invoke();
    }

    public void ApplyLoadedProgram(List<CodeBlockInstruction> loadedBlocks, bool hasEverRun)
    {
        StopProgram();
        HasEverRunBot = hasEverRun;
        if (loadedBlocks != null && loadedBlocks.Count > 0)
        {
            program = new List<CodeBlockInstruction>(loadedBlocks);
        }
        OnBotStateChanged?.Invoke();
    }

    private void Update()
    {
        bool unlocked = ShopManager.Instance != null && ShopManager.Instance.IsBotUnlocked;
        if (!unlocked) return;

        // Spin rotors when running
        if (IsRunning && rotorTransforms != null)
        {
            float spin = 540f * Time.deltaTime;
            for (int i = 0; i < rotorTransforms.Length; i++)
            {
                if (rotorTransforms[i] != null)
                    rotorTransforms[i].Rotate(0f, 0f, spin);
            }
        }

        if (!IsRunning)
        {
            // Gently return to dock when stopped
            if (dockTransform != null)
            {
                transform.position = Vector3.MoveTowards(transform.position, dockTransform.position, 6f * Time.deltaTime);
            }
            return;
        }

        if (DayCycleManager.Instance != null && !DayCycleManager.Instance.IsDayRunning)
        {
            return;
        }

        if (program == null || program.Count == 0)
        {
            StopProgram();
            return;
        }

        switch (execState)
        {
            case ExecState.Waiting:
                waitTimer -= Time.deltaTime;
                if (pendingTask == PendingTaskType.None && dockTransform != null && waitTimer > 0.2f)
                {
                    // Drift gently toward dock during idle waits
                    transform.position = Vector3.MoveTowards(transform.position, dockTransform.position, 4f * Time.deltaTime);
                }
                if (waitTimer <= 0f)
                {
                    AdvanceToNextBlock();
                    execState = ExecState.Evaluating;
                }
                break;

            case ExecState.MovingToTarget:
                float moveSpeed = ShopManager.Instance != null ? ShopManager.Instance.GetBotMoveSpeed() : 9f;
                transform.position = Vector3.MoveTowards(transform.position, targetPosition, moveSpeed * Time.deltaTime);
                if (Vector3.Distance(transform.position, targetPosition) <= 0.12f)
                {
                    ExecuteArrivedTask();
                }
                break;

            case ExecState.Evaluating:
                EvaluateStepsBounded();
                break;
        }
    }

    private void EvaluateStepsBounded()
    {
        int stepsThisFrame = 0;
        const int maxSteps = 12;

        while (IsRunning && execState == ExecState.Evaluating && stepsThisFrame < maxSteps)
        {
            stepsThisFrame++;
            if (CurrentBlockIndex < 0 || CurrentBlockIndex >= program.Count)
            {
                CurrentBlockIndex = 0;
            }

            CodeBlockInstruction instr = program[CurrentBlockIndex];
            OnBotStateChanged?.Invoke();

            if (BlockCodeHelper.IsCondition(instr.blockType))
            {
                bool passed = EvaluateCondition(instr);
                if (passed)
                {
                    AdvanceToNextBlock();
                }
                else
                {
                    JumpPastMatchingEndIf(CurrentBlockIndex);
                }
                continue;
            }

            if (instr.blockType == BlockType.EndIf)
            {
                AdvanceToNextBlock();
                continue;
            }

            // Action blocks
            if (instr.blockType == BlockType.WaitSeconds)
            {
                actionsInCurrentCycle++;
                waitTimer = Mathf.Max(0.25f, instr.paramValue);
                execState = ExecState.Waiting;
                pendingTask = PendingTaskType.None;
                UpdateStatus($"Line {CurrentBlockIndex + 1}: Waiting {instr.paramValue}s...");
                UpdateWorldLabel($"FIBO Bot\nWait {instr.paramValue}s");
                return;
            }

            if (instr.blockType == BlockType.SellAllRice)
            {
                if (FarmManager.Instance != null && FarmManager.Instance.riceCount > 0)
                {
                    int sold = FarmManager.Instance.riceCount;
                    FarmManager.Instance.SellAllRice();
                    FarmManager.Instance.RecordBotAction();
                    actionsInCurrentCycle++;
                    waitTimer = GetActionCooldown();
                    execState = ExecState.Waiting;
                    pendingTask = PendingTaskType.None;
                    UpdateStatus($"Line {CurrentBlockIndex + 1}: Sold {sold} Rice via 5G Market!");
                    UpdateWorldLabel($"FIBO Bot\nSold {sold} Rice");
                    return;
                }
                AdvanceToNextBlock();
                continue;
            }

            if (instr.blockType == BlockType.SellAllEggs)
            {
                if (FarmManager.Instance != null && FarmManager.Instance.eggCount > 0)
                {
                    int sold = FarmManager.Instance.eggCount;
                    FarmManager.Instance.SellAllEggs();
                    FarmManager.Instance.RecordBotAction();
                    actionsInCurrentCycle++;
                    waitTimer = GetActionCooldown();
                    execState = ExecState.Waiting;
                    pendingTask = PendingTaskType.None;
                    UpdateStatus($"Line {CurrentBlockIndex + 1}: Sold {sold} Eggs via 5G Market!");
                    UpdateWorldLabel($"FIBO Bot\nSold {sold} Eggs");
                    return;
                }
                AdvanceToNextBlock();
                continue;
            }

            if (instr.blockType == BlockType.HarvestReadyPlot)
            {
                FarmPlot ready = FindFirstPlot(p => p.IsReady());
                if (ready != null)
                {
                    targetPlot = ready;
                    targetPosition = ready.transform.position + new Vector3(0f, -0.75f, 0f);
                    pendingTask = PendingTaskType.HarvestPlot;
                    execState = ExecState.MovingToTarget;
                    actionsInCurrentCycle++;
                    UpdateStatus($"Line {CurrentBlockIndex + 1}: Flying to harvest Plot #{ready.plotIndex}...");
                    UpdateWorldLabel($"FIBO Bot\n-> Harvest #{ready.plotIndex}");
                    return;
                }
                AdvanceToNextBlock();
                continue;
            }

            if (instr.blockType == BlockType.PlantEmptyPlot)
            {
                bool canAffordSeed = FarmManager.Instance != null && FarmManager.Instance.money >= FarmManager.Instance.riceSeedCost;
                FarmPlot empty = canAffordSeed ? FindFirstPlot(p => p.IsEmpty()) : null;
                if (empty != null)
                {
                    targetPlot = empty;
                    targetPosition = empty.transform.position + new Vector3(0f, -0.75f, 0f);
                    pendingTask = PendingTaskType.PlantPlot;
                    execState = ExecState.MovingToTarget;
                    actionsInCurrentCycle++;
                    UpdateStatus($"Line {CurrentBlockIndex + 1}: Flying to plant Plot #{empty.plotIndex}...");
                    UpdateWorldLabel($"FIBO Bot\n-> Plant #{empty.plotIndex}");
                    return;
                }
                AdvanceToNextBlock();
                continue;
            }

            if (instr.blockType == BlockType.CollectCoopEggs)
            {
                ChickenCoop coop = ShopManager.Instance != null ? ShopManager.Instance.chickenCoop : null;
                if (coop != null && coop.GetEggCount() > 0)
                {
                    targetPlot = null;
                    targetPosition = coop.transform.position + new Vector3(0f, 1.0f, 0f);
                    pendingTask = PendingTaskType.CollectEggs;
                    execState = ExecState.MovingToTarget;
                    actionsInCurrentCycle++;
                    UpdateStatus($"Line {CurrentBlockIndex + 1}: Flying to Chicken Coop...");
                    UpdateWorldLabel("FIBO Bot\n-> Coop Eggs");
                    return;
                }
                AdvanceToNextBlock();
                continue;
            }

            AdvanceToNextBlock();
        }
    }

    private void ExecuteArrivedTask()
    {
        if (pendingTask == PendingTaskType.HarvestPlot && targetPlot != null)
        {
            if (targetPlot.Harvest())
            {
                FarmManager.Instance?.RecordBotAction();
                UpdateStatus($"Harvested Plot #{targetPlot.plotIndex}!");
                UpdateWorldLabel($"FIBO Bot\nHarvested #{targetPlot.plotIndex}");
            }
        }
        else if (pendingTask == PendingTaskType.PlantPlot && targetPlot != null)
        {
            if (targetPlot.Plant())
            {
                FarmManager.Instance?.RecordBotAction();
                UpdateStatus($"Planted rice on Plot #{targetPlot.plotIndex}!");
                UpdateWorldLabel($"FIBO Bot\nPlanted #{targetPlot.plotIndex}");
            }
        }
        else if (pendingTask == PendingTaskType.CollectEggs)
        {
            ChickenCoop coop = ShopManager.Instance != null ? ShopManager.Instance.chickenCoop : null;
            if (coop != null)
            {
                int count = coop.CollectEggs();
                if (count > 0)
                {
                    FarmManager.Instance?.RecordBotAction();
                    UpdateStatus($"Collected {count} eggs from Coop!");
                    UpdateWorldLabel($"FIBO Bot\n+{count} Eggs");
                }
            }
        }

        pendingTask = PendingTaskType.None;
        targetPlot = null;
        waitTimer = GetActionCooldown();
        execState = ExecState.Waiting;
    }

    private float GetActionCooldown()
    {
        return ShopManager.Instance != null ? ShopManager.Instance.GetBotActionDelay() : 0.45f;
    }

    private void AdvanceToNextBlock()
    {
        CurrentBlockIndex++;
        if (CurrentBlockIndex >= program.Count)
        {
            CurrentBlockIndex = 0;
            // Prevent busy spin when an entire program pass had zero actionable work or waits
            if (actionsInCurrentCycle == 0)
            {
                waitTimer = 0.4f;
                execState = ExecState.Waiting;
                pendingTask = PendingTaskType.None;
                UpdateStatus("Scanning farm (waiting for conditions)...");
                UpdateWorldLabel("FIBO Bot\nScanning...");
            }
            actionsInCurrentCycle = 0;
        }
    }

    private void JumpPastMatchingEndIf(int ifIndex)
    {
        int depth = 1;
        for (int i = ifIndex + 1; i < program.Count; i++)
        {
            if (BlockCodeHelper.IsCondition(program[i].blockType))
            {
                depth++;
            }
            else if (program[i].blockType == BlockType.EndIf)
            {
                depth--;
                if (depth == 0)
                {
                    CurrentBlockIndex = i;
                    AdvanceToNextBlock();
                    return;
                }
            }
        }

        // Fallback if player didn't place END IF: skip just the next single block
        CurrentBlockIndex = ifIndex + 1;
        AdvanceToNextBlock();
    }

    private bool EvaluateCondition(CodeBlockInstruction instr)
    {
        var fm = FarmManager.Instance;
        var sm = ShopManager.Instance;
        if (fm == null) return false;

        return instr.blockType switch
        {
            BlockType.IfAnyPlotReady => FindFirstPlot(p => p.IsReady()) != null,
            BlockType.IfAnyPlotEmpty => FindFirstPlot(p => p.IsEmpty()) != null,
            BlockType.IfCoopEggsAtLeast => sm != null && sm.chickenCoop != null && sm.chickenCoop.GetEggCount() >= instr.paramValue,
            BlockType.IfRiceStockAtLeast => fm.riceCount >= instr.paramValue,
            BlockType.IfEggStockAtLeast => fm.eggCount >= instr.paramValue,
            BlockType.IfRicePriceAtLeast => fm.riceSellPrice >= instr.paramValue,
            BlockType.IfEggPriceAtLeast => fm.eggSellPrice >= instr.paramValue,
            BlockType.IfMoneyAtLeast => fm.money >= instr.paramValue,
            _ => false
        };
    }

    private static FarmPlot FindFirstPlot(Predicate<FarmPlot> match)
    {
        var sm = ShopManager.Instance;
        if (sm == null || sm.allPlots == null) return null;
        for (int i = 0; i < sm.allPlots.Count; i++)
        {
            var p = sm.allPlots[i];
            if (p != null && p.isUnlocked && match(p))
                return p;
        }
        return null;
    }

    private void UpdateStatus(string msg)
    {
        StatusMessage = msg;
        OnBotStateChanged?.Invoke();
    }

    private void UpdateWorldLabel(string text)
    {
        if (botWorldLabel != null)
        {
            botWorldLabel.text = text;
        }
    }
}
