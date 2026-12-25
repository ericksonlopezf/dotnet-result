# Copyright (c) Erickson Lopez. MIT License.
# Unit tests for verify-benchmark-gate.ps1

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$scriptPath = Join-Path $PSScriptRoot "verify-benchmark-gate.ps1"
$testTempDir = Join-Path $PSScriptRoot "temp-bench-test"

if (Test-Path $testTempDir) { Remove-Item -Path $testTempDir -Recurse -Force }
New-Item -ItemType Directory -Path (Join-Path $testTempDir "reports") -Force | Out-Null
New-Item -ItemType Directory -Path (Join-Path $testTempDir "baseline") -Force | Out-Null

$reportsDir = Join-Path $testTempDir "reports"
$baselineDir = Join-Path $testTempDir "baseline"
$baselineFile = Join-Path $baselineDir "baseline.json"

function Run-Gate($repDir, $baseFile, [double]$threshold = 5.0) {
    $pinfo = New-Object System.Diagnostics.ProcessStartInfo
    $pinfo.FileName = "powershell.exe"
    $pinfo.Arguments = "-NoProfile -ExecutionPolicy Bypass -File `"$scriptPath`" -ReportDir `"$repDir`" -BaselinePath `"$baseFile`" -MaxLatencyRegressionPercent $threshold"
    $pinfo.RedirectStandardOutput = $true
    $pinfo.RedirectStandardError = $true
    $pinfo.UseShellExecute = $false

    $p = New-Object System.Diagnostics.Process
    $p.StartInfo = $pinfo
    $p.Start() | Out-Null
    $stdout = $p.StandardOutput.ReadToEnd()
    $stderr = $p.StandardError.ReadToEnd()
    $p.WaitForExit()
    return [PSCustomObject]@{
        ExitCode = $p.ExitCode
        Stdout   = $stdout
        Stderr   = $stderr
    }
}

Write-Host "Running tests for verify-benchmark-gate.ps1...`n" -ForegroundColor Cyan

