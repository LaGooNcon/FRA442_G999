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
        FeedChickens,
        CollectEggs,
        FeedCows,
        CollectMilk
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
    public string StatusMessage { get; private set; } = "Locked - Unlock FIBO Bot in Upgrades";
    public bool HasEverRunBot { get; private set; } = false;

    public event Action OnBotStateChanged;

    private ExecState execState = ExecState.Idle;
    private PendingTaskType pendingTask = PendingTaskType.None;
    private FarmPlot targetPlot;
    private CropType pendingCropToPlant = CropType.Rice;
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
        if (IsRunning)
        {
            UpdateStatus($"Day {day}: Running Lego/KidBright blocks...");
        }
    }

    public void SyncUnlockVisuals()
    {
        bool unlocked = ShopManager.Instance != null && ShopManager.Instance.IsBotUnlocked;

        if (botVisualRoot != null)
            botVisualRoot.SetActive(unlocked);

        if (dockStatusLabel != null)
        {
            dockStatusLabel.text = unlocked ? "FIBO 5G DOCK" : "5G Dock\n[Unlock in Upgrades]";
            dockStatusLabel.color = unlocked
                ? new Color(0.45f, 0.95f, 1f)
                : new Color(0.75f, 0.78f, 0.82f, 0.85f);
        }

        if (!unlocked)
        {
            if (IsRunning) StopProgram();
            StatusMessage = "Locked - Buy FIBO Bot in Upgrades ($100)";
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
            UpdateStatus("Unlock FIBO Farm Bot in Upgrades first!");
            return false;
        }

        if (program == null || program.Count == 0)
        {
            UpdateStatus("Workspace is empty! Drag blocks from the left palette.");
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
        if (IsRunning) StopProgram();
        program = BlockCodeHelper.CreateSmartStarterProgram();
        UpdateStatus($"Loaded Smart Starter Program ({program.Count} blocks).");
        OnBotStateChanged?.Invoke();
    }

    public void ClearProgram()
    {
        if (IsRunning) StopProgram();
        program.Clear();
        UpdateStatus("Workspace cleared.");
        OnBotStateChanged?.Invoke();
    }

    public void InsertBlockAt(int index, CodeBlockInstruction block)
    {
        if (block == null) return;
        int clamped = Mathf.Clamp(index, 0, program.Count);
        program.Insert(clamped, block);
        if (IsRunning && CurrentBlockIndex >= clamped)
        {
            CurrentBlockIndex++;
        }
        OnBotStateChanged?.Invoke();
    }

    public void MoveBlockToSlot(int fromIndex, int targetSlot)
    {
        if (fromIndex < 0 || fromIndex >= program.Count) return;
        var item = program[fromIndex];
        program.RemoveAt(fromIndex);
        if (targetSlot > fromIndex) targetSlot--;
        int clamped = Mathf.Clamp(targetSlot, 0, program.Count);
        program.Insert(clamped, item);
        if (IsRunning && CurrentBlockIndex == fromIndex)
        {
            CurrentBlockIndex = clamped;
        }
        OnBotStateChanged?.Invoke();
    }

    public void CycleBlockItemTarget(int index)
    {
        if (index < 0 || index >= program.Count) return;
        var b = program[index];
        if (!BlockCodeHelper.HasItemTarget(b.blockType)) return;
        FarmItemTarget nextTarget = BlockCodeHelper.GetNextItemTarget(b.blockType, b.TargetEnum);
        b.itemTarget = (int)nextTarget;
        if (b.blockType == BlockType.IfSellPriceAtLeast)
        {
            b.paramValue = BlockCodeHelper.GetDefaultParam(b.blockType, nextTarget);
        }
        OnBotStateChanged?.Invoke();
    }

    public void CycleBlockParam(int index)
    {
        if (index < 0 || index >= program.Count) return;
        var b = program[index];
        if (!BlockCodeHelper.HasNumericParam(b.blockType)) return;
        b.paramValue = BlockCodeHelper.GetNextParamValue(b.blockType, b.TargetEnum, b.paramValue);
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
            if (dockTransform != null)
            {
                transform.position = Vector3.MoveTowards(transform.position, dockTransform.position, 7f * Time.deltaTime);
            }
            return;
        }

        if (DayCycleManager.Instance != null && !DayCycleManager.Instance.IsDayRunning)
            return;

        if (program == null || program.Count == 0)
        {
            StopProgram();
            return;
        }

        switch (execState)
        {
            case ExecState.Waiting:
                waitTimer -= Time.deltaTime;
                if (pendingTask == PendingTaskType.None && dockTransform != null && waitTimer > 0.25f)
                {
                    transform.position = Vector3.MoveTowards(transform.position, dockTransform.position, 4f * Time.deltaTime);
                }
                if (waitTimer <= 0f)
                {
                    AdvanceToNextBlock();
                    execState = ExecState.Evaluating;
                }
                break;

            case ExecState.MovingToTarget:
                float moveSpeed = ShopManager.Instance != null ? ShopManager.Instance.GetBotMoveSpeed() : 10f;
                transform.position = Vector3.MoveTowards(transform.position, targetPosition, moveSpeed * Time.deltaTime);
                if (Vector3.Distance(transform.position, targetPosition) <= 0.15f)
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
        const int maxSteps = 16;

        while (IsRunning && execState == ExecState.Evaluating && stepsThisFrame < maxSteps)
        {
            stepsThisFrame++;
            if (CurrentBlockIndex < 0 || CurrentBlockIndex >= program.Count)
                CurrentBlockIndex = 0;

            CodeBlockInstruction instr = program[CurrentBlockIndex];
            OnBotStateChanged?.Invoke();

            if (BlockCodeHelper.IsCondition(instr.blockType))
            {
                if (EvaluateCondition(instr))
                    AdvanceToNextBlock();
                else
                    JumpPastMatchingEndIf(CurrentBlockIndex);
                continue;
            }

            if (instr.blockType == BlockType.EndIf)
            {
                AdvanceToNextBlock();
                continue;
            }

            var fm = FarmManager.Instance;
            var sm = ShopManager.Instance;

            if (instr.blockType == BlockType.WaitSeconds)
            {
                actionsInCurrentCycle++;
                waitTimer = Mathf.Max(0.25f, instr.paramValue);
                execState = ExecState.Waiting;
                pendingTask = PendingTaskType.None;
                UpdateStatus($"Block {CurrentBlockIndex + 1}: Waiting {instr.paramValue}s...");
                UpdateWorldLabel($"FIBO Bot\nWait {instr.paramValue}s");
                return;
            }

            if (instr.blockType == BlockType.BuySeed)
            {
                CropType crop = instr.TargetAsCrop;
                if (fm != null && fm.TryBuySeed(crop, 1))
                {
                    fm.RecordBotAction();
                    actionsInCurrentCycle++;
                    waitTimer = GetActionCooldown();
                    execState = ExecState.Waiting;
                    pendingTask = PendingTaskType.None;
                    string cName = FarmManager.GetCropDisplayName(crop);
                    UpdateStatus($"Block {CurrentBlockIndex + 1}: Bought 1 {cName} Seed!");
                    UpdateWorldLabel($"FIBO Bot\n+1 {cName} Seed");
                    return;
                }
                AdvanceToNextBlock();
                continue;
            }

            if (instr.blockType == BlockType.SellProduce)
            {
                if (fm != null)
                {
                    int soldCount = instr.TargetEnum switch
                    {
                        FarmItemTarget.Rice => fm.SellAllCrop(CropType.Rice),
                        FarmItemTarget.Corn => fm.SellAllCrop(CropType.Corn),
                        FarmItemTarget.Durian => fm.SellAllCrop(CropType.Durian),
                        FarmItemTarget.Egg => fm.SellAllEggs(),
                        FarmItemTarget.Milk => fm.SellAllMilk(),
                        _ => 0
                    };

                    if (soldCount > 0)
                    {
                        fm.RecordBotAction();
                        actionsInCurrentCycle++;
                        waitTimer = GetActionCooldown();
                        execState = ExecState.Waiting;
                        pendingTask = PendingTaskType.None;
                        string iName = BlockCodeHelper.GetItemName(instr.TargetEnum);
                        UpdateStatus($"Block {CurrentBlockIndex + 1}: Sold {soldCount} {iName}!");
                        UpdateWorldLabel($"FIBO Bot\nSold {soldCount} {iName}");
                        return;
                    }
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
                    UpdateStatus($"Block {CurrentBlockIndex + 1}: Flying to harvest Plot #{ready.plotIndex}...");
                    UpdateWorldLabel($"FIBO Bot\n-> Harvest #{ready.plotIndex}");
                    return;
                }
                AdvanceToNextBlock();
                continue;
            }

            if (instr.blockType == BlockType.PlantCrop)
            {
                CropType crop = instr.TargetAsCrop;
                bool hasSeed = fm != null && fm.GetSeedCount(crop) > 0;
                FarmPlot empty = hasSeed ? FindFirstPlot(p => p.IsEmpty()) : null;
                if (empty != null)
                {
                    targetPlot = empty;
                    pendingCropToPlant = crop;
                    targetPosition = empty.transform.position + new Vector3(0f, -0.75f, 0f);
                    pendingTask = PendingTaskType.PlantPlot;
                    execState = ExecState.MovingToTarget;
                    actionsInCurrentCycle++;
                    string cName = FarmManager.GetCropDisplayName(crop);
                    UpdateStatus($"Block {CurrentBlockIndex + 1}: Flying to plant {cName} on Plot #{empty.plotIndex}...");
                    UpdateWorldLabel($"FIBO Bot\n-> Plant {cName}");
                    return;
                }
                AdvanceToNextBlock();
                continue;
            }

            if (instr.blockType == BlockType.FeedChickens)
            {
                ChickenCoop coop = sm != null ? sm.chickenCoop : null;
                if (coop != null && fm != null && fm.riceCount >= 1 && coop.FeedRemainingSeconds < coop.feedDurationSeconds - 5f)
                {
                    targetPlot = null;
                    targetPosition = coop.transform.position + new Vector3(0f, 1.0f, 0f);
                    pendingTask = PendingTaskType.FeedChickens;
                    execState = ExecState.MovingToTarget;
                    actionsInCurrentCycle++;
                    UpdateStatus($"Block {CurrentBlockIndex + 1}: Flying to feed Chickens...");
                    UpdateWorldLabel("FIBO Bot\n-> Feed Hens");
                    return;
                }
                AdvanceToNextBlock();
                continue;
            }

            if (instr.blockType == BlockType.CollectCoopEggs)
            {
                ChickenCoop coop = sm != null ? sm.chickenCoop : null;
                if (coop != null && coop.GetEggCount() > 0)
                {
                    targetPlot = null;
                    targetPosition = coop.transform.position + new Vector3(0f, 1.0f, 0f);
                    pendingTask = PendingTaskType.CollectEggs;
                    execState = ExecState.MovingToTarget;
                    actionsInCurrentCycle++;
                    UpdateStatus($"Block {CurrentBlockIndex + 1}: Flying to collect Eggs...");
                    UpdateWorldLabel("FIBO Bot\n-> Collect Eggs");
                    return;
                }
                AdvanceToNextBlock();
                continue;
            }

            if (instr.blockType == BlockType.FeedCows)
            {
                CowBarn barn = sm != null ? sm.cowBarn : CowBarn.Instance;
                if (barn != null && barn.IsUnlocked && fm != null && fm.cornCount >= 1 && barn.FeedRemainingSeconds < barn.feedDurationSeconds - 5f)
                {
                    targetPlot = null;
                    targetPosition = barn.transform.position + new Vector3(0f, 0.8f, 0f);
                    pendingTask = PendingTaskType.FeedCows;
                    execState = ExecState.MovingToTarget;
                    actionsInCurrentCycle++;
                    UpdateStatus($"Block {CurrentBlockIndex + 1}: Flying to feed Cows...");
                    UpdateWorldLabel("FIBO Bot\n-> Feed Cows");
                    return;
                }
                AdvanceToNextBlock();
                continue;
            }

            if (instr.blockType == BlockType.CollectBarnMilk)
            {
                CowBarn barn = sm != null ? sm.cowBarn : CowBarn.Instance;
                if (barn != null && barn.IsUnlocked && barn.GetMilkCount() > 0)
                {
                    targetPlot = null;
                    targetPosition = barn.transform.position + new Vector3(0f, 0.8f, 0f);
                    pendingTask = PendingTaskType.CollectMilk;
                    execState = ExecState.MovingToTarget;
                    actionsInCurrentCycle++;
                    UpdateStatus($"Block {CurrentBlockIndex + 1}: Flying to collect Milk...");
                    UpdateWorldLabel("FIBO Bot\n-> Collect Milk");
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
        var sm = ShopManager.Instance;
        if (pendingTask == PendingTaskType.HarvestPlot && targetPlot != null)
        {
            CropType harvestedType = targetPlot.CurrentCropType;
            if (targetPlot.Harvest())
            {
                FarmManager.Instance?.RecordBotAction();
                UpdateStatus($"Harvested {FarmManager.GetCropDisplayName(harvestedType)} from Plot #{targetPlot.plotIndex}!");
                UpdateWorldLabel($"FIBO Bot\nHarvested #{targetPlot.plotIndex}");
            }
        }
        else if (pendingTask == PendingTaskType.PlantPlot && targetPlot != null)
        {
            if (targetPlot.Plant(pendingCropToPlant))
            {
                FarmManager.Instance?.RecordBotAction();
                string cName = FarmManager.GetCropDisplayName(pendingCropToPlant);
                UpdateStatus($"Planted {cName} on Plot #{targetPlot.plotIndex}!");
                UpdateWorldLabel($"FIBO Bot\nPlanted {cName}");
            }
        }
        else if (pendingTask == PendingTaskType.FeedChickens)
        {
            ChickenCoop coop = sm != null ? sm.chickenCoop : null;
            if (coop != null && coop.TryFeed())
            {
                FarmManager.Instance?.RecordBotAction();
                UpdateStatus("Fed Chickens 1 Rice (90s)!");
                UpdateWorldLabel("FIBO Bot\nFed Hens!");
            }
        }
        else if (pendingTask == PendingTaskType.CollectEggs)
        {
            ChickenCoop coop = sm != null ? sm.chickenCoop : null;
            if (coop != null)
            {
                int count = coop.CollectEggs();
                if (count > 0)
                {
                    FarmManager.Instance?.RecordBotAction();
                    UpdateStatus($"Collected {count} Eggs!");
                    UpdateWorldLabel($"FIBO Bot\n+{count} Eggs");
                }
            }
        }
        else if (pendingTask == PendingTaskType.FeedCows)
        {
            CowBarn barn = sm != null ? sm.cowBarn : CowBarn.Instance;
            if (barn != null && barn.TryFeed())
            {
                FarmManager.Instance?.RecordBotAction();
                UpdateStatus("Fed Cows 1 Corn (90s)!");
                UpdateWorldLabel("FIBO Bot\nFed Cows!");
            }
        }
        else if (pendingTask == PendingTaskType.CollectMilk)
        {
            CowBarn barn = sm != null ? sm.cowBarn : CowBarn.Instance;
            if (barn != null)
            {
                int count = barn.CollectMilk();
                if (count > 0)
                {
                    FarmManager.Instance?.RecordBotAction();
                    UpdateStatus($"Collected {count} Milk!");
                    UpdateWorldLabel($"FIBO Bot\n+{count} Milk");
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
        return ShopManager.Instance != null ? ShopManager.Instance.GetBotActionDelay() : 0.40f;
    }

    private void AdvanceToNextBlock()
    {
        CurrentBlockIndex++;
        if (CurrentBlockIndex >= program.Count)
        {
            CurrentBlockIndex = 0;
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
        CurrentBlockIndex = ifIndex + 1;
        AdvanceToNextBlock();
    }

    private bool EvaluateCondition(CodeBlockInstruction instr)
    {
        var fm = FarmManager.Instance;
        var sm = ShopManager.Instance;
        if (fm == null) return false;

        ChickenCoop coop = sm != null ? sm.chickenCoop : null;
        CowBarn barn = sm != null ? sm.cowBarn : CowBarn.Instance;

        return instr.blockType switch
        {
            BlockType.IfAnyPlotReady => FindFirstPlot(p => p.IsReady()) != null,
            BlockType.IfAnyPlotEmpty => FindFirstPlot(p => p.IsEmpty()) != null,
            BlockType.IfChickensHungry => coop != null && coop.IsHungry,
            BlockType.IfCowsHungry => barn != null && barn.IsUnlocked && barn.IsHungry,
            BlockType.IfCoopEggsAtLeast => coop != null && coop.GetEggCount() >= instr.paramValue,
            BlockType.IfBarnMilkAtLeast => barn != null && barn.IsUnlocked && barn.GetMilkCount() >= instr.paramValue,
            BlockType.IfSeedCountBelow => fm.GetSeedCount(instr.TargetAsCrop) < instr.paramValue,
            BlockType.IfStockAtLeast => GetItemStock(fm, instr.TargetEnum) >= instr.paramValue,
            BlockType.IfSellPriceAtLeast => GetItemSellPrice(fm, instr.TargetEnum) >= instr.paramValue,
            BlockType.IfMoneyAtLeast => fm.money >= instr.paramValue,
            _ => false
        };
    }

    private static int GetItemStock(FarmManager fm, FarmItemTarget item) => item switch
    {
        FarmItemTarget.Rice => fm.riceCount,
        FarmItemTarget.Corn => fm.cornCount,
        FarmItemTarget.Durian => fm.durianCount,
        FarmItemTarget.Egg => fm.eggCount,
        FarmItemTarget.Milk => fm.milkCount,
        _ => 0
    };

    private static int GetItemSellPrice(FarmManager fm, FarmItemTarget item) => item switch
    {
        FarmItemTarget.Rice => fm.riceSellPrice,
        FarmItemTarget.Corn => fm.cornSellPrice,
        FarmItemTarget.Durian => fm.durianSellPrice,
        FarmItemTarget.Egg => fm.eggSellPrice,
        FarmItemTarget.Milk => fm.milkSellPrice,
        _ => 0
    };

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
            botWorldLabel.text = text;
    }
}
