using System;
using System.Collections.Generic;
using UnityEngine;

public enum FarmItemTarget
{
    Rice = 0,
    Corn = 1,
    Durian = 2,
    Egg = 3,
    Milk = 4
}

public enum BlockType
{
    // Conditions (C-Block headers)
    IfAnyPlotReady = 0,
    IfAnyPlotEmpty = 1,
    IfChickensHungry = 2,
    IfCowsHungry = 3,
    IfCoopEggsAtLeast = 4,
    IfBarnMilkAtLeast = 5,
    IfSeedCountBelow = 6,
    IfStockAtLeast = 7,
    IfSellPriceAtLeast = 8,
    IfMoneyAtLeast = 9,
    EndIf = 10,

    // Actions (Interlocking Lego bricks)
    BuySeed = 20,
    PlantCrop = 21,
    HarvestReadyPlot = 22,
    FeedChickens = 23,
    CollectCoopEggs = 24,
    FeedCows = 25,
    CollectBarnMilk = 26,
    SellProduce = 27,
    WaitSeconds = 28
}

[Serializable]
public class CodeBlockInstruction
{
    public BlockType blockType;
    public int itemTarget; // FarmItemTarget cast to int
    public int paramValue;

    public CodeBlockInstruction() { }

    public CodeBlockInstruction(BlockType type, FarmItemTarget target = FarmItemTarget.Rice, int param = 0)
    {
        blockType = type;
        itemTarget = (int)target;
        paramValue = param != 0 ? param : BlockCodeHelper.GetDefaultParam(type, target);
    }

    public FarmItemTarget TargetEnum => (FarmItemTarget)Mathf.Clamp(itemTarget, 0, 4);

    public CropType TargetAsCrop => (CropType)Mathf.Clamp(itemTarget, 0, 2);

    public CodeBlockInstruction Clone()
    {
        return new CodeBlockInstruction
        {
            blockType = blockType,
            itemTarget = itemTarget,
            paramValue = paramValue
        };
    }
}

public static class BlockCodeHelper
{
    public static readonly BlockType[] PaletteOrder =
    {
        BlockType.BuySeed,
        BlockType.PlantCrop,
        BlockType.HarvestReadyPlot,
        BlockType.FeedChickens,
        BlockType.CollectCoopEggs,
        BlockType.FeedCows,
        BlockType.CollectBarnMilk,
        BlockType.SellProduce,
        BlockType.WaitSeconds,

        BlockType.IfAnyPlotReady,
        BlockType.IfAnyPlotEmpty,
        BlockType.IfChickensHungry,
        BlockType.IfCowsHungry,
        BlockType.IfSeedCountBelow,
        BlockType.IfCoopEggsAtLeast,
        BlockType.IfBarnMilkAtLeast,
        BlockType.IfStockAtLeast,
        BlockType.IfSellPriceAtLeast,
        BlockType.IfMoneyAtLeast,
        BlockType.EndIf
    };

    public static bool IsCondition(BlockType t)
    {
        return t == BlockType.IfAnyPlotReady ||
               t == BlockType.IfAnyPlotEmpty ||
               t == BlockType.IfChickensHungry ||
               t == BlockType.IfCowsHungry ||
               t == BlockType.IfCoopEggsAtLeast ||
               t == BlockType.IfBarnMilkAtLeast ||
               t == BlockType.IfSeedCountBelow ||
               t == BlockType.IfStockAtLeast ||
               t == BlockType.IfSellPriceAtLeast ||
               t == BlockType.IfMoneyAtLeast;
    }

    public static bool HasItemTarget(BlockType t)
    {
        return t == BlockType.BuySeed ||
               t == BlockType.PlantCrop ||
               t == BlockType.SellProduce ||
               t == BlockType.IfSeedCountBelow ||
               t == BlockType.IfStockAtLeast ||
               t == BlockType.IfSellPriceAtLeast;
    }

    public static bool IsCropOnlyTarget(BlockType t)
    {
        return t == BlockType.BuySeed ||
               t == BlockType.PlantCrop ||
               t == BlockType.IfSeedCountBelow;
    }

    public static bool HasNumericParam(BlockType t)
    {
        return t == BlockType.IfCoopEggsAtLeast ||
               t == BlockType.IfBarnMilkAtLeast ||
               t == BlockType.IfSeedCountBelow ||
               t == BlockType.IfStockAtLeast ||
               t == BlockType.IfSellPriceAtLeast ||
               t == BlockType.IfMoneyAtLeast ||
               t == BlockType.WaitSeconds;
    }

    public static int GetDefaultParam(BlockType t, FarmItemTarget item = FarmItemTarget.Rice)
    {
        return t switch
        {
            BlockType.IfCoopEggsAtLeast => 2,
            BlockType.IfBarnMilkAtLeast => 2,
            BlockType.IfSeedCountBelow => 2,
            BlockType.IfStockAtLeast => 2,
            BlockType.IfSellPriceAtLeast => GetPriceThresholds(item)[1],
            BlockType.IfMoneyAtLeast => 30,
            BlockType.WaitSeconds => 1,
            _ => 0
        };
    }

