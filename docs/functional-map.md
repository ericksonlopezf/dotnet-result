# Functional Map & Invariant Architecture (`EricksonLopez.Result`)

> **Architectural Archetype**: **Archetype I — Functional Primitives, Domain & Compile-Time Metaprogramming** (`EricksonLopez.Result` Tier `L0`).
> **Source of Truth**: All types, signatures, and diagnostics in this map correspond 1:1 with `docs/showcase/api-inventory.md` and `samples/EricksonLopez.Result.Showcase`.

---

## 1. The 5 Formal Invariant Axes

### (a) Caller Preconditions
- **Explicit Initialization Contract**: `Result`, `Result<TValue>`, and `Result<TValue, TError>` are `readonly struct` value types whose default memory state (`0`) is `ResultState.Uninitialized` (`IsUninitialized == true`). Callers MUST construct outcomes via `Result.Success(...)`, `Result.Failure(...)`, `Result.Try*`, `Result.Combine`, `Result.ValidateAll*`, or implicit conversions (`TValue` / `Error`), never via `default(Result)` for active business flows.
- **Non-Null Guards**: Passing `null` for `Error`, delegates (`mapper`, `bind`, `predicate`, `recovery`, `errorHandler`), `JsonTypeInfo<T>`, or `IValidator<T>` triggers eager `ArgumentNullException.ThrowIfNull(...)` at API boundaries before executing pipelines.
- **Bounded Recursion & Breadth**: `ErrorJsonConverter` enforces `MaxAllowedDepth = 32` and `MaxMetadataBreadth = 1024`; `Error.Equals` and `Error.StrictEquals` traverse nested `InnerErrors` iteratively beyond depth 32 without stack overflow.
- **Metadata & Allowlist Hygiene**: `ResultHttpOptions` freezes configuration upon first read/build (`ThrowIfFrozen`) and defaults `IncludeMetadata = false` and `IncludeDescription = false` unless explicitly opted in or allowlisted via `ConfigureAllowedMetadataKey(...)`.

### (b) Atomicity & Consistency Boundary
- **Pure Value-Type Transitions**: `Result` and `Result<TValue>` are immutable `readonly struct` envelopes. Monadic operators (`Map`, `Bind`, `Ensure`, `Recover`, `MapError`, `MapFailure`) produce a new value-type envelope without mutating prior instances.
- **Copy-on-Write Diagnostic Accumulation**: `Error` is `sealed` and immutable (`ImmutableArray<Error> InnerErrors`, `ImmutableDictionary<string, object>` metadata). `ErrorBuilder` is a `readonly struct` whose `With*` methods return updated builder copies (`RESULT003` flags discarded return values at compile time).
- **Pooled Multi-Result Aggregation**: `Result.Combine` and `Result.ValidateAll` accumulate errors using `ArrayPool<Error>` to avoid intermediate heap list allocations when `0` or `1` error occurs, emitting `WellKnownErrors.CombinedFailuresCode` only when `>= 2` errors fail.

### (c) Failure Model (`Result` / `Error` vs Guard Exceptions)
- **Expected Domain & Operational Failures**: Validation rules, missing entities (`Error.NotFound`, `Error.EntityNotFound`), conflicts (`Error.Conflict`, EF Core `DbUpdateConcurrencyException`, Dapr ETag mismatch), authorization/forbidden rejections, transient downstream outages (`Error.Unavailable`, `ErrorRetryability.Transient`), and caught boundary exceptions (`Result.Try`, `Result.TryAsync`, `Result.TryAsyncValue`, `ResultExceptionBehavior`) are represented as values inside `Result` / `Result<TValue>` / `Result<TValue, TError>`, NEVER via control-flow exceptions.
- **Contract / Bug Guard Exceptions**: Exceptions are reserved strictly for programmer contract violations and malformed transport payloads:
  - `InvalidOperationException`: accessing `.Value` on failure/uninitialized, accessing `.Error` on success, calling monadic combinators or `Result.Combine` / `Result.Merge` / `ToDaprTopicResult` on `default` (`IsUninitialized`), or throwing `ResultTransientFaultException` in MassTransit to trigger broker retry for `ErrorRetryability.Transient`.
  - `ArgumentNullException` / `ArgumentOutOfRangeException`: null arguments or invalid `maxDistinctErrorCodes` / status codes.
  - `JsonException`: rejecting `{"isUninitialized": true}`, malformed uninitialized JSON envelopes, or exceeding `ErrorJsonConverter.MaxAllowedDepth`.

