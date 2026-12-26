# Performance Optimization Guide

This document explains the zero-allocation architecture, memory mechanics, and performance diagnostic analyzers in `EricksonLopez.Result`.

---

## 1. Zero-Allocation Happy Path

In high-throughput microservices (10,000+ QPS), object allocations trigger frequent Garbage Collection (GC) pauses and CPU cache thrashing. `EricksonLopez.Result` enforces zero heap allocations on successful domain execution:

1. **`readonly struct` Envelopes**: Both `Result` and `Result<TValue>` reside on the execution stack or directly inside CPU registers during JIT compilation.
2. **`ReadOnlySpan<T>` and `ArrayPool<T>`**: Combinator methods (`Result.Combine`, `Result.ValidateAll`) rent buffers from `ArrayPool<Error>.Shared`, avoiding heap allocations when aggregating errors.
3. **Ambient `TraceId` Capture**: Captures `Activity.Current?.TraceId.ToHexString()` into `Error.TraceId` when an `Activity` is active (`null` / zero allocation when no `Activity` is active or when constructed via `Error.Sentinel(...)` / `Error.None`).

---

## 2. Diagnostic Rules

### `RESULT001` — `Result<T>` Value Type is Excessively Large

#### Cause
A generic `Result<T>` is instantiated where `T` is a value type (`struct`) that causes the total `Result<T>` struct size to exceed the **32-byte threshold**.

#### Severity
⚠️ **`Warning`**

#### Rationale
`Result<T>` is a `readonly struct` that is passed by value across monadic pipeline stages (`Map`, `Bind`, `Ensure`, `Match`). While small structs (such as `int`, `Guid`, `decimal`, `DateTimeOffset` — up to 16 bytes) fit comfortably in CPU registers, large structs require copying dozens of bytes in memory on every method call, causing significant CPU memory-bus overhead in hot paths.

#### How to Fix
Wrap large struct data in a `class` or `record` (reference type):

```csharp
// ❌ WRONG (Triggers RESULT001 — Large struct causes heavy pass-by-value copying):
public static class PayloadExamples
{
    public static Result<LargePayloadStruct> Process() => Result.Success(new LargePayloadStruct(1m, 2m, 3m, 4m));

    // ✅ CORRECT (Reference type allocated once, passed by 8-byte reference):
    public static Result<LargePayload> ProcessRef() => Result.Success(new LargePayload(1m, 2m, 3m, 4m));
}

public struct LargePayloadStruct // 64+ bytes
{
    public decimal A, B, C, D;
    public LargePayloadStruct(decimal a, decimal b, decimal c, decimal d) => (A, B, C, D) = (a, b, c, d);
}

public sealed record LargePayload(decimal A, decimal B, decimal C, decimal D);
```

---

### `RESULT004` — Lambda Captures Locals in Result Pipeline (Closure Allocation)

#### Cause
A lambda expression passed to a Result monadic operator (`Map`, `Bind`, `Ensure`, `TapOnSuccess`, `TapOnFailure`, `Recover`, `Inspect`) captures local variables or parameters from its enclosing scope.

#### Severity
⚠️ **`Warning`**

#### Rationale
When a lambda captures an outer variable, the C# compiler generates a hidden display class (`<>c__DisplayClass`) on the GC heap for every execution. In high-throughput hot paths, this defeats the zero-allocation guarantees of the Result struct.

#### How to Fix
Use the **`TState` overloads** with a `static` lambda. The external state is passed directly into the method argument, eliminating the compiler display class:

```csharp
// ❌ WRONG (Triggers RESULT004 — Allocates display class on every iteration):
Guid tenantId = userContext.TenantId;
var result = service.GetOrder(orderId)
    .Ensure(order => order.TenantId == tenantId, DomainErrors.Order.InvalidTenant);

// ✅ CORRECT (Zero GC allocation via TState overload and static lambda):
Guid tenantId = userContext.TenantId;
var result = service.GetOrder(orderId)
    .Ensure(
        state: tenantId,
        predicate: static (tId, order) => order.TenantId == tId,
        error: DomainErrors.Order.InvalidTenant);
```

---

## 3. Running BenchmarkDotNet Suites & Regression Gate

All benchmarks live in `benchmarks/EricksonLopez.Result.Benchmarks/EricksonLopez.Result.Benchmarks.csproj` (`TargetFramework: net10.0`, `BenchmarkDotNet 0.15.8`):

