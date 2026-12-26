// Copyright © Erickson Lopez. MIT License.
using System;
using System.Threading.Tasks;
using EricksonLopez.Result.Sample.Examples;

namespace EricksonLopez.Result.Showcase.Levels;

/// <summary>
/// Level 2 — Configuration: Errors, builders, error equality, and well-known errors.
/// </summary>
public static class Level02_Configuration
{
    public static async Task RunAsync()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("\n════════════════════════════════════════════════════════════════════════════════");
        Console.WriteLine(" LEVEL 02: CONFIGURATION (ERRORS, BUILDERS & EQUALITY)");
        Console.WriteLine("════════════════════════════════════════════════════════════════════════════════");
        Console.ResetColor();

        ErrorsAndBuilders.Run();
        GenericResult.Run();
        ErrorEqualityAndMutation.Run();
        WellKnownErrorsAndTry.Run();

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("\n [✓] Level 02 Configuration completed successfully.");
        Console.ResetColor();
        await Task.CompletedTask;
    }
}
