using System;
using System.Collections.Generic;
using UnityEngine;

public enum BlockType
{
    IfAnyPlotReady = 0,
    IfAnyPlotEmpty = 1,
    IfCoopEggsAtLeast = 2,
    IfRiceStockAtLeast = 3,
    IfEggStockAtLeast = 4,
    IfRicePriceAtLeast = 5,
    IfEggPriceAtLeast = 6,
    IfMoneyAtLeast = 7,
    EndIf = 8,

    HarvestReadyPlot = 10,
    PlantEmptyPlot = 11,
    CollectCoopEggs = 12,
    SellAllRice = 13,
    SellAllEggs = 14,
    WaitSeconds = 15
}

[Serializable]
public class CodeBlockInstruction
{
    public BlockType blockType;
    public int paramValue;

    public CodeBlockInstruction() { }

    public CodeBlockInstruction(BlockType type, int param = 0)
    {
        blockType = type;
        paramValue = param != 0 ? param : BlockCodeHelper.GetDefaultParam(type);
    }

    public CodeBlockInstruction Clone()
    {
        return new CodeBlockInstruction(blockType, paramValue);
    }
}

public static class BlockCodeHelper
{
    public static readonly BlockType[] PaletteOrder =
    {
        BlockType.HarvestReadyPlot,
        BlockType.PlantEmptyPlot,
        BlockType.CollectCoopEggs,
        BlockType.SellAllRice,
        BlockType.SellAllEggs,
        BlockType.WaitSeconds,
        BlockType.IfAnyPlotReady,
        BlockType.IfAnyPlotEmpty,
        BlockType.IfCoopEggsAtLeast,
        BlockType.IfMoneyAtLeast,
        BlockType.IfRicePriceAtLeast,
        BlockType.IfEggPriceAtLeast,
        BlockType.IfRiceStockAtLeast,
        BlockType.IfEggStockAtLeast,
        BlockType.EndIf
    };

    public static bool IsCondition(BlockType t)
    {
        return t == BlockType.IfAnyPlotReady ||
               t == BlockType.IfAnyPlotEmpty ||
               t == BlockType.IfCoopEggsAtLeast ||
               t == BlockType.IfRiceStockAtLeast ||
               t == BlockType.IfEggStockAtLeast ||
               t == BlockType.IfRicePriceAtLeast ||
               t == BlockType.IfEggPriceAtLeast ||
               t == BlockType.IfMoneyAtLeast;
    }

    public static bool HasParameter(BlockType t)
    {
        return t == BlockType.IfCoopEggsAtLeast ||
               t == BlockType.IfRiceStockAtLeast ||
               t == BlockType.IfEggStockAtLeast ||
               t == BlockType.IfRicePriceAtLeast ||
               t == BlockType.IfEggPriceAtLeast ||
               t == BlockType.IfMoneyAtLeast ||
               t == BlockType.WaitSeconds;
    }

    public static int GetDefaultParam(BlockType t) => t switch
    {
        BlockType.IfCoopEggsAtLeast => 3,
        BlockType.IfRiceStockAtLeast => 3,
        BlockType.IfEggStockAtLeast => 3,
        BlockType.IfRicePriceAtLeast => 18,
        BlockType.IfEggPriceAtLeast => 28,
        BlockType.IfMoneyAtLeast => 25,
        BlockType.WaitSeconds => 1,
        _ => 0
    };