    private static int[] GetPriceThresholds(FarmItemTarget item) => item switch
    {
        FarmItemTarget.Rice => new[] { 14, 16, 19, 22 },
        FarmItemTarget.Corn => new[] { 32, 38, 44, 48 },
        FarmItemTarget.Durian => new[] { 85, 95, 110, 125 },
        FarmItemTarget.Egg => new[] { 20, 25, 30, 33 },
        FarmItemTarget.Milk => new[] { 48, 55, 64, 70 },
        _ => new[] { 15, 20, 30, 50 }
    };

    public static FarmItemTarget GetNextItemTarget(BlockType t, FarmItemTarget current)
    {
        int maxCount = IsCropOnlyTarget(t) ? 3 : 5;
        int next = (((int)current) + 1) % maxCount;
        return (FarmItemTarget)next;
    }

    public static int GetNextParamValue(BlockType t, FarmItemTarget item, int current)
    {
        int[] options = t switch
        {
            BlockType.IfCoopEggsAtLeast => new[] { 1, 2, 5, 10 },
            BlockType.IfBarnMilkAtLeast => new[] { 1, 2, 5, 8 },
            BlockType.IfSeedCountBelow => new[] { 1, 2, 4, 6 },
            BlockType.IfStockAtLeast => new[] { 1, 2, 4, 8 },
            BlockType.IfSellPriceAtLeast => GetPriceThresholds(item),
            BlockType.IfMoneyAtLeast => new[] { 15, 30, 60, 120 },
            BlockType.WaitSeconds => new[] { 1, 2, 3, 5 },
            _ => Array.Empty<int>()
        };

        if (options.Length == 0) return 0;
        for (int i = 0; i < options.Length; i++)
        {
            if (options[i] == current)
                return options[(i + 1) % options.Length];
        }
        return options[0];
    }

    public static string GetItemName(FarmItemTarget item) => item switch
    {
        FarmItemTarget.Rice => "Rice",
        FarmItemTarget.Corn => "Corn",
        FarmItemTarget.Durian => "Durian",
        FarmItemTarget.Egg => "Eggs",
        FarmItemTarget.Milk => "Milk",
        _ => "Rice"
    };

    public static string GetPaletteLabel(BlockType t) => t switch
    {
        BlockType.BuySeed => "Buy Seed [Crop]",
        BlockType.PlantCrop => "Plant [Crop]",
        BlockType.HarvestReadyPlot => "Harvest Ready Plot",
        BlockType.FeedChickens => "Feed Chickens (1 Rice)",
        BlockType.CollectCoopEggs => "Collect Coop Eggs",
        BlockType.FeedCows => "Feed Cows (1 Corn)",
        BlockType.CollectBarnMilk => "Collect Barn Milk",
        BlockType.SellProduce => "Sell All [Item]",
        BlockType.WaitSeconds => "Wait [N] sec",

        BlockType.IfAnyPlotReady => "IF Any Plot Ready",
        BlockType.IfAnyPlotEmpty => "IF Any Plot Empty",
        BlockType.IfChickensHungry => "IF Chickens Hungry",
        BlockType.IfCowsHungry => "IF Cows Hungry",
        BlockType.IfSeedCountBelow => "IF Seeds [Crop] < N",
        BlockType.IfCoopEggsAtLeast => "IF Coop Eggs >= N",
        BlockType.IfBarnMilkAtLeast => "IF Barn Milk >= N",
        BlockType.IfStockAtLeast => "IF Stock [Item] >= N",
        BlockType.IfSellPriceAtLeast => "IF Price [Item] >= $N",
        BlockType.IfMoneyAtLeast => "IF Money >= $N",
        BlockType.EndIf => "END IF",
        _ => t.ToString()
    };

    public static string GetProgramBaseTitle(BlockType t) => t switch
    {
        BlockType.BuySeed => "Buy 1 Seed",
        BlockType.PlantCrop => "Plant Crop",
        BlockType.HarvestReadyPlot => "Harvest Ready Plot",
        BlockType.FeedChickens => "Feed Chickens (1 Rice)",
        BlockType.CollectCoopEggs => "Collect Coop Eggs",
        BlockType.FeedCows => "Feed Cows (1 Corn)",
        BlockType.CollectBarnMilk => "Collect Barn Milk",
        BlockType.SellProduce => "Sell All",
        BlockType.WaitSeconds => "Wait",

        BlockType.IfAnyPlotReady => "IF Any Plot Ready",
        BlockType.IfAnyPlotEmpty => "IF Any Plot Empty",
        BlockType.IfChickensHungry => "IF Chickens Hungry",
        BlockType.IfCowsHungry => "IF Cows Hungry",
        BlockType.IfSeedCountBelow => "IF Seeds <",
        BlockType.IfCoopEggsAtLeast => "IF Coop Eggs >=",
        BlockType.IfBarnMilkAtLeast => "IF Barn Milk >=",
        BlockType.IfStockAtLeast => "IF Stock >=",
        BlockType.IfSellPriceAtLeast => "IF Price >=",
        BlockType.IfMoneyAtLeast => "IF Money >=",
        BlockType.EndIf => "END IF",
        _ => t.ToString()
    };

