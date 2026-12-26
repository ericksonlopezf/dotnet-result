// Copyright © Erickson Lopez. MIT License.
using System;
using System.Threading.Tasks;
using EricksonLopez.Result.Sample.Examples;

namespace EricksonLopez.Result.Showcase.Levels;

/// <summary>
/// Level 6 — Error Handling: Cumulative validation, error transformation, and Polly resilience.
/// </summary>
public static class Level06_ErrorHandling
{
    public static async Task RunAsync()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("\n════════════════════════════════════════════════════════════════════════════════");
        Console.WriteLine(" LEVEL 06: ERROR HANDLING (CUMULATIVE VALIDATION & RESILIENCE)");
        Console.WriteLine("════════════════════════════════════════════════════════════════════════════════");
        Console.ResetColor();

        await CumulativeValidation.RunAsync();
        RecoverAndErrorTransformation.Run();
        await PollyResilienceShowcase.RunAsync();

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("\n [✓] Level 06 Error Handling completed successfully.");
        Console.ResetColor();
    }
}
