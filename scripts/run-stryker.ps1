# Copyright (c) Erickson Lopez. MIT License.
<#
.SYNOPSIS
    Runs Stryker.NET mutation testing locally across all or selected ecosystem packages.
.DESCRIPTION
    Executes Stryker with package-specific configuration files and designated output directories.
.PARAMETER Package
    Target package to mutate (default: "All"). Accepts any package key or "All".
.PARAMETER MutationLevel
    Mutation level to run (Basic, Standard, Advanced). Default is Standard.
#>

[CmdletBinding()]
param (
    [string]$Package = "All",
    [ValidateSet("Basic", "Standard", "Advanced")]
    [string]$MutationLevel = "Standard"
)

$ErrorActionPreference = "Stop"

$packages = [ordered]@{
    "Core"                    = @{ config = "stryker-config.json"; output = "StrykerOutput/core"; testDir = "tests/EricksonLopez.Result.Tests" }
    "Generic"                 = @{ config = "stryker-generic-config.json"; output = "StrykerOutput/generic"; testDir = "tests/EricksonLopez.Result.Generic.Tests" }
    "Maybe"                   = @{ config = "stryker-maybe-config.json"; output = "StrykerOutput/maybe"; testDir = "tests/EricksonLopez.Result.Maybe.Tests" }
    "AspNetCore"              = @{ config = "stryker-aspnetcore-config.json"; output = "StrykerOutput/aspnetcore"; testDir = "tests/EricksonLopez.Result.AspNetCore.Tests" }
    "OpenApi"                 = @{ config = "stryker-openapi-config.json"; output = "StrykerOutput/openapi"; testDir = "tests/EricksonLopez.Result.OpenApi.Tests" }
    "OpenTelemetry"           = @{ config = "stryker-opentelemetry-config.json"; output = "StrykerOutput/opentelemetry"; testDir = "tests/EricksonLopez.Result.OpenTelemetry.Tests" }
    "FluentValidation"        = @{ config = "stryker-fluentvalidation-config.json"; output = "StrykerOutput/fluentvalidation"; testDir = "tests/EricksonLopez.Result.FluentValidation.Tests" }
    "MediatR"                 = @{ config = "stryker-mediatr-config.json"; output = "StrykerOutput/mediatr"; testDir = "tests/EricksonLopez.Result.MediatR.Tests" }
    "Serialization"           = @{ config = "stryker-serialization-config.json"; output = "StrykerOutput/serialization"; testDir = "tests/EricksonLopez.Result.Serialization.Tests" }
    "SerializationGenerators" = @{ config = "stryker-serialization-generators-config.json"; output = "StrykerOutput/serialization-generators"; testDir = "tests/EricksonLopez.Result.Serialization.Generators.Tests" }
    "DomainErrorsGenerators"  = @{ config = "stryker-domainerrors-generators-config.json"; output = "StrykerOutput/domainerrors-generators"; testDir = "tests/EricksonLopez.Result.DomainErrors.Generators.Tests" }
    "EntityFrameworkCore"     = @{ config = "stryker-efcore-config.json"; output = "StrykerOutput/efcore"; testDir = "tests/EricksonLopez.Result.EntityFrameworkCore.Tests" }
    "Polly"                   = @{ config = "stryker-polly-config.json"; output = "StrykerOutput/polly"; testDir = "tests/EricksonLopez.Result.Polly.Tests" }
    "MassTransit"             = @{ config = "stryker-masstransit-config.json"; output = "StrykerOutput/masstransit"; testDir = "tests/EricksonLopez.Result.MassTransit.Tests" }
    "Analyzers"               = @{ config = "stryker-analyzers-config.json"; output = "StrykerOutput/analyzers"; testDir = "tests/EricksonLopez.Result.Analyzers.Tests" }
    "Testing"                 = @{ config = "stryker-testing-config.json"; output = "StrykerOutput/testing"; testDir = "tests/EricksonLopez.Result.Testing.Tests" }
    "TestingNUnit"            = @{ config = "stryker-testing-nunit-config.json"; output = "StrykerOutput/testing-nunit"; testDir = "tests/EricksonLopez.Result.Testing.NUnit.Tests" }
    "TestingXUnit"            = @{ config = "stryker-testing-xunit-config.json"; output = "StrykerOutput/testing-xunit"; testDir = "tests/EricksonLopez.Result.Testing.XUnit.Tests" }
    "Dapr"                    = @{ config = "stryker-dapr-config.json"; output = "StrykerOutput/dapr"; testDir = "tests/EricksonLopez.Result.Dapr.Tests" }
    "Grpc"                    = @{ config = "stryker-grpc-config.json"; output = "StrykerOutput/grpc"; testDir = "tests/EricksonLopez.Result.Grpc.Tests" }
}

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
Set-Location $repoRoot

$targets = @()
if ($Package -eq "All") {
    $targets = $packages.Keys
} elseif ($packages.Contains($Package)) {
    $targets = @($Package)
} else {
    Write-Error "Unknown package '$Package'. Available options: $($packages.Keys -join ', '), All"
    exit 1
}

Write-Host "==================================================" -ForegroundColor Cyan
Write-Host "  STRYKER.NET LOCAL MUTATION TESTING RUNNER       " -ForegroundColor Cyan
Write-Host "==================================================" -ForegroundColor Cyan
Write-Host "Target Packages: $($targets -join ', ')"
Write-Host "Mutation Level : $MutationLevel`n"

dotnet tool restore 2>$null
$useLocalTool = ($LASTEXITCODE -eq 0)

$prevStrykerRun = $env:STRYKER_MUTATION_RUN
$env:STRYKER_MUTATION_RUN = "true"
$failed = $false

try {
    foreach ($t in $targets) {
        $entry = $packages[$t]
        $configPath = Join-Path $repoRoot $entry.config
        $outputDir = Join-Path $repoRoot $entry.output
        $testDir = Join-Path $repoRoot $entry.testDir

        if (-not (Test-Path $configPath)) {
            Write-Warning "Configuration file '$($entry.config)' not found. Skipping $t."
            continue
        }

        Write-Host "Running Stryker for $t ($($entry.config))..." -ForegroundColor Yellow
        Push-Location $testDir
        try {
            if ($useLocalTool) {
                dotnet tool run dotnet-stryker --config-file $configPath --mutation-level $MutationLevel --output $outputDir
            } else {
                dotnet stryker --config-file $configPath --mutation-level $MutationLevel --output $outputDir
            }
            $strykerExit = $LASTEXITCODE
        } finally {
            Pop-Location
        }
        if ($strykerExit -ne 0) {
            Write-Host "[FAIL] Stryker failed or fell below break threshold for $t" -ForegroundColor Red
            $failed = $true
        } else {
            Write-Host "[OK] $t passed Stryker mutation testing." -ForegroundColor Green
        }
    }
} finally {
    if ($null -eq $prevStrykerRun) {
        Remove-Item Env:STRYKER_MUTATION_RUN -ErrorAction SilentlyContinue
    } else {
        $env:STRYKER_MUTATION_RUN = $prevStrykerRun
    }
}

if ($failed) {
    Write-Host "`nOne or more packages failed the mutation quality gate." -ForegroundColor Red
    exit 1
}

Write-Host "`nAll tested packages passed the Stryker mutation quality gate!" -ForegroundColor Green
exit 0
