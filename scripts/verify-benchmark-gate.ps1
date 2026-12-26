# Copyright (c) Erickson Lopez. MIT License.
# -----------------------------------------------------------------------------
# Automated Benchmark Regression Quality Gate
# Validates BenchmarkDotNet JSON reports against strict ecosystem invariants:
#   1. Fail-Closed Integrity: Rejects missing, empty, or malformed reports.
#   2. Heap Invariant (Zero-Allocation): Hot-path combinators must allocate 0 B.
#   3. Latency Threshold: Mean latency must not regress > threshold vs baseline.
# -----------------------------------------------------------------------------

[CmdletBinding()]
param (
    [Parameter(Mandatory = $false)]
    [string]$ReportDir = "benchmarks/pr-results",

    [Parameter(Mandatory = $false)]
    [string]$BaselinePath = "benchmarks/results/baseline.json",

    [Parameter(Mandatory = $false)]
    [double]$MaxLatencyRegressionPercent = 5.0,

    [Parameter(Mandatory = $false)]
    [string]$ZeroAllocPattern = "^(Success_|Failure_(NonGeneric|Int)|ImplicitConversion_|Map_(Success|Failure)_TState$|Bind_(Success|Failure)_(Lambda|TState)$|Tap_Success_TState$|Ensure_Success_(Passes|Fails)|Combine_(AllSuccess|OneFailure)$|ValidateAll_AllSuccess$|ZeroAlloc|Stackalloc|Span|TryFormat)",

    [Parameter(Mandatory = $false)]
    [switch]$FailOnMissingReports,

    [Parameter(Mandatory = $false)]
    [switch]$UpdateBaseline
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

Write-Host "============================================================" -ForegroundColor Magenta
Write-Host "  AUTOMATED BENCHMARK REGRESSION QUALITY GATE" -ForegroundColor Magenta
Write-Host "============================================================" -ForegroundColor Magenta
Write-Host "Report Directory          : $ReportDir"
Write-Host "Baseline File             : $BaselinePath"
Write-Host "Max Latency Regression    : +$MaxLatencyRegressionPercent%"
Write-Host "Zero-Allocation Pattern   : $ZeroAllocPattern"
Write-Host "============================================================`n"

function Get-PropValue($obj, [string]$propName, $defaultValue = $null) {
    if ($null -eq $obj) { return $defaultValue }
    if ($obj.PSObject.Properties[$propName]) {
        return $obj.$propName
    }
    return $defaultValue
}

function Get-NormalizedBenchmarkKey([string]$displayInfo, [string]$fullName, [string]$method, [string]$parameters) {
    $id = if (-not [string]::IsNullOrWhiteSpace($fullName)) { $fullName.Trim() } else { $method.Trim() }
    $tfm = ""
    if ($displayInfo -match 'Toolchain=(net\d+\.\d+)') {
        $tfm = $Matches[1].ToLowerInvariant()
    } elseif ($displayInfo -match 'Runtime=\.NET\s+(\d+\.\d+)') {
        $tfm = "net$($Matches[1])"
    } elseif ($displayInfo -match ':\s*\.NET\s+(\d+\.\d+)') {
        $tfm = "net$($Matches[1])"
    }
    $normParams = if ($null -ne $parameters) { "$parameters".Trim() } else { "" }
    return "$id|$tfm|$normParams"
}

$violations = [System.Collections.Generic.List[string]]::new()

# 1. Locate Report JSON Files (only fallback when -ReportDir was not explicitly passed)
if (-not $PSBoundParameters.ContainsKey("ReportDir") -and -not (Test-Path $ReportDir)) {
    if (Test-Path "benchmarks/results") {
        Write-Host "[INFO] Default ReportDir '$ReportDir' not found, falling back to 'benchmarks/results'." -ForegroundColor Cyan
        $ReportDir = "benchmarks/results"
    }
}

$allCandidateFiles = @()
if (Test-Path $ReportDir) {
    $allCandidateFiles = @(Get-ChildItem -Path $ReportDir -Filter "*.json" -Recurse -File -ErrorAction SilentlyContinue |
        Where-Object {
            $_.Name -ne "baseline.json" -and (
                $_.Name -match "-report-full-compressed\.json$" -or
                $_.Name -match "-report-full\.json$" -or
                $_.Name -match "-report-brief\.json$" -or
                $_.Name -match "report.*\.json$"
            )
        })
}

# Deduplicate per benchmark class, preferring full-compressed > full > brief > generic report
$groupedFiles = $allCandidateFiles | Group-Object -Property {
    $prefix = $_.Name -replace '-report(-full-compressed|-full|-brief)?\.json$', ''
    "$($_.DirectoryName)|$prefix"
}

$reportFiles = @(foreach ($group in $groupedFiles) {
    $group.Group | Sort-Object -Property {
        if ($_.Name -match "-report-full-compressed\.json$") { 1 }
        elseif ($_.Name -match "-report-full\.json$") { 2 }
        elseif ($_.Name -match "-report-brief\.json$") { 3 }
        else { 4 }
    } | Select-Object -First 1
})

if ($reportFiles.Count -eq 0) {
    $msg = "No BenchmarkDotNet JSON reports (*-report-full-compressed.json, *-report-full.json, *-report-brief.json) found in '$ReportDir'. Failing closed."
    Write-Host "::error::$msg" -ForegroundColor Red
    exit 1
}

Write-Host "[INFO] Found $($reportFiles.Count) benchmark report file(s)." -ForegroundColor Cyan

# 2. Parse Current Benchmark Results (Fail-Closed on malformed/empty JSON or missing Benchmarks array)
$parsedBenchmarks = [System.Collections.Generic.List[PSCustomObject]]::new()
$hostEnv = $null

foreach ($file in $reportFiles) {
    $rawContent = Get-Content $file.FullName -Raw -Encoding utf8 -ErrorAction SilentlyContinue
    if ([string]::IsNullOrWhiteSpace($rawContent)) {
        $violations.Add("[FAIL] Empty benchmark report file: '$($file.FullName)'.")
        continue
    }

    $json = $null
    try {
        $json = $rawContent | ConvertFrom-Json
    } catch {
        $violations.Add("[FAIL] Malformed JSON in benchmark report file '$($file.FullName)': $($_.Exception.Message)")
        continue
    }

    if ($null -eq $json -or -not $json.PSObject.Properties["Benchmarks"] -or $null -eq $json.Benchmarks) {
        $violations.Add("[FAIL] Missing 'Benchmarks' array in report file '$($file.FullName)'.")
        continue
    }

    $benchList = @($json.Benchmarks)
    if ($benchList.Count -eq 0) {
        $violations.Add("[FAIL] Empty 'Benchmarks' array in report file '$($file.FullName)'.")
        continue
    }

    $h = Get-PropValue $json "HostEnvironmentInfo"
    if ($null -eq $hostEnv -and $null -ne $h) {
        $hostEnv = [ordered]@{
            BenchmarkDotNetVersion = Get-PropValue $h "BenchmarkDotNetVersion" ""
            OsVersion              = Get-PropValue $h "OsVersion" ""
            ProcessorName          = Get-PropValue $h "ProcessorName" ""
            PhysicalProcessorCount = Get-PropValue $h "PhysicalProcessorCount" 0
            PhysicalCoreCount      = Get-PropValue $h "PhysicalCoreCount" 0
            LogicalCoreCount       = Get-PropValue $h "LogicalCoreCount" 0
            RuntimeVersion         = Get-PropValue $h "RuntimeVersion" ""
            DotNetCliVersion       = Get-PropValue $h "DotNetCliVersion" ""
            Architecture           = Get-PropValue $h "Architecture" ""
            Configuration          = Get-PropValue $h "Configuration" ""
        }
    }

    foreach ($b in $benchList) {
        $method = Get-PropValue $b "Method" (Get-PropValue $b "MethodTitle" "")
        if ([string]::IsNullOrWhiteSpace($method)) {
            $violations.Add("[FAIL] Benchmark entry in '$($file.Name)' is missing 'Method'.")
            continue
        }

        $fullName = Get-PropValue $b "FullName" $method
        $displayInfo = Get-PropValue $b "DisplayInfo" $fullName
        $parameters = Get-PropValue $b "Parameters" ""

        $stats = Get-PropValue $b "Statistics"
        $mean = if ($null -ne $stats) { Get-PropValue $stats "Mean" } else { $null }
        $median = if ($null -ne $stats) { Get-PropValue $stats "Median" } else { $null }
        $stdDev = if ($null -ne $stats) { Get-PropValue $stats "StandardDeviation" } else { $null }

        $memory = Get-PropValue $b "Memory"
        $allocBytes = if ($null -ne $memory) { Get-PropValue $memory "BytesAllocatedPerOperation" } else { $null }

        if ($null -eq $mean) {
            $violations.Add("[FAIL] Missing 'Statistics.Mean' for benchmark '$displayInfo' in '$($file.Name)'.")
        }
        if ($null -eq $allocBytes) {
            $violations.Add("[FAIL] Missing 'Memory.BytesAllocatedPerOperation' for benchmark '$displayInfo' in '$($file.Name)'.")
        }

        $parsedBenchmarks.Add([PSCustomObject]@{
            DisplayInfo    = $displayInfo
            Method         = $method
            FullName       = $fullName
            Parameters     = $parameters
            MeanNs         = if ($null -ne $mean) { [double]$mean } else { $null }
            MedianNs       = if ($null -ne $median) { [double]$median } else { $null }
            StdDevNs       = if ($null -ne $stdDev) { [double]$stdDev } else { $null }
            AllocatedBytes = if ($null -ne $allocBytes) { [int64]$allocBytes } else { $null }
            File           = $file.Name
        })
    }
}

Write-Host "[INFO] Parsed $($parsedBenchmarks.Count) benchmark execution record(s).`n" -ForegroundColor Cyan

# 2b. Regenerate Baseline if -UpdateBaseline is requested and no parse errors occurred
if ($UpdateBaseline -and $violations.Count -eq 0 -and $parsedBenchmarks.Count -gt 0) {
    $commitSha = "unknown"
    try {
        $commitSha = (git rev-parse HEAD 2>$null).Trim()
    } catch { }

    $methodMaxAlloc = @{}
    $methodMaxMean = @{}
    foreach ($e in $parsedBenchmarks) {
        if (-not $methodMaxAlloc.ContainsKey($e.Method) -or $e.AllocatedBytes -gt $methodMaxAlloc[$e.Method]) {
            $methodMaxAlloc[$e.Method] = $e.AllocatedBytes
        }
        if (-not $methodMaxMean.ContainsKey($e.Method) -or $e.MeanNs -gt $methodMaxMean[$e.Method]) {
            $methodMaxMean[$e.Method] = [Math]::Round($e.MeanNs, 4)
        }
    }

    $benchmarksDict = [ordered]@{}
    foreach ($m in ($methodMaxAlloc.Keys | Sort-Object)) {
        $maxAlloc = $methodMaxAlloc[$m]
        $isZero = ($maxAlloc -eq 0) -and ($m -match $ZeroAllocPattern)
        $benchmarksDict[$m] = [ordered]@{
            MeanNs         = $methodMaxMean[$m]
            AllocatedBytes = $maxAlloc
            ZeroAlloc      = [bool]$isZero
        }
    }

    foreach ($e in $parsedBenchmarks) {
        $maxAllocForMethod = $methodMaxAlloc[$e.Method]
        $isZero = ($e.AllocatedBytes -eq 0) -and ($maxAllocForMethod -eq 0) -and ($e.Method -match $ZeroAllocPattern)
        $benchmarksDict[$e.DisplayInfo] = [ordered]@{
            Method         = $e.Method
            FullName       = $e.FullName
            Parameters     = $e.Parameters
            MeanNs         = [Math]::Round($e.MeanNs, 6)
            MedianNs       = if ($null -ne $e.MedianNs) { [Math]::Round($e.MedianNs, 6) } else { $null }
            StdDevNs       = if ($null -ne $e.StdDevNs) { [Math]::Round($e.StdDevNs, 6) } else { $null }
            AllocatedBytes = $e.AllocatedBytes
            ZeroAlloc      = [bool]$isZero
        }
    }

    $baselineDoc = [ordered]@{
        '$schema'        = "https://raw.githubusercontent.com/dotnet/BenchmarkDotNet/master/docs/guide/reports.md"
        SchemaVersion    = "2.0"
        GeneratedAt      = (Get-Date).ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ")
        CommitSha        = $commitSha
        BenchmarkCount   = $parsedBenchmarks.Count
        DistinctMethods  = $methodMaxAlloc.Keys.Count
        Description      = "Canonical zero-allocation and latency performance baseline derived from real BenchmarkDotNet artifacts"
        Environment      = $hostEnv
        ZeroAllocPattern = $ZeroAllocPattern
        Benchmarks       = $benchmarksDict
    }

    $jsonOut = $baselineDoc | ConvertTo-Json -Depth 6
    $targetFullPath = [System.IO.Path]::GetFullPath($BaselinePath)
    $parentDir = Split-Path -Parent $targetFullPath
    if (-not (Test-Path $parentDir)) {
        New-Item -ItemType Directory -Path $parentDir -Force | Out-Null
    }
    [System.IO.File]::WriteAllText($targetFullPath, $jsonOut + [Environment]::NewLine, [System.Text.UTF8Encoding]::new($false))
    Write-Host "[INFO] Updated baseline at '$BaselinePath' with $($parsedBenchmarks.Count) execution records and $($methodMaxAlloc.Keys.Count) distinct methods." -ForegroundColor Green
}

# 3. Load Baseline (Fail-Closed when missing, empty, or malformed)
$baseline = @{}
$requiredBaselineMethods = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::Ordinal)
$hasBaseline = $false

