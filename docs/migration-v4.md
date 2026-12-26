# Migration Guide: v3.0.0 to v4.0.0

This guide describes every breaking change between the published `v3.0.0` baseline and `v4.0.0` across the `EricksonLopez.Result` lockstep ecosystem, along with exact upgrade actions.

---

## Summary of Breaking Changes

| Area / Package | Change | Category | Upgrade Action |
|---|---|---|---|
| `Target Framework` | Consolidated all 17 runtime and testing packages exclusively onto `.NET 10.0 LTS` (`net10.0`; `netstandard2.0` retained exclusively for the 3 Roslyn analyzer/generator packages) | Target Framework | Upgrade consuming projects to target `net10.0` (`global.json` SDK `10.0.100+`). |
| `Result` (`Core`) | Combinators (`Map`, `Bind`, `Match`, `Tap`, `OrElse`, `Ensure`, `Recover`, `Inspect`) validate delegate arguments eagerly via `ArgumentNullException.ThrowIfNull`; `Error.Equals` / `Error.GetHashCode` incorporate `InnerErrors` (bounded at depth 32); `Error.ToString()` emits enriched diagnostics; `Error.NullValue` uses `Error.Sentinel(...)`; `IResultOutcome` adds `TryGetRawValue<T>` | Behavioral / Binary | Supply non-null delegates, avoid matching raw `ToString()` strings, expect distinct composite error hashes, and recompile custom `IResultOutcome` implementations. |
| `Result` & `Serialization` Packaging | Bundled `EricksonLopez.Result.Analyzers.dll` in `EricksonLopez.Result` and `EricksonLopez.Result.Serialization.Generators.dll` in `EricksonLopez.Result.Serialization` under `analyzers/dotnet/cs/` | Compile-Time (`TreatWarningsAsErrors`) | Address or configure `RESULT001`–`RESULT014` and `RESULT_GEN_001` warnings emitted during compilation. |
| `Maybe` | `Maybe<T>.Map` uses `Maybe<TNext>.Some` (preserving `HasValue == true` for nullable projections) rather than collapsing `null` to `None` | Behavioral | Call `Maybe<T>.MapOptional(...)` when `null` projection results must collapse to `Maybe<TNext>.None`. |
| `Serialization` | `ErrorJsonConverter`, `ResultJsonConverter`, and `ResultOfTJsonConverter<T>` reject truncated streams, `{"isUninitialized": true}`, and `{"isSuccess": false, "isFailure": false}` with `JsonException` | Wire Format / Behavioral | Ensure JSON producers never emit uninitialized `Result` payloads or truncated streams. |
| `Serialization.Generators` | Removed `ResultMetricsVersionGenerator` and `ResultMetricsVersionConstants.g.cs` | Binary / ABI | Reference `ResultMetrics.AssemblyVersion` in `EricksonLopez.Result.OpenTelemetry` if needed; remove references to `ResultMetricsVersionConstants`. |
| `DomainErrors.Generators` | Enabled `RESULT_DOM_001`–`RESULT_DOM_004` warnings by default on invalid `*.errors.json` entries | Compile-Time (`TreatWarningsAsErrors`) | Fix invalid identifiers, duplicate signatures, malformed JSON, or unrecognized `type`/`severity`/`retryability` values in `*.errors.json`. |
| `Analyzers` | Enabled `RESULT014` (`DefaultResultBooleanConditionAnalyzer`) at `Warning` severity by default | Compile-Time (`TreatWarningsAsErrors`) | Initialize `Result` values explicitly and inspect `.IsSuccess` / `.IsFailure` / `.IsUninitialized` instead of boolean evaluation of `default(Result)`. |
| `AspNetCore` | `ProducesResult<T>` changed extension receiver from `RouteHandlerBuilder` to `IEndpointConventionBuilder` / `RouteGroupBuilder`, and `ResultHttpOptions.IncludeMetadata` now defaults to `false` | Compile-Time / Binary / Behavioral | Recompile against `4.0.0`; call `ConfigureAllowedMetadataKey(...)` or set `IncludeMetadata = true` explicitly if HTTP clients rely on `Error.Metadata` in `ProblemDetails`. |
| `EntityFrameworkCore` | Disabled `IsAotCompatible` and `EnableTrimAnalyzer` (`false`) and redacted unexpected database `Exception.Message` values | AOT / Behavioral | Do not reference `EntityFrameworkCore` in Native AOT roots expecting `IsAotCompatible=true`; inspect logs rather than `Error.Description` for unexpected EF Core errors. |
| `MediatR` | `ResultExceptionBehavior` redacts `Exception.Message` and CLR exception type names by default (`"Handler.UnexpectedException"`) | Behavioral / Security | Pass a custom `errorFactory` only for non-sensitive exception mapping (`RESULT010` warns if `ex.Message` is exposed). |
| `Grpc` | `ResultServerInterceptor` defaults to `includeExceptionDetails: false, includeMetadata: false`; `GrpcErrorMapper` percent-encodes non-ASCII trailers (`%u%`) and strips `-bin` keys | Behavioral / Security | Construct `new ResultServerInterceptor(includeExceptionDetails: true, includeMetadata: true)` explicitly only in trusted internal/development boundaries. |
| `MassTransit` | `ResultConsumeFilter<TMessage>` actively inspects `IResultOutcome`, publishes `ResultFault` on permanent failures, throws `ResultTransientFaultException` on transient failures, and redacts unhandled exception messages | Behavioral | Ensure downstream consumers and retry policies expect `ResultTransientFaultException` on `ErrorRetryability.Transient` and `ResultFault` on permanent errors. |
| `Dapr` | `ToDaprTopicResult` returns HTTP `200 OK` (`{"status":"DROP"}`) instead of `422` for permanent failures and throws `InvalidOperationException` on uninitialized results; `GetStateWithResultAsync<T>` checks state ETag rather than `value is null` | Behavioral / Wire Format | Update Pub/Sub failure assertions for HTTP `200 OK` (`"DROP"`). Missing value-type state entries now accurately return `Dapr.StateNotFound` failure. |
| `OpenTelemetry` | `TraceOutcome` omits `Error.Description` from `Activity.StatusDescription` by default and leaves 4xx-equivalent domain errors as `ActivityStatusCode.Unset` | Behavioral / Security | Opt in via `ResultTraceOptions { IncludeErrorDescriptionInStatus = true, RecordClientErrorsAsActivityError = true }` when required. |
| `Testing.XUnit` | Switched assertion dependency from `xunit.v3.assert` to `xunit.assert` (`2.9.3`) | Dependency / Packaging | Align consuming xUnit test projects with `xunit.assert` (`2.9.3`) or use `EricksonLopez.Result.Testing` directly. |