### (d) Temporal Semantics
- **Cooperative Cancellation**: Async extensions (`ResultExtensions` on `Task<Result<T>>` / `ValueTask<Result<T>>`, `Result.TryAsync*`, `ValidateAllAsync`, `ValidateAllParallelAsync`, `EntityFrameworkResultExtensions`, `DaprResultStateExtensions`) inspect already-completed `ValueTask` instances synchronously before evaluating `cancellationToken.ThrowIfCancellationRequested()`, avoiding state-machine allocations on fast paths while honoring cancellation on async slow paths.
- **Temporal Error Diagnostics**: `Error.Timestamp` (`DateTimeOffset?` via `WithTimestamp`) and `Error.RetryAfter` (`TimeSpan?` via `WithRetryAfter`) capture failure timing and back-off hints without mutating ambient state.
- **Retryability & Circuit Breaking**: `ErrorRetryability` (`NotApplicable`, `Transient`, `Permanent`) and `Error.IsRetryable` govern Polly v8 `AddResultRetry` / `AddResultCircuitBreaker` and Dapr Pub/Sub `ToDaprTopicResult()` (`503` RETRY vs `200 {"status":"DROP"}`).

### (e) Real Safety & Liveness Guarantees Under Concurrency & Partial Partitions
- **Thread-Safe Immutability**: `Result`, `Result<TValue>`, `Result<TValue, TError>`, `Maybe<T>`, and `Error` contain no mutable shared state and can be passed safely across `Task.WhenAll` (`ValidateAllParallelAsync`), Polly retries, and concurrent consumers.
- **Ambient-Trace Isolation**: `Error.Sentinel(...)` bypasses ambient `Activity.Current` capture at static initialization time, preventing cross-request `TraceId` poisoning on `static readonly Error` fields.
- **Bounded Telemetry Cardinality**: `ResultMetrics` enforces `DefaultMaxDistinctErrorCodes = 256` and `MaxTagValueLength = 128` (overflowing to `OverflowTagValue = "__other__"`), preventing Prometheus/OTLP cardinality explosion under attack or burst failures.
- **Defense-in-Depth Boundary Redaction & SSRF Guards**: `FluentValidationResultExtensions` redacts sensitive property values (`password`, `token`, `secret`, etc.) to `"[REDACTED]"`; `SecurityValidationExtensions` blocks HTML injection, null bytes, and private/loopback SSRF URLs (`IsPublicHttpOrHttpsUrl`); `AspNetCore`, `MediatR`, `Grpc`, `MassTransit`, and `OpenTelemetry` sanitize exception details and metadata by default.

---

## 2. Archetype I End-to-End Lifecycle (6 Stages & Transition Contracts)

```mermaid
flowchart LR
    S1["1. Construction and Precondition Guard"] --> S2["2. Immutable Invariant Representation"]
    S2 --> S3["3. Monadic and LINQ Composition"]
    S3 --> S4["4. Compile-Time Analyzers and Generators"]
    S4 --> S5["5. Boundary Mapping and Serialization"]
    S5 --> S6["6. Deterministic Consumer Pattern Matching"]
```

### Per-Transition Contracts

