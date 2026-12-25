// Copyright © Erickson Lopez. MIT License.
using System;
using System.Threading.Tasks;
using EricksonLopez.Result.Sample.Examples;

namespace EricksonLopez.Result.Showcase.Levels;

/// <summary>
/// Level 5 — Processing: Asynchronous operations, MassTransit, and Dapr state store binding.
/// </summary>
public static class Level05_Processing
{
    public static async Task RunAsync()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("\n════════════════════════════════════════════════════════════════════════════════");
        Console.WriteLine(" LEVEL 05: PROCESSING (ASYNC PIPELINES, MASSTRANSIT & DAPR)");
        Console.WriteLine("════════════════════════════════════════════════════════════════════════════════");
        Console.ResetColor();

        await AsyncOperations.RunAsync();
        await AdvancedAsyncOperations.RunAsync();
        MassTransitShowcase.Run();
        DaprShowcase.Run();

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("\n [✓] Level 05 Processing completed successfully.");
        Console.ResetColor();
    }
}
