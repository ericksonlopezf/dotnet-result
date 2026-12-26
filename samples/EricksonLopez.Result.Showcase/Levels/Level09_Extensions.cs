// Copyright © Erickson Lopez. MIT License.
using System;
using System.Threading.Tasks;
using EricksonLopez.Result.Sample.Examples;

namespace EricksonLopez.Result.Showcase.Levels;

/// <summary>
/// Level 9 — Extensions: Serialization, OpenTelemetry, and gRPC status code mapping.
/// </summary>
public static class Level09_Extensions
{
    public static async Task RunAsync()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("\n════════════════════════════════════════════════════════════════════════════════");
        Console.WriteLine(" LEVEL 09: EXTENSIONS (SERIALIZATION, OPENTELEMETRY & GRPC)");
        Console.WriteLine("════════════════════════════════════════════════════════════════════════════════");
        Console.ResetColor();

        SerializationShowcase.Run();
        OpenTelemetryShowcase.Run();
        GrpcShowcase.Run();

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("\n [✓] Level 09 Extensions completed successfully.");
        Console.ResetColor();
        await Task.CompletedTask;
    }
}
