// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Threading.Tasks;
using EricksonLopez.Result;
using EricksonLopez.Result.FluentValidation;
using EricksonLopez.Result.OpenTelemetry;
using EricksonLopez.Result.Sample.Examples;
using FluentValidation.Results;

namespace EricksonLopez.Result.Showcase.Levels;

/// <summary>
/// Level 11 — Comprehensive Public API Coverage Verification Gate.
/// </summary>
public static class Level11_ComprehensiveApiCoverage
{
    public static async Task RunAsync()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("\n════════════════════════════════════════════════════════════════════════════════");
        Console.WriteLine(" LEVEL 11: COMPREHENSIVE PUBLIC API COVERAGE VERIFICATION GATE");
        Console.WriteLine("════════════════════════════════════════════════════════════════════════════════");
        Console.ResetColor();

        await ComprehensiveApiCoverageShowcase.RunAsync();

        Console.WriteLine("\n[15] Exercising Extended Observability & Validation APIs:");
        using var meter = new Meter("ShowcaseMeter");
        using var metrics = new ResultMetrics(meter, ownsMeter: true);
        metrics.TrackSuccess("ShowcaseOperation");
        metrics.TrackFailure("ShowcaseOperation", "Showcase.Error", "Validation");

        var successResult = Result.Success("ShowcasePayload");
        using var activity = new Activity("ShowcaseActivity").Start();
        successResult.TraceOnSuccess("ShowcaseOperation", activity, metrics);

        var failureResult = Result.Failure(Error.Validation("VAL001", "Invalid showcase payload"));
        failureResult.TraceOnFailure("ShowcaseOperation", activity, metrics);

        var fluentValidationResult = new ValidationResult();
        var convertedValidationResult = fluentValidationResult.ToValidationResult();
        var convertedValWithValue = fluentValidationResult.ToValidationResult("ShowcasePayload");
        Console.WriteLine($"   Validation converted: NonGeneric={convertedValidationResult.IsSuccess}, Generic={convertedValWithValue.IsSuccess}");

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("\n [✓] Level 11 Comprehensive Public API Coverage completed successfully.");
        Console.ResetColor();
    }
}