try {
    # Test 1: No reports found (must fail closed with exit 1)
    & {
        $emptyDir = Join-Path $testTempDir "empty"
        New-Item -ItemType Directory -Path $emptyDir -Force | Out-Null
        $res = Run-Gate $emptyDir $baselineFile
        if ($res.ExitCode -eq 1 -and $res.Stdout -match "No BenchmarkDotNet JSON reports") {
            Write-Host "[PASS] Test 1 Passed: Missing reports directory fails closed with exit 1." -ForegroundColor Green
        } else {
            throw "[FAIL] Test 1 Failed: Expected exit 1 fail-closed, got exit $($res.ExitCode). Stdout: $($res.Stdout)"
        }
    }

    # Test 2: Clean 0B and within baseline
    & {
        $baselineData = @{
            Benchmarks = @{
                "Bind_Success_TState" = @{ MeanNs = 10.0; AllocatedBytes = 0 }
                "Map_Success_TState"  = @{ MeanNs = 5.0;  AllocatedBytes = 0 }
                "Success_NonGeneric"  = @{ MeanNs = 1.0;  AllocatedBytes = 0 }
            }
        } | ConvertTo-Json -Depth 5
        Set-Content -Path $baselineFile -Value $baselineData -Encoding utf8

        $reportData = @{
            Title = "CleanReport"
            Benchmarks = @(
                @{
                    Method = "Bind_Success_TState"
                    Statistics = @{ Mean = 10.2 } # +2% (<= 5%)
                    Memory = @{ BytesAllocatedPerOperation = 0 }
                },
                @{
                    Method = "Map_Success_TState"
                    Statistics = @{ Mean = 4.9 } # -2%
                    Memory = @{ BytesAllocatedPerOperation = 0 }
                },
                @{
                    Method = "Success_NonGeneric"
                    Statistics = @{ Mean = 1.03 } # +3%
                    Memory = @{ BytesAllocatedPerOperation = 0 }
                }
            )
        } | ConvertTo-Json -Depth 5
        Set-Content -Path (Join-Path $reportsDir "BenchmarkRun-clean-report.json") -Value $reportData -Encoding utf8

        $res = Run-Gate $reportsDir $baselineFile
        if ($res.ExitCode -eq 0 -and $res.Stdout -match "BENCHMARK GATE PASSED") {
            Write-Host "[PASS] Test 2 Passed: Clean 0B and valid latency passes gate." -ForegroundColor Green
        } else {
            throw "[FAIL] Test 2 Failed: Expected pass, got exit $($res.ExitCode). Stdout: $($res.Stdout)"
        }
    }

    # Test 3: Zero-Allocation violation (AllocatedBytes > 0 on hot path)
    & {
        $badAllocReport = @{
            Title = "BadAllocReport"
            Benchmarks = @(
                @{
                    Method = "Bind_Success_TState"
                    Statistics = @{ Mean = 10.0 }
                    Memory = @{ BytesAllocatedPerOperation = 24 }
                },
                @{
                    Method = "Map_Success_TState"
                    Statistics = @{ Mean = 4.9 }
                    Memory = @{ BytesAllocatedPerOperation = 0 }
                },
                @{
                    Method = "Success_NonGeneric"
                    Statistics = @{ Mean = 1.0 }
                    Memory = @{ BytesAllocatedPerOperation = 0 }
                }
            )
        } | ConvertTo-Json -Depth 5
        Set-Content -Path (Join-Path $reportsDir "BenchmarkRun-clean-report.json") -Value $badAllocReport -Encoding utf8

        $res = Run-Gate $reportsDir $baselineFile
        if ($res.ExitCode -eq 1 -and $res.Stdout -match "Zero-allocation invariant VIOLATED") {
            Write-Host "[PASS] Test 3 Passed: Hot-path allocation (> 0 B) triggers gate failure." -ForegroundColor Green
        } else {
            throw "[FAIL] Test 3 Failed: Expected failure on allocation > 0, got exit $($res.ExitCode). Stdout: $($res.Stdout)"
        }
    }

    # Test 4: Latency regression violation (> 5% slower than baseline)
    & {
        $badLatencyReport = @{
            Title = "BadLatencyReport"
            Benchmarks = @(
                @{
                    Method = "Bind_Success_TState"
                    Statistics = @{ Mean = 10.0 }
                    Memory = @{ BytesAllocatedPerOperation = 0 }
                },
                @{
                    Method = "Map_Success_TState"
                    Statistics = @{ Mean = 5.0 }
                    Memory = @{ BytesAllocatedPerOperation = 0 }
                },
                @{
                    Method = "Success_NonGeneric"
                    Statistics = @{ Mean = 1.15 } # +15% vs baseline 1.0 (threshold 5%)
                    Memory = @{ BytesAllocatedPerOperation = 0 }
                }
            )
        } | ConvertTo-Json -Depth 5
        Set-Content -Path (Join-Path $reportsDir "BenchmarkRun-clean-report.json") -Value $badLatencyReport -Encoding utf8

        $res = Run-Gate $reportsDir $baselineFile 5.0
        if ($res.ExitCode -eq 1 -and $res.Stdout -match "Latency regressed") {
            Write-Host "[PASS] Test 4 Passed: Latency regression (+15% > +5%) triggers gate failure." -ForegroundColor Green
        } else {
            throw "[FAIL] Test 4 Failed: Expected failure on latency regression, got exit $($res.ExitCode). Stdout: $($res.Stdout)"
        }
    }

    # Test 5: Domain-specific / baseline-declared ZeroAlloc method violation (non-Result method)
    & {
        $domainBaseline = @{
            Benchmarks = @{
                "CustomCrypto_Hash" = @{ MeanNs = 100.0; AllocatedBytes = 0; ZeroAlloc = $true }
            }
        } | ConvertTo-Json -Depth 5
        Set-Content -Path $baselineFile -Value $domainBaseline -Encoding utf8

        $domainReport = @{
            Title = "DomainReport"
            Benchmarks = @(
                @{
                    Method = "CustomCrypto_Hash"
                    Statistics = @{ Mean = 100.0 }
                    Memory = @{ BytesAllocatedPerOperation = 16 }
                }
            )
        } | ConvertTo-Json -Depth 5
        Set-Content -Path (Join-Path $reportsDir "BenchmarkRun-clean-report.json") -Value $domainReport -Encoding utf8

        $res = Run-Gate $reportsDir $baselineFile
        if ($res.ExitCode -eq 1 -and $res.Stdout -match "Zero-allocation invariant VIOLATED: 'CustomCrypto_Hash'") {
            Write-Host "[PASS] Test 5 Passed: Baseline-declared zero-alloc method triggers failure when allocating > 0 B." -ForegroundColor Green
        } else {
            throw "[FAIL] Test 5 Failed: Expected failure for CustomCrypto_Hash, got exit $($res.ExitCode). Stdout: $($res.Stdout)"
        }
    }

    # Test 6: ShortRun DisplayInfo matches DefaultJob per-TFM baseline instead of falling back to cross-TFM maximum (RESULT-PERF-001)
    & {
        $tfmBaseline = @{
            Benchmarks = @{
                "Builder_Simple" = @{ MeanNs = 500.0; AllocatedBytes = 104; ZeroAlloc = $false } # Cross-TFM max (e.g. net8.0)
                "ErrorBenchmarks.Builder_Simple: .NET 10.0(Runtime=.NET 10.0, Toolchain=net10.0)" = @{
                    Method         = "Builder_Simple"
                    FullName       = "EricksonLopez.Result.Benchmarks.ErrorBenchmarks.Builder_Simple"
                    Parameters     = ""
                    MeanNs         = 40.0
                    AllocatedBytes = 80
                    ZeroAlloc      = $false
                }
            }
        } | ConvertTo-Json -Depth 6
        Set-Content -Path $baselineFile -Value $tfmBaseline -Encoding utf8

        $shortRunReport = @{
            Title = "ShortRunReport"
            Benchmarks = @(
                @{
                    DisplayInfo = "ErrorBenchmarks.Builder_Simple: ShortRun(IterationCount=3, LaunchCount=1, Runtime=.NET 10.0, WarmupCount=3)"
                    Method      = "Builder_Simple"
                    FullName    = "EricksonLopez.Result.Benchmarks.ErrorBenchmarks.Builder_Simple"
                    Parameters  = ""
                    Statistics  = @{ Mean = 60.0 } # +50% vs net10.0 baseline (40 ns), even though < 500 ns cross-TFM max!
                    Memory      = @{ BytesAllocatedPerOperation = 80 }
                }
            )
        } | ConvertTo-Json -Depth 6
        Set-Content -Path (Join-Path $reportsDir "BenchmarkRun-clean-report.json") -Value $shortRunReport -Encoding utf8

        $res = Run-Gate $reportsDir $baselineFile 5.0
        if ($res.ExitCode -eq 1 -and $res.Stdout -match "vs baseline 40\.00 ns") {
            Write-Host "[PASS] Test 6 Passed: ShortRun DisplayInfo normalizes to exact net10.0 per-TFM baseline (40.00 ns)." -ForegroundColor Green
        } else {
            throw "[FAIL] Test 6 Failed: Expected regression against 40.00 ns per-TFM baseline, got exit $($res.ExitCode). Stdout: $($res.Stdout)"
        }
    }
} finally {
    if (Test-Path $testTempDir) {
        Remove-Item -Path $testTempDir -Recurse -Force
    }
}

Write-Host "`nAll 6 verify-benchmark-gate tests executed and passed successfully!" -ForegroundColor Green
