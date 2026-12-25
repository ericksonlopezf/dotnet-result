// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics;
using System.IO;
using Xunit;

namespace EricksonLopez.Result.Tests.Audit;

/// <summary>
/// Automated verification tests for scripts/verify-benchmark-gate.ps1
/// (RESULT-AUDIT-PERF-001, RESULT-AUDIT-CICD-002).
/// </summary>
public sealed class BenchmarkGateScriptTests : IDisposable
{
    private readonly string _tempDir;
    private readonly string _scriptPath;

    public BenchmarkGateScriptTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "dotnet-result-bench-gate-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
        _scriptPath = FindRepoFile("scripts/verify-benchmark-gate.ps1");
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_tempDir))
                Directory.Delete(_tempDir, recursive: true);
        }
        catch
        {
            // Best-effort cleanup of temp directory.
        }
    }

    [Fact]
    public void BenchmarkGate_WhenReportDirectoryHasNoReports_FailsClosedWithExitCode1()
    {
        var (exitCode, output) = RunGate(_tempDir, Path.Combine(_tempDir, "baseline.json"), includeBaselineArg: false);

        Assert.Equal(1, exitCode);
        Assert.Contains("No BenchmarkDotNet JSON reports", output);
    }

    [Fact]
    public void BenchmarkGate_WhenReportJsonIsMalformed_FailsClosedWithExitCode1()
    {
        var reportPath = Path.Combine(_tempDir, "Sample-report-full-compressed.json");
        File.WriteAllText(reportPath, "{ invalid json ");

        var (exitCode, output) = RunGate(_tempDir, Path.Combine(_tempDir, "baseline.json"), includeBaselineArg: false);

        Assert.Equal(1, exitCode);
        Assert.Contains("Malformed JSON", output);
    }

    [Fact]
    public void BenchmarkGate_WhenBenchmarksArrayIsMissingOrEmpty_FailsClosedWithExitCode1()
    {
        var reportPath = Path.Combine(_tempDir, "Sample-report-full-compressed.json");
        File.WriteAllText(reportPath, """{"Title":"Empty","Benchmarks":[]}""");

        var (exitCode, output) = RunGate(_tempDir, Path.Combine(_tempDir, "baseline.json"), includeBaselineArg: false);

        Assert.Equal(1, exitCode);
        Assert.Contains("Empty 'Benchmarks' array", output);
    }

    [Fact]
    public void BenchmarkGate_WhenValidFullCompressedReportMeetsBaseline_PassesWithExitCode0()
    {
        var baselinePath = Path.Combine(_tempDir, "baseline.json");
        File.WriteAllText(baselinePath, """
        {
          "SchemaVersion": "2.0",
          "ZeroAllocPattern": "^(Success_Int)$",
          "Benchmarks": {
            "Success_Int": {
              "MeanNs": 10.0,
              "AllocatedBytes": 0,
              "ZeroAlloc": true
            }
          }
        }
        """);

        var reportPath = Path.Combine(_tempDir, "Sample-report-full-compressed.json");
        File.WriteAllText(reportPath, """
        {
          "Title": "Sample",
          "Benchmarks": [
            {
              "DisplayInfo": "Sample.Success_Int: .NET 10.0",
              "Method": "Success_Int",
              "FullName": "Sample.Success_Int",
              "Statistics": { "Mean": 10.2 },
              "Memory": { "BytesAllocatedPerOperation": 0 }
            }
          ]
        }
        """);

        var (exitCode, output) = RunGate(_tempDir, baselinePath, includeBaselineArg: true);

        Assert.True(exitCode == 0, output);
        Assert.Contains("BENCHMARK GATE PASSED", output);
    }

    [Fact]
    public void BenchmarkGate_WhenZeroAllocMethodAllocatesBytes_FailsClosedWithExitCode1()
    {
        var baselinePath = Path.Combine(_tempDir, "baseline.json");
        File.WriteAllText(baselinePath, """
        {
          "SchemaVersion": "2.0",
          "ZeroAllocPattern": "^(Success_Int)$",
          "Benchmarks": {
            "Success_Int": {
              "MeanNs": 10.0,
              "AllocatedBytes": 0,
              "ZeroAlloc": true
            }
          }
        }
        """);

        var reportPath = Path.Combine(_tempDir, "Sample-report-full-compressed.json");
        File.WriteAllText(reportPath, """
        {
          "Title": "Sample",
          "Benchmarks": [
            {
              "DisplayInfo": "Sample.Success_Int: .NET 10.0",
              "Method": "Success_Int",
              "FullName": "Sample.Success_Int",
              "Statistics": { "Mean": 9.5 },
              "Memory": { "BytesAllocatedPerOperation": 24 }
            }
          ]
        }
        """);

        var (exitCode, output) = RunGate(_tempDir, baselinePath, includeBaselineArg: true);

        Assert.Equal(1, exitCode);
        Assert.Contains("Zero-allocation invariant VIOLATED", output);
        Assert.Contains("24 B", output);
    }

    [Fact]
    public void BenchmarkGate_WhenLatencyRegressesBeyondThreshold_FailsClosedWithExitCode1()
    {
        var baselinePath = Path.Combine(_tempDir, "baseline.json");
        File.WriteAllText(baselinePath, """
        {
          "SchemaVersion": "2.0",
          "ZeroAllocPattern": "^(Success_Int)$",
          "Benchmarks": {
            "Factory_Failure": {
              "MeanNs": 100.0,
              "AllocatedBytes": 104,
              "ZeroAlloc": false
            }
          }
        }
        """);

        var reportPath = Path.Combine(_tempDir, "Sample-report-full-compressed.json");
        File.WriteAllText(reportPath, """
        {
          "Title": "Sample",
          "Benchmarks": [
            {
              "DisplayInfo": "Sample.Factory_Failure: .NET 10.0",
              "Method": "Factory_Failure",
              "FullName": "Sample.Factory_Failure",
              "Statistics": { "Mean": 120.0 },
              "Memory": { "BytesAllocatedPerOperation": 104 }
            }
          ]
        }
        """);

        var (exitCode, output) = RunGate(_tempDir, baselinePath, includeBaselineArg: true);

        Assert.Equal(1, exitCode);
        Assert.Contains("Latency regressed", output);
    }

    [Fact]
    public void BenchmarkGate_AgainstRepositoryBaselineAndReports_PassesWithExitCode0()
    {
        var repoRoot = Path.GetDirectoryName(Path.GetDirectoryName(_scriptPath))!;
        var reportDir = Path.Combine(repoRoot, "benchmarks", "results");
        var baselinePath = Path.Combine(repoRoot, "benchmarks", "results", "baseline.json");

        var (exitCode, output) = RunGate(reportDir, baselinePath, includeBaselineArg: true);

        Assert.True(exitCode == 0, output);
        Assert.Contains("BENCHMARK GATE PASSED", output);
    }

    [Fact]
    public void BenchmarkGate_WhenNonZeroAllocMethodAllocatesMoreThanBaseline_FailsClosedWithExitCode1()
    {
        var baselinePath = Path.Combine(_tempDir, "baseline.json");
        File.WriteAllText(baselinePath, """
        {
          "SchemaVersion": "2.0",
          "ZeroAllocPattern": "^(Success_Int)$",
          "Benchmarks": {
            "Factory_Failure": {
              "MeanNs": 100.0,
              "AllocatedBytes": 104,
              "ZeroAlloc": false
            }
          }
        }
        """);

        var reportPath = Path.Combine(_tempDir, "Sample-report-full-compressed.json");
        File.WriteAllText(reportPath, """
        {
          "Title": "Sample",
          "Benchmarks": [
            {
              "DisplayInfo": "Sample.Factory_Failure: .NET 10.0",
              "Method": "Factory_Failure",
              "FullName": "Sample.Factory_Failure",
              "Statistics": { "Mean": 95.0 },
              "Memory": { "BytesAllocatedPerOperation": 144 }
            }
          ]
        }
        """);

        var (exitCode, output) = RunGate(_tempDir, baselinePath, includeBaselineArg: true);

        Assert.Equal(1, exitCode);
        Assert.Contains("Memory allocation regressed", output);
    }

    [Fact]
    public void BenchmarkGate_WhenRequiredBaselineBenchmarkIsMissingFromReport_FailsClosedWithExitCode1()
    {
        var baselinePath = Path.Combine(_tempDir, "baseline.json");
        File.WriteAllText(baselinePath, """
        {
          "SchemaVersion": "2.0",
          "ZeroAllocPattern": "^(Success_Int)$",
          "Benchmarks": {
            "Success_Int": {
              "MeanNs": 10.0,
              "AllocatedBytes": 0,
              "ZeroAlloc": true
            },
            "Map_Success_TState": {
              "MeanNs": 10.0,
              "AllocatedBytes": 0,
              "ZeroAlloc": true
            }
          }
        }
        """);

        var reportPath = Path.Combine(_tempDir, "Sample-report-full-compressed.json");
        File.WriteAllText(reportPath, """
        {
          "Title": "Sample",
          "Benchmarks": [
            {
              "DisplayInfo": "Sample.Success_Int: .NET 10.0",
              "Method": "Success_Int",
              "FullName": "Sample.Success_Int",
              "Statistics": { "Mean": 9.5 },
              "Memory": { "BytesAllocatedPerOperation": 0 }
            }
          ]
        }
        """);

        var (exitCode, output) = RunGate(_tempDir, baselinePath, includeBaselineArg: true);

        Assert.Equal(1, exitCode);
        Assert.Contains("Required baseline benchmark 'Map_Success_TState' is missing", output);
    }

    private (int ExitCode, string Output) RunGate(string reportDir, string baselinePath, bool includeBaselineArg)
    {
        var shell = ResolvePowerShellExecutable();
        var args = includeBaselineArg
            ? $"-NoProfile -ExecutionPolicy Bypass -File \"{_scriptPath}\" -ReportDir \"{reportDir}\" -BaselinePath \"{baselinePath}\" -MaxLatencyRegressionPercent 5.0"
            : $"-NoProfile -ExecutionPolicy Bypass -File \"{_scriptPath}\" -ReportDir \"{reportDir}\"";

        var psi = new ProcessStartInfo
        {
            FileName = shell,
            Arguments = args,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using var proc = Process.Start(psi)!;
        var stdout = proc.StandardOutput.ReadToEnd();
        var stderr = proc.StandardError.ReadToEnd();
        proc.WaitForExit(30_000);
        return (proc.ExitCode, stdout + "\n" + stderr);
    }

    private static string ResolvePowerShellExecutable()
    {
        if (OperatingSystem.IsWindows())
            return "powershell";
        return "pwsh";
    }

    private static string FindRepoFile(string relativePath)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, relativePath);
            if (File.Exists(candidate))
                return candidate;
            dir = dir.Parent;
        }
        throw new FileNotFoundException($"Could not locate '{relativePath}' from '{AppContext.BaseDirectory}'.");
    }
}
