// Copyright © Erickson Lopez. MIT License.
using System;
using System.Threading.Tasks;
using EricksonLopez.Result.Sample.Examples;

namespace EricksonLopez.Result.Showcase.Levels;

/// <summary>
/// Level 3 — Real-World Use Cases: Monadic chaining, tapping, combining, maybe options, and LINQ.
/// </summary>
public static class Level03_RealWorldUseCases
{
    public static async Task RunAsync()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("\n════════════════════════════════════════════════════════════════════════════════");
        Console.WriteLine(" LEVEL 03: REAL-WORLD USE CASES (MONADIC CHAINING & LINQ)");
        Console.WriteLine("════════════════════════════════════════════════════════════════════════════════");
        Console.ResetColor();

        MappingAndChaining.Run();
        Tapping.Run();
        Combining.Run();
        await MaybeOptionType.RunAsync();
        LinqIntegration.Run();
        SafeAccessAndDeconstruct.Run();

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("\n [✓] Level 03 Real-World Use Cases completed successfully.");
        Console.ResetColor();
    }
}
