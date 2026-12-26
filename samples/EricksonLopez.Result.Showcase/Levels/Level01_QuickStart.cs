// Copyright © Erickson Lopez. MIT License.
using System;
using System.Threading.Tasks;
using EricksonLopez.Result.Sample.Examples;

namespace EricksonLopez.Result.Showcase.Levels;

/// <summary>
/// Level 1 — Quick Start: Basic creation and matching.
/// </summary>
public static class Level01_QuickStart
{
    public static async Task RunAsync()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("\n════════════════════════════════════════════════════════════════════════════════");
        Console.WriteLine(" LEVEL 01: QUICK START (BASIC CREATION & MATCHING)");
        Console.WriteLine("════════════════════════════════════════════════════════════════════════════════");
        Console.ResetColor();

        BasicCreation.Run();
        MatchingAndExecuting.Run();

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("\n [✓] Level 01 Quick Start completed successfully.");
        Console.ResetColor();
        await Task.CompletedTask;
    }
}
