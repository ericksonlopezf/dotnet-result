// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics;
using System.Text;
using System.Threading.Tasks;
using EricksonLopez.Result.Showcase.Levels;

namespace EricksonLopez.Result.Showcase;

public static class Program
{
    private static readonly ILevel[] Levels =
    [
        new LevelAdapter(0, "Conceptual (Philosophy, ROP & Zero-Exception Flow)", Level00_Conceptual.RunAsync),
        new LevelAdapter(1, "Quick Start (Basic Creation & Matching)", Level01_QuickStart.RunAsync),
        new LevelAdapter(2, "Configuration (Errors, Builders & Equality)", Level02_Configuration.RunAsync),
        new LevelAdapter(3, "Real-World Use Cases (Monadic Chaining & LINQ)", Level03_RealWorldUseCases.RunAsync),
        new LevelAdapter(4, "Advanced Integration (Framework & ORM Pipelines)", Level04_AdvancedIntegration.RunAsync),
        new LevelAdapter(5, "Processing (Async Pipelines, MassTransit & Dapr)", Level05_Processing.RunAsync),
        new LevelAdapter(6, "Error Handling (Cumulative Validation & Resilience)", Level06_ErrorHandling.RunAsync),
        new LevelAdapter(7, "Scalability (Alloc-Free State-Passing & Combination)", Level07_Scalability.RunAsync),
        new LevelAdapter(8, "Customization (Testing Assertions & Domain Errors)", Level08_Customization.RunAsync),
        new LevelAdapter(9, "Extensions (Serialization, OpenTelemetry & gRPC)", Level09_Extensions.RunAsync),
        new LevelAdapter(10, "Enterprise Architecture (Advanced API Patterns)", Level10_EnterpriseArchitecture.RunAsync),
        new LevelAdapter(11, "Comprehensive Public API Coverage Verification Gate", Level11_ComprehensiveApiCoverage.RunAsync)
    ];

    public static async Task<int> Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        bool runAll = args.Length > 0 && (args[0] == "--all" || args[0] == "-a");

        if (runAll || Console.IsInputRedirected)
        {
            return await RunAllLevelsAsync();
        }

        while (true)
        {
            PrintHeader();
            Console.WriteLine(" Select a pedagogical level to execute:");
            Console.WriteLine(" ─────────────────────────────────────────────────────────────────────────────");
            foreach (var level in Levels)
            {
                Console.WriteLine($" [{level.LevelNumber,-2}] Level {level.LevelNumber,-2} — {level.Title}");
            }
            Console.WriteLine(" [A]  Run ALL levels sequentially");
            Console.WriteLine(" [Q]  Quit");
            Console.WriteLine(" ─────────────────────────────────────────────────────────────────────────────");
            Console.Write(" Enter an option: ");

            string? input = Console.ReadLine()?.Trim().ToUpperInvariant();
            if (input is null or "Q") break;

            try
            {
                if (input == "A")
                {
                    await RunAllLevelsAsync();
                }
                else if (int.TryParse(input, out int selectedIndex) && selectedIndex >= 0 && selectedIndex < Levels.Length)
                {
                    await Levels[selectedIndex].RunAsync();
                }
                else
                {
                    Console.WriteLine("Invalid option. Please try again.");
                }
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.Error.WriteLine($"\n[ERROR]: {ex.Message}");
                Console.ResetColor();
            }
        }

        return 0;
    }

    private static async Task<int> RunAllLevelsAsync()
    {
        PrintHeader();
        Console.WriteLine(" >> RUNNING FULL RESULT PATTERN SHOWCASE (LEVELS 0 THROUGH 11) <<\n");
        var sw = Stopwatch.StartNew();

        try
        {
            foreach (var level in Levels)
            {
                await level.RunAsync();
            }
        }
        catch (Exception ex)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.Error.WriteLine($"\n[FATAL SHOWCASE FAILURE]: {ex}");
            Console.ResetColor();
            return 1;
        }

        sw.Stop();
        Console.WriteLine("\n================================================================================");
        Console.WriteLine($" [✓] RESULT PATTERN SHOWCASE COMPLETED in {sw.ElapsedMilliseconds} ms");
        Console.WriteLine("================================================================================\n");
        return 0;
    }

    private sealed class LevelAdapter(int levelNumber, string title, Func<Task> runAction) : ILevel
    {
        public int LevelNumber { get; } = levelNumber;
        public string Title { get; } = title;
        public Task RunAsync() => runAction();
    }

    private static void PrintHeader()
    {
        try
        {
            if (!Console.IsOutputRedirected)
            {
                Console.Clear();
            }
        }
        catch
        {
            // Ignore when running in redirected / non-interactive console
        }

        Console.ForegroundColor = ConsoleColor.Blue;
        Console.WriteLine(@"╔══════════════════════════════════════════════════════════════════════════════╗");
        Console.WriteLine(@"║                    ERICKSONLOPEZ.RESULT — OFFICIAL SHOWCASE                  ║");
        Console.WriteLine(@"║            Executable Reference Implementation & Progressive API Guide       ║");
        Console.WriteLine(@"╚══════════════════════════════════════════════════════════════════════════════╝");
        Console.ResetColor();
    }
}