if (-not $PSBoundParameters.ContainsKey("BaselinePath") -and -not (Test-Path $BaselinePath)) {
    $repoRelativeBaseline = Join-Path (Split-Path -Parent $PSScriptRoot) "benchmarks/results/baseline.json"
    if (Test-Path $repoRelativeBaseline) {
        $BaselinePath = $repoRelativeBaseline
    }
}

if (Test-Path $BaselinePath) {
    $baseRaw = Get-Content $BaselinePath -Raw -Encoding utf8 -ErrorAction SilentlyContinue
    if ([string]::IsNullOrWhiteSpace($baseRaw)) {
        $violations.Add("[FAIL] Baseline file '${BaselinePath}' is empty.")
    } else {
        try {
            $baseJson = $baseRaw | ConvertFrom-Json
            $baseZeroAllocPattern = Get-PropValue $baseJson "ZeroAllocPattern"
            if ($null -ne $baseZeroAllocPattern -and -not [string]::IsNullOrWhiteSpace($baseZeroAllocPattern)) {
                $ZeroAllocPattern = $baseZeroAllocPattern
            }
            $baseBench = Get-PropValue $baseJson "Benchmarks"
            if ($null -ne $baseBench) {
                if ($baseBench -is [System.Collections.IDictionary] -or $baseBench -is [System.Management.Automation.PSCustomObject]) {
                    foreach ($prop in $baseBench.PSObject.Properties) {
                        $bObj = $prop.Value
                        $rec = [PSCustomObject]@{
                            MeanNs         = Get-PropValue $bObj "MeanNs" (Get-PropValue $bObj "Mean")
                            AllocatedBytes = Get-PropValue $bObj "AllocatedBytes"
                            ZeroAlloc      = Get-PropValue $bObj "ZeroAlloc"
                        }
                        $baseline[$prop.Name] = $rec
                        $bMethod = Get-PropValue $bObj "Method" ""
                        $bFullName = Get-PropValue $bObj "FullName" $bMethod
                        $bParams = Get-PropValue $bObj "Parameters" ""
                        if (-not [string]::IsNullOrWhiteSpace($bFullName) -or -not [string]::IsNullOrWhiteSpace($bMethod)) {
                            $normKey = Get-NormalizedBenchmarkKey $prop.Name $bFullName $bMethod $bParams
                            if (-not $baseline.ContainsKey($normKey)) {
                                $baseline[$normKey] = $rec
                            }
                        }
                        if ($prop.Name -notmatch '[:\.]') {
                            [void]$requiredBaselineMethods.Add($prop.Name)
                        }
                    }
                } elseif ($baseBench -is [System.Collections.IEnumerable]) {
                    foreach ($b in $baseBench) {
                        $m = Get-PropValue $b "Method" (Get-PropValue $b "MethodTitle" "")
                        $fn = Get-PropValue $b "FullName" $m
                        $di = Get-PropValue $b "DisplayInfo" $fn
                        $stats = Get-PropValue $b "Statistics"
                        $mean = if ($null -ne $stats) { Get-PropValue $stats "Mean" } else { Get-PropValue $b "MeanNs" }
                        $mem = Get-PropValue $b "Memory"
                        $bytes = if ($null -ne $mem) { Get-PropValue $mem "BytesAllocatedPerOperation" } else { Get-PropValue $b "AllocatedBytes" }
                        $zeroAlloc = Get-PropValue $b "ZeroAlloc"

                        $record = [PSCustomObject]@{
                            MeanNs         = if ($null -ne $mean) { [double]$mean } else { $null }
                            AllocatedBytes = if ($null -ne $bytes) { [int64]$bytes } else { $null }
                            ZeroAlloc      = $zeroAlloc
                        }
                        if (-not [string]::IsNullOrWhiteSpace($di)) { $baseline[$di] = $record }
                        $normArrKey = Get-NormalizedBenchmarkKey $di $fn $m (Get-PropValue $b "Parameters" "")
                        if (-not [string]::IsNullOrWhiteSpace($normArrKey)) { $baseline[$normArrKey] = $record }
                        if (-not [string]::IsNullOrWhiteSpace($fn)) { $baseline[$fn] = $record }
                        if (-not [string]::IsNullOrWhiteSpace($m))  {
                            $baseline[$m] = $record
                            [void]$requiredBaselineMethods.Add($m)
                        }
                    }
                }
                $hasBaseline = ($baseline.Keys.Count -gt 0)
            }
            if (-not $hasBaseline) {
                $violations.Add("[FAIL] Baseline file '${BaselinePath}' contains no valid benchmark records.")
            }
        } catch {
            $violations.Add("[FAIL] Could not parse baseline file ${BaselinePath}: $($_.Exception.Message)")
        }
    }
} elseif (-not $UpdateBaseline) {
    $violations.Add("[FAIL] Baseline file '${BaselinePath}' does not exist.")
}