| Stage | Input Type | Responsible Component | Observable Mutation / Effect | Output Type |
|---|---|---|---|---|
| **1. Construction & Precondition Guard** | Raw domain inputs, exceptions, `ValidationResult`, nullable entities | `Result`, `Error`, `ErrorBuilder`, `Maybe`, `FluentValidationResultExtensions`, `SecurityValidationExtensions` | Validates preconditions; wraps caught exceptions (`Try*`) or creates structured `Error` without throwing for expected failures | `Result`, `Result<TValue>`, `Result<TValue, TError>`, `Maybe<T>` |
| **2. Immutable Invariant Representation** | Validated state + `Error` descriptor | `Result`, `Result<TValue>`, `Error`, `WellKnownErrors`, `IResultOutcome`, `IResultFactory<TSelf>` | Seals value/error in `readonly struct` (`0 B` heap on success) and immutable `Error` graph | Immutable `Result` / `Result<TValue>` / `Error` |
| **3. Monadic / Expression / Mapping Composition** | Initialized `Result*` / `Maybe<T>` + `TState` + pure delegates | `ResultSyncExtensions` (`in`-ref), `ResultExtensions` (`Task` / `ValueTask`), `ResultLinqExtensions` | Short-circuits failures; evaluates `Ensure`, `Bind`, `Map`, `Tap*`, `Recover`, `Combine`, `Merge`, `ValidateAll*` without closures | Composed `Result<TNext>` / `Task<Result<TNext>>` / `ValueTask<Result<TNext>>` |
| **4. Compile-Time Source Generation & Diagnostics** | C# AST, `JsonSerializerContext`, `*.errors.json` | `EricksonLopez.Result.Analyzers`, `DomainErrorsGenerator`, `ResultJsonConverterGenerator` | Reports `RESULT001`..`RESULT014`, `RESULT_OTEL_001`, `RESULT_GEN_001`, `RESULT_DOM_001`..`004`; emits `*.g.cs` factories & AOT converters | Zero-reflection `.g.cs` code + build-time diagnostics |
| **5. Serialization / Persistence / Transport Boundary Mapping** | `Result<TValue>` / `IResultOutcome` + options | `Serialization`, `AspNetCore`, `OpenApi`, `OpenTelemetry`, `EntityFrameworkCore`, `Polly`, `MassTransit`, `Dapr`, `Grpc` | Serializes AOT JSON, emits RFC 9457 `ProblemDetails`, updates `Activity`/`Meter`, retries transient errors, maps EF/Dapr/gRPC/MassTransit faults | `IResult`, `IActionResult`, `RpcException`, `TopicEventResponse`, `ResultFault`, JSON |
| **6. Deterministic Consumer Pattern Matching** | Final `Result*` / `Maybe<T>` / `IResultOutcome` | Consumer callers (`Match`, `Execute`, `TryGetValue`, `Deconstruct`), `ResultAssertions`, `ErrorAssertions` | Exhaustively handles success and failure tracks or asserts test contracts (`XunitException` / `AssertionException`) | Concrete `TOut`, `void`, or test pass/fail |

---

## 3. Architecture & Package Topology (`flowchart TD`)

```mermaid
flowchart TD
    Core["EricksonLopez.Result (net10.0)"]
    Analyzers["EricksonLopez.Result.Analyzers (netstandard2.0)"]
    Generic["EricksonLopez.Result.Generic (net10.0)"]
    Maybe["EricksonLopez.Result.Maybe (net10.0)"]
    AspNetCore["EricksonLopez.Result.AspNetCore (net10.0)"]
    OpenApi["EricksonLopez.Result.OpenApi (net10.0)"]
    OTel["EricksonLopez.Result.OpenTelemetry (net10.0)"]
    Serialization["EricksonLopez.Result.Serialization (net10.0)"]
    SerGen["EricksonLopez.Result.Serialization.Generators (netstandard2.0)"]
    DomGen["EricksonLopez.Result.DomainErrors.Generators (netstandard2.0)"]
    FluentVal["EricksonLopez.Result.FluentValidation (net10.0)"]
    MediatR["EricksonLopez.Result.MediatR (net10.0)"]
    EFCore["EricksonLopez.Result.EntityFrameworkCore (net10.0)"]
    Polly["EricksonLopez.Result.Polly (net10.0)"]
    MassTransit["EricksonLopez.Result.MassTransit (net10.0)"]
    Dapr["EricksonLopez.Result.Dapr (net10.0)"]
    Grpc["EricksonLopez.Result.Grpc (net10.0)"]
    Testing["EricksonLopez.Result.Testing (net10.0)"]
    TestingXUnit["EricksonLopez.Result.Testing.XUnit (net10.0)"]
    TestingNUnit["EricksonLopez.Result.Testing.NUnit (net10.0)"]

    Core -.->|"Bundled Analyzer"| Analyzers
    Generic --> Core
    Maybe --> Core
    AspNetCore --> Core
    OpenApi --> Core
    OTel --> Core
    Serialization --> Core
    Serialization -.->|"Bundled Generator"| SerGen
    DomGen -.->|"Emits Error Factories"| Core
    FluentVal --> Core
    MediatR --> Core
    EFCore --> Core
    EFCore --> Maybe
    Polly --> Core
    MassTransit --> Core
    Dapr --> Core
    Grpc --> Core
    Testing --> Core
    TestingXUnit --> Testing
    TestingNUnit --> Testing
```

