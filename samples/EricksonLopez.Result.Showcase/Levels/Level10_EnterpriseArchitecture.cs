// Copyright © Erickson Lopez. MIT License.
using System;
using System.Threading.Tasks;
using EricksonLopez.Result.Sample.Examples;

namespace EricksonLopez.Result.Showcase.Levels;

/// <summary>
/// Level 10 — Enterprise Architecture: Advanced API coverage and patterns.
/// </summary>
public static class Level10_EnterpriseArchitecture
{
    public static async Task RunAsync()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("\n════════════════════════════════════════════════════════════════════════════════");
        Console.WriteLine(" LEVEL 10: ENTERPRISE ARCHITECTURE (ADVANCED API PATTERNS)");
        Console.WriteLine("════════════════════════════════════════════════════════════════════════════════");
        Console.ResetColor();

        AdvancedApiCoverage.Run();

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("\n [✓] Level 10 Enterprise Architecture completed successfully.");
        Console.ResetColor();
        await Task.CompletedTask;
    }
}