if ($hasBaseline) {
    Write-Host "[INFO] Loaded baseline with $($baseline.Keys.Count) benchmark lookup keys." -ForegroundColor Green
} else {
    Write-Host "[INFO] No baseline loaded from '${BaselinePath}'." -ForegroundColor Yellow
}

# 4. Evaluate Invariants & Assertions
$evaluatedResults = [System.Collections.Generic.List[PSCustomObject]]::new()
$seenMethods = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::Ordinal)

foreach ($item in $parsedBenchmarks) {
    $methodName = $item.Method
    [void]$seenMethods.Add($methodName)
    $displayInfo = $item.DisplayInfo
    $fullName = $item.FullName
    $allocBytes = $item.AllocatedBytes
    $meanNs = $item.MeanNs

    $normLookupKey = Get-NormalizedBenchmarkKey $displayInfo $fullName $methodName $item.Parameters
    $baseRecord = $null
    if ($baseline.ContainsKey($displayInfo)) {
        $baseRecord = $baseline[$displayInfo]
    } elseif ($baseline.ContainsKey($normLookupKey)) {
        $baseRecord = $baseline[$normLookupKey]
    } elseif ($baseline.ContainsKey($fullName)) {
        $baseRecord = $baseline[$fullName]
    } elseif ($baseline.ContainsKey($methodName)) {
        $baseRecord = $baseline[$methodName]
    }

    $isZeroAllocRequired = ($methodName -match $ZeroAllocPattern) -or
                           ($null -ne $baseRecord -and $baseRecord.ZeroAlloc -eq $true) -or
                           ($methodName -match '(?i)(ZeroAlloc|Stackalloc|Span|TryFormat)')

    $status = "PASS"
    $details = ""

    if ($null -eq $meanNs -or $null -eq $allocBytes) {
        $status = "FAIL (Missing Metrics)"
        $details += "Missing required Statistics.Mean or Memory.BytesAllocatedPerOperation. "
    }

    # Rule 1: Heap Invariant (Zero-Allocation on Hot Path & Memory Regression vs Baseline)
    if ($isZeroAllocRequired) {
        if ($null -eq $allocBytes) {
            $details += "MemoryDiagnoser not captured. "
        } elseif ($allocBytes -gt 0) {
            $violMsg = "[FAIL] Zero-allocation invariant VIOLATED: '$displayInfo' allocated $allocBytes B (Expected: 0 B)."
            $violations.Add($violMsg)
            $status = "FAIL (Allocations > 0B)"
            $details += "Allocated: $allocBytes B (Expected: 0 B). "
        } else {
            $details += "Allocations: 0 B (PASS). "
        }
    } elseif ($null -ne $allocBytes) {
        $baseAlloc = if ($hasBaseline -and $null -ne $baseRecord) { Get-PropValue $baseRecord "AllocatedBytes" } else { $null }
        if ($null -ne $baseAlloc -and [int64]$allocBytes -gt [int64]$baseAlloc) {
            $allocRegMsg = "[FAIL] Memory allocation regressed: '$displayInfo' allocated $allocBytes B vs baseline $baseAlloc B."
            $violations.Add($allocRegMsg)
            $status = "FAIL (Memory Regression)"
            $details += "Allocated: $allocBytes B (Baseline: $baseAlloc B). "
        } else {
            $details += "Allocated: $allocBytes B. "
        }
    }

    # Rule 2: Latency Regression vs Baseline
    if ($hasBaseline -and $null -ne $baseRecord) {
        $baseMean = Get-PropValue $baseRecord "MeanNs"

        if ($null -ne $baseMean -and $null -ne $meanNs -and [double]$baseMean -gt 0) {
            $baseMeanVal = [double]$baseMean
            $absDeltaNs = $meanNs - $baseMeanVal
            $deltaPct = ($absDeltaNs / $baseMeanVal) * 100.0

            if ($deltaPct -gt $MaxLatencyRegressionPercent -and $absDeltaNs -gt 0.01) {
                $regMsg = "[WARN] Latency regressed: '$displayInfo' took $($meanNs.ToString('F2')) ns vs baseline $($baseMeanVal.ToString('F2')) ns (+$(($deltaPct).ToString('F1'))% > +$MaxLatencyRegressionPercent%)."
                $violations.Add($regMsg)
                $status = "FAIL (Latency Regression)"
                $details += "Latency: +$(($deltaPct).ToString('F1'))% (+$MaxLatencyRegressionPercent% limit). "
            } else {
                $details += "Latency delta: $(($deltaPct).ToString('+0.0;-0.0;0.0'))% vs baseline. "
            }
        }
    }

    $evaluatedResults.Add([PSCustomObject]@{
        Method         = $displayInfo
        ZeroAllocReq   = if ($isZeroAllocRequired) { "Yes (0 B)" } else { "No" }
        AllocatedBytes = if ($null -ne $allocBytes) { "$allocBytes B" } else { "N/A" }
        MeanNs         = if ($null -ne $meanNs) { "$($meanNs.ToString('F2')) ns" } else { "N/A" }
        Status         = $status
        Details        = $details.Trim()
    })
}

