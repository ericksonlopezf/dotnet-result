// Copyright © Erickson Lopez. MIT License.
using System;
using System.Threading.Tasks;
using EricksonLopez.Result.Sample.Examples;

namespace EricksonLopez.Result.Showcase.Levels;

/// <summary>
/// Level 8 — Customization: Synchronous extensions, testing assertions, and domain errors generator.
/// </summary>
public static class Level08_Customization
{
    public static async Task RunAsync()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("\n════════════════════════════════════════════════════════════════════════════════");
        Console.WriteLine(" LEVEL 08: CUSTOMIZATION (TESTING ASSERTIONS & DOMAIN ERRORS)");
        Console.WriteLine("════════════════════════════════════════════════════════════════════════════════");
        Console.ResetColor();

        SyncExtensions.Run();
        TestingAssertionsExample.Run();
        TestingFrameworksShowcase.Run();
        DomainErrorsGeneratorShowcase.Run();

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("\n [✓] Level 08 Customization completed successfully.");
        Console.ResetColor();
        await Task.CompletedTask;
    }
}