---

## Detailed Upgrade Steps

### 1. Core & `.NET 10.0 LTS` Consolidation (`EricksonLopez.Result`)

- All 17 runtime and testing packages now target `.NET 10.0 LTS` (`net10.0`) exclusively with C# 14 (`LangVersion=14.0`), eliminating legacy `net8.0`, `net9.0`, and runtime `netstandard2.0` polyfills. Roslyn compiler packages (`EricksonLopez.Result.Analyzers`, `EricksonLopez.Result.DomainErrors.Generators`, and `EricksonLopez.Result.Serialization.Generators`) continue targeting `netstandard2.0` (`Microsoft.CodeAnalysis.CSharp 5.9.0`).
- `static readonly Error` fields should use `Error.Sentinel(...)` rather than `Error.Failure(...)` / `Error.Validation(...)` to guarantee ambient-trace-free static instances (`Error.NullValue` and `Error.ValidationError` now use `Sentinel`).
- `IResultFactory<TSelf>` enables reflection-free failure construction in generic pipelines; `IResultOutcome.TryGetRawValue<T>(out T)` provides typed extraction without boxing `Result<TValue>` structs.

### 2. `Maybe<T>.Map` vs `Maybe<T>.MapOptional` (`EricksonLopez.Result.Maybe`)

```csharp
using EricksonLopez.Result.Maybe;

// Before (v3.0.0): Map collapsed null projection results into Maybe.None
Maybe<string> collapsed = Maybe<int>.Some(42).Map(_ => (string?)null)!;

// After (v4.0.0): Use MapOptional when null must collapse to None
Maybe<string> collapsed = Maybe<int>.Some(42).MapOptional(_ => (string?)null);
```

### 3. ASP.NET Core & OpenAPI (`AspNetCore`, `OpenApi`)

If your HTTP API relies on returning custom `Error.Metadata` entries inside RFC 9457 `ProblemDetails` responses:

```csharp
using EricksonLopez.Result.AspNetCore;
using Microsoft.Extensions.DependencyInjection;

builder.Services.AddResultHttpOptions(options =>
{
    options.IncludeMetadata = false; // Secure default in v4.0.0
    options.ConfigureAllowedMetadataKey("correlationSource");
});
```

### 4. OpenTelemetry (`OpenTelemetry`)

To restore verbose descriptions on error spans in non-production environments:

```csharp
using EricksonLopez.Result;
using EricksonLopez.Result.OpenTelemetry;

var traceOptions = new ResultTraceOptions
{
    IncludeErrorDescriptionInStatus = builder.Environment.IsDevelopment(),
    RecordClientErrorsAsActivityError = false
};
result.TraceOutcome("CreateOrder", metrics: metrics, options: traceOptions);
```

### 5. gRPC & MassTransit

Both `ResultServerInterceptor()` and `ResultConsumeFilter<TMessage>()` keep parameterless constructors while defaulting to strict exception-detail redaction. Explicitly opt in via constructor arguments only inside isolated internal telemetry pipelines.

### 6. Serialization Generators (`EricksonLopez.Result.Serialization.Generators`)

`ResultMetricsVersionGenerator` was removed in `4.0.0`. Any references to the generated `ResultMetricsVersionConstants` class must be removed or replaced with `ResultMetrics.AssemblyVersion` in `EricksonLopez.Result.OpenTelemetry`.