    public static string FormatParamChip(CodeBlockInstruction b)
    {
        if (b == null || !HasNumericParam(b.blockType)) return "";
        return b.blockType switch
        {
            BlockType.IfSellPriceAtLeast or BlockType.IfMoneyAtLeast => $"${b.paramValue}",
            BlockType.WaitSeconds => $"{b.paramValue}s",
            _ => $"{b.paramValue}"
        };
    }

    public static Color GetBlockColor(BlockType t)
    {
        if (IsCondition(t)) return new Color(0.16f, 0.48f, 0.82f, 1f);     // KidBright Logic Blue
        if (t == BlockType.EndIf) return new Color(0.14f, 0.36f, 0.64f, 1f);

        return t switch
        {
            BlockType.BuySeed or BlockType.PlantCrop or BlockType.HarvestReadyPlot
                => new Color(0.16f, 0.62f, 0.34f, 1f),                     // KidBright Sensor/Farm Green
            BlockType.FeedChickens or BlockType.CollectCoopEggs or BlockType.FeedCows or BlockType.CollectBarnMilk
                => new Color(0.82f, 0.42f, 0.20f, 1f),                     // Warm Livestock Coral-Orange
            BlockType.SellProduce
                => new Color(0.76f, 0.54f, 0.12f, 1f),                     // Market Gold
            BlockType.WaitSeconds
                => new Color(0.46f, 0.32f, 0.72f, 1f),                     // Timing Purple
            _ => new Color(0.26f, 0.30f, 0.38f, 1f)
        };
    }

    public static int[] ComputeIndentLevels(IList<CodeBlockInstruction> blocks)
    {
        if (blocks == null) return Array.Empty<int>();
        int[] indents = new int[blocks.Count];
        int depth = 0;
        for (int i = 0; i < blocks.Count; i++)
        {
            var bt = blocks[i].blockType;
            if (bt == BlockType.EndIf)
            {
                depth = Mathf.Max(0, depth - 1);
                indents[i] = depth;
            }
            else
            {
                indents[i] = depth;
                if (IsCondition(bt))
                {
                    depth = Mathf.Min(4, depth + 1);
                }
            }
        }
        return indents;
    }

    public static List<CodeBlockInstruction> CreateSmartStarterProgram()
    {
        return new List<CodeBlockInstruction>
        {
            new CodeBlockInstruction(BlockType.IfAnyPlotReady),
            new CodeBlockInstruction(BlockType.HarvestReadyPlot),
            new CodeBlockInstruction(BlockType.EndIf),

            new CodeBlockInstruction(BlockType.IfChickensHungry),
            new CodeBlockInstruction(BlockType.FeedChickens),
            new CodeBlockInstruction(BlockType.EndIf),

            new CodeBlockInstruction(BlockType.IfCowsHungry),
            new CodeBlockInstruction(BlockType.FeedCows),
            new CodeBlockInstruction(BlockType.EndIf),

            new CodeBlockInstruction(BlockType.IfSeedCountBelow, FarmItemTarget.Rice, 2),
            new CodeBlockInstruction(BlockType.IfMoneyAtLeast, FarmItemTarget.Rice, 30),
            new CodeBlockInstruction(BlockType.BuySeed, FarmItemTarget.Rice),
            new CodeBlockInstruction(BlockType.EndIf),
            new CodeBlockInstruction(BlockType.EndIf),

            new CodeBlockInstruction(BlockType.IfAnyPlotEmpty),
            new CodeBlockInstruction(BlockType.PlantCrop, FarmItemTarget.Rice),
            new CodeBlockInstruction(BlockType.EndIf),

            new CodeBlockInstruction(BlockType.IfCoopEggsAtLeast, FarmItemTarget.Egg, 2),
            new CodeBlockInstruction(BlockType.CollectCoopEggs),
            new CodeBlockInstruction(BlockType.SellProduce, FarmItemTarget.Egg),
            new CodeBlockInstruction(BlockType.EndIf),

            new CodeBlockInstruction(BlockType.IfBarnMilkAtLeast, FarmItemTarget.Milk, 2),
            new CodeBlockInstruction(BlockType.CollectBarnMilk),
            new CodeBlockInstruction(BlockType.SellProduce, FarmItemTarget.Milk),
            new CodeBlockInstruction(BlockType.EndIf),

            new CodeBlockInstruction(BlockType.WaitSeconds, FarmItemTarget.Rice, 1)
        };
    }
}