if ($hasBaseline -and $requiredBaselineMethods.Count -gt 0) {
    foreach ($reqMethod in $requiredBaselineMethods) {
        if (-not $seenMethods.Contains($reqMethod)) {
            $violations.Add("[FAIL] Required baseline benchmark '$reqMethod' is missing from the benchmark reports.")
        }
    }
}

# 5. Output Console Table
Write-Host "`n============================================================" -ForegroundColor Magenta
Write-Host "  BENCHMARK QUALITY GATE EVALUATION REPORT" -ForegroundColor Magenta
Write-Host "============================================================" -ForegroundColor Magenta

if ($evaluatedResults.Count -gt 0) {
    $evaluatedResults | Format-Table -Property Method, ZeroAllocReq, AllocatedBytes, MeanNs, Status -AutoSize
}

# 6. Generate GitHub Step Summary if applicable
$summaryFile = $env:GITHUB_STEP_SUMMARY
if (-not [string]::IsNullOrWhiteSpace($summaryFile) -and (Test-Path (Split-Path -Parent $summaryFile) -ErrorAction SilentlyContinue)) {
    $sb = [System.Text.StringBuilder]::new()
    [void]$sb.AppendLine("## Benchmark Regression Quality Gate Report")
    [void]$sb.AppendLine("")
    [void]$sb.AppendLine("| Rule | Invariant | Policy | Result |")
    [void]$sb.AppendLine("|---|---|---|---|")
    [void]$sb.AppendLine("| **Rule 1 (Heap)** | Zero-Allocation on Hot Path (`$ZeroAllocPattern`) | Must allocate **0 B** | $(if ($violations | Where-Object { $_ -match "Zero-allocation" }) { "[FAIL] **FAILED**" } else { "[PASS] **PASSED**" }) |")
    [void]$sb.AppendLine("| **Rule 2 (Latency)** | Nanosecond Regression vs Baseline | Max **+$MaxLatencyRegressionPercent%** | $(if ($violations | Where-Object { $_ -match "Latency" }) { "[FAIL] **FAILED**" } else { "[PASS] **PASSED**" }) |")
    [void]$sb.AppendLine("")
    [void]$sb.AppendLine("### Evaluated Benchmark Results ($($evaluatedResults.Count) operations)")
    [void]$sb.AppendLine("")
    [void]$sb.AppendLine("| Method | Zero-Alloc Expected | Allocated | Mean Latency | Gate Status |")
    [void]$sb.AppendLine("|---|:---:|:---:|:---:|:---:|")

    foreach ($res in $evaluatedResults) {
        $statusIcon = if ($res.Status -eq "PASS") { "[PASS] PASS" } else { "[FAIL] $($res.Status)" }
        [void]$sb.AppendLine("| `$($res.Method)` | $($res.ZeroAllocReq) | $($res.AllocatedBytes) | $($res.MeanNs) | $statusIcon |")
    }

    if ($violations.Count -gt 0) {
        [void]$sb.AppendLine("")
        [void]$sb.AppendLine("### [FAIL] Violations Detected")
        foreach ($v in $violations) {
            [void]$sb.AppendLine("- $v")
        }
    }

    [System.IO.File]::AppendAllText($summaryFile, $sb.ToString(), [System.Text.Encoding]::UTF8)
}

# 7. Final Verdict and Exit Code
Write-Host "============================================================" -ForegroundColor Magenta
if ($violations.Count -gt 0) {
    Write-Host "[FAIL] BENCHMARK GATE FAILED: $($violations.Count) violation(s) detected:`n" -ForegroundColor Red
    foreach ($v in $violations) {
        Write-Host "  $v" -ForegroundColor Red
        Write-Host "::error::$v"
    }
    exit 1
} else {
    Write-Host "[PASS] BENCHMARK GATE PASSED: All zero-allocation invariants and latency thresholds verified successfully." -ForegroundColor Green
    exit 0
}