    public static int GetNextParamValue(BlockType t, int current)
    {
        int[] options = t switch
        {
            BlockType.IfCoopEggsAtLeast => new[] { 1, 3, 5, 10 },
            BlockType.IfRiceStockAtLeast => new[] { 1, 3, 5, 10 },
            BlockType.IfEggStockAtLeast => new[] { 1, 3, 5, 10 },
            BlockType.IfRicePriceAtLeast => new[] { 12, 15, 18, 21 },
            BlockType.IfEggPriceAtLeast => new[] { 20, 25, 28, 32 },
            BlockType.IfMoneyAtLeast => new[] { 10, 25, 50, 100 },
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

    public static string GetPaletteLabel(BlockType t) => t switch
    {
        BlockType.IfAnyPlotReady => "+ IF Any Plot Ready",
        BlockType.IfAnyPlotEmpty => "+ IF Any Plot Empty",
        BlockType.IfCoopEggsAtLeast => "+ IF Coop Eggs >= N",
        BlockType.IfRiceStockAtLeast => "+ IF Rice Stock >= N",
        BlockType.IfEggStockAtLeast => "+ IF Egg Stock >= N",
        BlockType.IfRicePriceAtLeast => "+ IF Rice Price >= $N",
        BlockType.IfEggPriceAtLeast => "+ IF Egg Price >= $N",
        BlockType.IfMoneyAtLeast => "+ IF Money >= $N",
        BlockType.EndIf => "+ END IF",
        BlockType.HarvestReadyPlot => "+ Harvest Ready Plot",
        BlockType.PlantEmptyPlot => "+ Plant Empty Plot",
        BlockType.CollectCoopEggs => "+ Collect Coop Eggs",
        BlockType.SellAllRice => "+ Sell All Rice",
        BlockType.SellAllEggs => "+ Sell All Eggs",
        BlockType.WaitSeconds => "+ Wait N sec",
        _ => t.ToString()
    };

    public static string GetProgramBaseTitle(BlockType t) => t switch
    {
        BlockType.IfAnyPlotReady => "IF Any Plot is Ready",
        BlockType.IfAnyPlotEmpty => "IF Any Plot is Empty",
        BlockType.IfCoopEggsAtLeast => "IF Coop Eggs >=",
        BlockType.IfRiceStockAtLeast => "IF Rice Stock >=",
        BlockType.IfEggStockAtLeast => "IF Egg Stock >=",
        BlockType.IfRicePriceAtLeast => "IF Market Rice >=",
        BlockType.IfEggPriceAtLeast => "IF Market Egg >=",
        BlockType.IfMoneyAtLeast => "IF Money >=",
        BlockType.EndIf => "END IF",
        BlockType.HarvestReadyPlot => "Harvest Ready Plot",
        BlockType.PlantEmptyPlot => "Plant Empty Plot",
        BlockType.CollectCoopEggs => "Collect Coop Eggs",
        BlockType.SellAllRice => "Sell All Rice",
        BlockType.SellAllEggs => "Sell All Eggs",
        BlockType.WaitSeconds => "Wait",
        _ => t.ToString()
    };

    public static string FormatParamChip(CodeBlockInstruction b)
    {
        if (b == null || !HasParameter(b.blockType)) return "";
        return b.blockType switch
        {
            BlockType.IfRicePriceAtLeast or BlockType.IfEggPriceAtLeast or BlockType.IfMoneyAtLeast => $"${b.paramValue}",
            BlockType.WaitSeconds => $"{b.paramValue}s",
            _ => $"{b.paramValue}"
        };
    }

    public static Color GetBlockColor(BlockType t)
    {
        if (IsCondition(t)) return new Color(0.14f, 0.36f, 0.58f, 1f);
        if (t == BlockType.EndIf) return new Color(0.18f, 0.28f, 0.42f, 1f);
        return t switch
        {
            BlockType.HarvestReadyPlot or BlockType.PlantEmptyPlot or BlockType.CollectCoopEggs
                => new Color(0.14f, 0.45f, 0.28f, 1f),
            BlockType.SellAllRice or BlockType.SellAllEggs
                => new Color(0.56f, 0.36f, 0.12f, 1f),
            BlockType.WaitSeconds
                => new Color(0.32f, 0.26f, 0.48f, 1f),
            _ => new Color(0.22f, 0.26f, 0.34f, 1f)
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

            new CodeBlockInstruction(BlockType.IfMoneyAtLeast, 25),
            new CodeBlockInstruction(BlockType.IfAnyPlotEmpty),
            new CodeBlockInstruction(BlockType.PlantEmptyPlot),
            new CodeBlockInstruction(BlockType.EndIf),
            new CodeBlockInstruction(BlockType.EndIf),

            new CodeBlockInstruction(BlockType.IfCoopEggsAtLeast, 3),
            new CodeBlockInstruction(BlockType.CollectCoopEggs),
            new CodeBlockInstruction(BlockType.EndIf),

            new CodeBlockInstruction(BlockType.IfRicePriceAtLeast, 15),
            new CodeBlockInstruction(BlockType.SellAllRice),
            new CodeBlockInstruction(BlockType.EndIf),

            new CodeBlockInstruction(BlockType.IfEggPriceAtLeast, 25),
            new CodeBlockInstruction(BlockType.SellAllEggs),
            new CodeBlockInstruction(BlockType.EndIf),

            new CodeBlockInstruction(BlockType.WaitSeconds, 1)
        };
    }
}
