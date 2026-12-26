// Copyright © Erickson Lopez. MIT License.
#pragma warning disable CA1707, CA1822, CA1305
using System;
using System.Runtime.CompilerServices;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Columns;
using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Exporters;
using BenchmarkDotNet.Exporters.Csv;
using BenchmarkDotNet.Jobs;
using BenchmarkDotNet.Order;
using BenchmarkDotNet.Reports;
using BenchmarkDotNet.Running;
using EricksonLopez.Result;
using EricksonLopez.Result.Maybe;

namespace EricksonLopez.Result.Benchmarks;

public sealed class ThroughputColumn : IColumn
{
    public string Id => "Throughput";
    public string ColumnName => "Throughput";
    public bool AlwaysShow => true;
    public ColumnCategory Category => ColumnCategory.Custom;
    public int PriorityInCategory => 0;
    public bool IsNumeric => true;
    public UnitType UnitType => UnitType.Dimensionless;
    public string Legend => "Operations per second (ops/sec)";

    public string GetValue(Summary summary, BenchmarkCase benchmarkCase)
        => GetValue(summary, benchmarkCase, SummaryStyle.Default);

    public string GetValue(Summary summary, BenchmarkCase benchmarkCase, SummaryStyle style)
    {
        var report = summary[benchmarkCase];
        if (report?.ResultStatistics == null) return "N/A";

        long ops = Convert.ToInt64(benchmarkCase.Parameters["Operations"]);
        double meanSec = report.ResultStatistics.Mean / 1_000_000_000.0;
        if (meanSec <= 0) return "N/A";

        double throughput = ops / meanSec;
        if (throughput >= 1_000_000_000)
            return $"{throughput / 1_000_000_000:F2} G ops/s";
        if (throughput >= 1_000_000)
            return $"{throughput / 1_000_000:F2} M ops/s";
        if (throughput >= 1_000)
            return $"{throughput / 1_000:F2} K ops/s";
        return $"{throughput:F0} ops/s";
    }

    public bool IsDefault(Summary summary, BenchmarkCase benchmarkCase) => false;
    public bool IsAvailable(Summary summary) => true;
}

public sealed class ParadigmsBenchmarkConfig : ManualConfig
{
    public ParadigmsBenchmarkConfig()
    {
        AddJob(Job.Default
            .WithLaunchCount(1)
            .WithWarmupCount(3)
            .WithIterationCount(10)
            .WithId("ParadigmsScale"));

        AddDiagnoser(BenchmarkDotNet.Diagnosers.MemoryDiagnoser.Default);
        AddColumn(new ThroughputColumn());
        AddExporter(MarkdownExporter.GitHub);
        AddExporter(MarkdownExporter.Default);
        AddExporter(CsvExporter.Default);
    }
}

/// <summary>
/// Measures and compares execution time, allocations, Gen0 collections,
/// and throughput across 6 error-handling paradigms (Direct return, Tuple,
/// Nullable, Exception-based flow, Result&lt;T&gt;, and Maybe&lt;T&gt;)
/// across workloads from 1 to 1,000,000 operations.
/// </summary>
[Config(typeof(ParadigmsBenchmarkConfig))]
[Orderer(SummaryOrderPolicy.FastestToSlowest)]
[MemoryDiagnoser]
public class ParadigmsBenchmark
{
    private static readonly Error CachedBenchmarkError = Error.Validation("Bench.Validation", "Invalid operation value");

    [Params(1, 10, 100, 1000, 10000, 100000, 1000000)]
    public int Operations { get; set; }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int DirectOp(int i)
    {
        if ((i % 20) == 0) return -1;
        return (i * 3) ^ 0x55;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (bool IsSuccess, int Value, string? Error) TupleOp(int i)
    {
        if ((i % 20) == 0) return (false, 0, "Invalid value");
        return (true, (i * 3) ^ 0x55, null);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int? NullableOp(int i)
    {
        if ((i % 20) == 0) return null;
        return (i * 3) ^ 0x55;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int ExceptionOp(int i)
    {
        if ((i % 20) == 0) throw new InvalidOperationException("Invalid value");
        return (i * 3) ^ 0x55;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static Result<int> ResultOp(int i)
    {
        if ((i % 20) == 0) return Result.Failure<int>(CachedBenchmarkError);
        return Result.Success((i * 3) ^ 0x55);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static Result<int> ResultFreshErrorOp(int i)
    {
        if ((i % 20) == 0) return Result.Failure<int>(Error.Validation("Bench.Validation", "Invalid operation value"));
        return Result.Success((i * 3) ^ 0x55);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static Maybe<int> MaybeOp(int i)
    {
        if ((i % 20) == 0) return Maybe<int>.None;
        return Maybe<int>.From((i * 3) ^ 0x55);
    }

    [Benchmark(Baseline = true)]
    public int DirectReturn()
    {
        int acc = 0;
        for (int i = 1; i <= Operations; i++)
        {
            int res = DirectOp(i);
            if (res >= 0) acc += res;
        }
        return acc;
    }

    [Benchmark]
    public int Tuple()
    {
        int acc = 0;
        for (int i = 1; i <= Operations; i++)
        {
            var res = TupleOp(i);
            if (res.IsSuccess) acc += res.Value;
        }
        return acc;
    }

    [Benchmark]
    public int Nullable()
    {
        int acc = 0;
        for (int i = 1; i <= Operations; i++)
        {
            int? res = NullableOp(i);
            if (res.HasValue) acc += res.Value;
        }
        return acc;
    }

    [Benchmark]
    public int ExceptionBasedFlow()
    {
        int acc = 0;
        for (int i = 1; i <= Operations; i++)
        {
            try
            {
                acc += ExceptionOp(i);
            }
            catch (InvalidOperationException)
            {
                // Sentinel exception flow
            }
        }
        return acc;
    }

    [Benchmark]
    public int ResultT()
    {
        int acc = 0;
        for (int i = 1; i <= Operations; i++)
        {
            var res = ResultOp(i);
            if (res.IsSuccess) acc += res.Value;
        }
        return acc;
    }

    [Benchmark]
    public int ResultT_FreshError()
    {
        int acc = 0;
        for (int i = 1; i <= Operations; i++)
        {
            var res = ResultFreshErrorOp(i);
            if (res.IsSuccess) acc += res.Value;
        }
        return acc;
    }

    [Benchmark]
    public int MaybeT()
    {
        int acc = 0;
        for (int i = 1; i <= Operations; i++)
        {
            var res = MaybeOp(i);
            if (res.HasValue) acc += res.Value;
        }
        return acc;
    }
}