---

## 4. Runtime Sequence Diagram (`sequenceDiagram`)

```mermaid
sequenceDiagram
    participant Client as "HTTP / gRPC Client"
    participant Boundary as "ResultEndpointFilter / ResultServerInterceptor"
    participant Pipeline as "MediatR / FluentValidation / Polly"
    participant Domain as "Result<T> & Error Pipeline"
    participant OTel as "ResultActivityExtensions & ResultMetrics"

    Client->>Boundary: "Send Command or Query"
    Boundary->>Pipeline: "Invoke Handler"
    Pipeline->>Domain: "ValidateToResult / ExecuteResultAsync / Ensure"
    alt "Success Track"
        Domain-->>Pipeline: "Result<OrderDto>.Success(dto)"
        Pipeline->>OTel: "TraceOutcome (Success)"
        Pipeline-->>Boundary: "Result<OrderDto> (IsSuccess = true)"
        Boundary-->>Client: "200 OK / gRPC OK"
    else "Failure Track"
        Domain-->>Pipeline: "Result<OrderDto>.Failure(Error)"
        Pipeline->>OTel: "TraceOutcome (Tags + Bounded Metrics)"
        Pipeline-->>Boundary: "Result<OrderDto> (IsFailure = true)"
        Boundary-->>Client: "RFC 9457 ProblemDetails / RpcException + Trailers"
    end
```

---

## 5. Result State Lifecycle (`stateDiagram-v2`)

```mermaid
stateDiagram-v2
    [*] --> Uninitialized : "default(Result<T>)"
    Uninitialized --> Success : "Result.Success(value)"
    Uninitialized --> Failure : "Result.Failure(error)"
    Success --> Failure : "Ensure(false) or Bind(failure)"
    Success --> Success : "Map / Bind(success) / TapOnSuccess"
    Failure --> Success : "Recover(success)"
    Failure --> Failure : "MapError / TapOnFailure / Recover(failure)"
    Success --> [*] : "Match / Execute / TryGetValue / ToHttpResult"
    Failure --> [*] : "Match / MapFailure / ToProblemDetails"
```

---

## 6. Core Contract Relationships (`classDiagram`)

```mermaid
classDiagram
    class IResultOutcome {
        <<interface>>
        +bool IsSuccess
        +bool IsFailure
        +bool IsUninitialized
        +Error? Error
        +object? RawValue
        +TryGetRawValue~T~(out T value) bool
    }

    class IResultFactory~TSelf~ {
        <<interface>>
        +CreateFailure(Error error)$ TSelf
    }

    class Result {
        <<readonly struct>>
        +Success()$ Result
        +Failure(Error error)$ Result
        +Combine(Result[] results)$ Result
        +ValidateAll(Func~Result~[] validators)$ Result
        +Match~TOut~(Func onSuccess, Func onFailure) TOut
    }

    class Result~TValue~ {
        <<readonly struct>>
        +TValue Value
        +Success(TValue value)$ Result~TValue~
        +Failure(Error error)$ Result~TValue~
        +Map~TNext~(Func mapper) Result~TNext~
        +Bind~TNext~(Func bind) Result~TNext~
        +Ensure(Func predicate, Error error) Result~TValue~
    }

    class Error {
        <<sealed class>>
        +string Code
        +string Description
        +ErrorType Type
        +ErrorSeverity Severity
        +ErrorRetryability Retryability
        +Sentinel(string code, string desc)$ Error
        +EntityNotFound~TKey~(string entity, TKey key)$ Error
        +Create(string code, string desc)$ ErrorBuilder
    }

    IResultOutcome <|.. IResultFactory~TSelf~
    IResultFactory~TSelf~ <|.. Result
    IResultFactory~TSelf~ <|.. Result~TValue~
    Result --> Error : "holds on failure"
    Result~TValue~ --> Error : "holds on failure"
```
