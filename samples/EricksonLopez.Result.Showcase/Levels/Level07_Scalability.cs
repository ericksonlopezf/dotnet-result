// Copyright © Erickson Lopez. MIT License.
using System;
using System.Threading.Tasks;
using EricksonLopez.Result.Sample.Examples;

namespace EricksonLopez.Result.Showcase.Levels;

/// <summary>
/// Level 7 — Scalability: State-passing alloc-free operations and advanced combine/merge.
/// </summary>
public static class Level07_Scalability
{
    public static async Task RunAsync()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("\n════════════════════════════════════════════════════════════════════════════════");
        Console.WriteLine(" LEVEL 07: SCALABILITY (ALLOC-FREE STATE-PASSING & COMBINATION)");
        Console.WriteLine("════════════════════════════════════════════════════════════════════════════════");
        Console.ResetColor();

        StatePassingAllocFree.Run();
        CombineAndMergeAdvanced.Run();

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("\n [✓] Level 07 Scalability completed successfully.");
        Console.ResetColor();
        await Task.CompletedTask;
    }
}
