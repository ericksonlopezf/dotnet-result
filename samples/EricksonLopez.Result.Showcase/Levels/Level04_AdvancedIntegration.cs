// Copyright © Erickson Lopez. MIT License.
using System;
using System.Threading.Tasks;
using EricksonLopez.Result.Sample.Examples;

namespace EricksonLopez.Result.Showcase.Levels;

/// <summary>
/// Level 4 — Advanced Integration: FluentValidation, MediatR, EF Core, and ASP.NET Core OpenApi.
/// </summary>
public static class Level04_AdvancedIntegration
{
    public static async Task RunAsync()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("\n════════════════════════════════════════════════════════════════════════════════");
        Console.WriteLine(" LEVEL 04: ADVANCED INTEGRATION (FRAMEWORK & ORM PIPELINES)");
        Console.WriteLine("════════════════════════════════════════════════════════════════════════════════");
        Console.ResetColor();

        await FluentValidationShowcase.RunAsync();
        await MediatRShowcase.RunAsync();
        await EntityFrameworkCoreShowcase.RunAsync();
        AspNetCoreAndOpenApiShowcase.Run();

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("\n [✓] Level 04 Advanced Integration completed successfully.");
        Console.ResetColor();
    }
}
