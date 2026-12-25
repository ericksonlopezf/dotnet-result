// Copyright © Erickson Lopez. MIT License.
using System;
using System.Threading.Tasks;
using EricksonLopez.Result;

namespace EricksonLopez.Result.Showcase.Levels;

/// <summary>
/// Level 0 — Conceptual: Result pattern philosophy, Railway-Oriented Programming, and zero-exception control flow.
/// </summary>
public static class Level00_Conceptual
{
    public static async Task RunAsync()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("\n════════════════════════════════════════════════════════════════════════════════");
        Console.WriteLine(" LEVEL 00: CONCEPTUAL (RAILWAY-ORIENTED PROGRAMMING & RESULT PATTERN)");
        Console.WriteLine("════════════════════════════════════════════════════════════════════════════════");
        Console.ResetColor();

        Console.WriteLine("1. Problem Statement:");
        Console.WriteLine("   Traditional .NET applications often use exceptions for normal control flow (e.g. ValidationException, NotFoundException).");
        Console.WriteLine("   Exceptions incur massive stack-trace collection overhead and create non-deterministic control flow.");

        Console.WriteLine("\n2. Railway-Oriented Programming (ROP):");
        Console.WriteLine("   Operations represent two rails: Success (Happy path) and Failure (Error path).");
        Console.WriteLine("   Once a step fails, subsequent monadic operations bypass computation and preserve the failure.");

        Result<int> successPath = Result.Success(100)
            .Map(x => x * 2)
            .Map(x => x + 50);

        Console.WriteLine($"   Success Rail: IsSuccess={successPath.IsSuccess}, Value={successPath.Match(v => v.ToString(), err => err.Code)}");

        Result<int> failurePath = Result.Success(100)
            .Bind<int>(_ => Result.Failure<int>(Error.Validation("ERR01", "Value out of range.")))
            .Map(x => x * 2);

        Console.WriteLine($"   Failure Rail: IsFailure={failurePath.IsFailure}, ErrorCode={failurePath.Error.Code}");

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("\n [✓] Level 00 Conceptual completed successfully.");
        Console.ResetColor();
        await Task.CompletedTask;
    }
}