```bash
# Run all benchmarks locally in short mode
dotnet run --project benchmarks/EricksonLopez.Result.Benchmarks/EricksonLopez.Result.Benchmarks.csproj \
  --configuration Release --framework net10.0 -- \
  --filter "*" --job short --runtimes net10.0

# Verify zero-allocation and latency regression gate (<= 5%) against committed baseline
pwsh ./scripts/verify-benchmark-gate.ps1 \
  -ReportDir ./BenchmarkDotNet.Artifacts/results \
  -BaselinePath ./benchmarks/results/baseline.json \
  -MaxLatencyRegressionPercent 5.0
```

---

## 4. Committed BenchmarkDotNet Measurements

> **Environment:** `BenchmarkDotNet v0.15.8`, Linux Ubuntu 24.04.5 LTS (Noble Numbat), AMD EPYC 7763 2.45GHz (1 CPU, 4 logical / 2 physical cores), `.NET SDK 10.0.401`, `.NET 10.0.12`, X64 RyuJIT x86-64-v3. Source artifacts: [`benchmarks/results/results/`](../benchmarks/results/results) and [`benchmarks/results/baseline.json`](../benchmarks/results/baseline.json) (`231` benchmark entries).

### 4.1 Result Construction (`ResultConstructionBenchmarks`)

| Method | Runtime | Mean | Median | Allocated |
|---|---|---:|---:|---:|
| `Success_NonGeneric` | `.NET 10.0` | `0.0000 ns` | `0.0000 ns` | **0 B** |
| `Failure_NonGeneric` | `.NET 10.0` | `0.0000 ns` | `0.0000 ns` | **0 B** |
| `Success_Int` | `.NET 10.0` | `0.0000 ns` | `0.0000 ns` | **0 B** |
| `ImplicitConversion_Value` | `.NET 10.0` | `0.0000 ns` | `0.0000 ns` | **0 B** |
| `Failure_Int` | `.NET 10.0` | `0.0001 ns` | `0.0000 ns` | **0 B** |
| `ImplicitConversion_Error` | `.NET 10.0` | `0.0002 ns` | `0.0000 ns` | **0 B** |
| `Success_String` | `.NET 10.0` | `0.2335 ns` | `0.2334 ns` | **0 B** |
| `Success_Guid` | `.NET 10.0` | `657.6310 ns` | `657.4087 ns` | **0 B** |

### 4.2 Monadic Pipeline (`ResultPipelineBenchmarks`)

| Method | Runtime | Mean | Allocated | Alloc Ratio |
|---|---|---:|---:|---:|
| `Map_Success_Lambda` | `.NET 10.0` | `0.5443 ns` | **0 B** | 0.00 |
| `Tap_Success_Lambda` | `.NET 10.0` | `0.8428 ns` | **0 B** | 0.00 |
| `Map_Failure_TState` | `.NET 10.0` | `1.0299 ns` | **0 B** | 0.00 |
| `Ensure_Success_Fails` | `.NET 10.0` | `1.1874 ns` | **0 B** | 0.00 |
| `Map_Success_TState` | `.NET 10.0` | `1.2053 ns` | **0 B** | 0.00 |
| `Ensure_Success_Passes_TState` | `.NET 10.0` | `1.2353 ns` | **0 B** | 0.00 |
| `Tap_Success_TState` | `.NET 10.0` | `1.8646 ns` | **0 B** | 0.00 |
| `Bind_Failure_Lambda` | `.NET 10.0` | `3.7344 ns` | **0 B** | 0.00 |
| `Bind_Success_TState` | `.NET 10.0` | `4.7037 ns` | **0 B** | 0.00 |
| `FullPipeline_TState` | `.NET 10.0` | `17.3640 ns` | **32 B** | 0.50 |

### 4.3 Compound Validation & Error Building (`ValidationBenchmarks`, `ErrorBenchmarks`)

| Benchmark | Parameters | Runtime | Mean | Allocated |
|---|---|---|---:|---:|
| `ValidateAll_AllSuccess` | `FieldCount=4` | `.NET 10.0` | `12.33 ns` | **0 B** |
| `ValidateAll_AllSuccess` | `FieldCount=10` | `.NET 10.0` | `24.74 ns` | **0 B** |
| `ValidateAll_OneFailure` | `FieldCount=4` | `.NET 10.0` | `79.37 ns` | 144 B |
| `ValidateAll_MultipleFailures` | `FieldCount=4` | `.NET 10.0` | `308.00 ns` | 552 B |
| `Builder_Simple` | — | `.NET 10.0` | `21.36 ns` | 104 B |
| `Factory_Validation` | — | `.NET 10.0` | `22.36 ns` | 104 B |
| `Factory_Failure` | — | `.NET 10.0` | `23.38 ns` | 104 B |
