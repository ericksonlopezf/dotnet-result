# Architecture & Design Overview

This document describes the architectural principles, structural models, telemetry integration, and execution pipelines of the `EricksonLopez.Result` ecosystem (`.NET 10.0 LTS` runtime packages + `.NET Standard 2.0` Roslyn analyzers and source generators).

---

## 1. Clean Architecture & Result Flow

In Clean Architecture and Domain-Driven Design (DDD), domain rules, validation logic, and business invariants communicate expected failures as domain values rather than control-flow exceptions.

```mermaid
sequenceDiagram
    participant Client as "API Client / Consumer"
    participant API as "ASP.NET Core Minimal API"
    participant App as "Application Service"
    participant Domain as "Domain Model"
    participant Telemetry as "OpenTelemetry Activity"

    Client->>API: "POST /orders"
    API->>Telemetry: "Start Activity (CreateOrder)"
    API->>App: "Execute(CreateOrderCommand)"
    App->>Domain: "Order.Create(id, items)"

    alt "Invariant Passed (Success Path)"
        Domain-->>App: "Result<Order>.Success(order)"
        App-->>API: "Result<OrderDto>.Success(dto)"
        API->>Telemetry: "TraceOutcome(Success)"
        API-->>Client: "200 OK (JSON OrderDto)"
    else "Domain Rule Failed (Expected Failure Path)"
        Domain-->>App: "Result<Order>.Failure(Error.Validation(...))"
        App-->>API: "Result<OrderDto>.Failure(error)"
        API->>Telemetry: "TraceOutcome(Error tags)"
        API-->>Client: "400 Bad Request (RFC 9457 ProblemDetails)"
    end
```

---

## 2. Railway-Oriented Programming (ROP) Pipeline Flow

Monadic chaining allows operations to execute in sequence on the **Success Track**, while automatically short-circuiting to the **Failure Track** if any step evaluates to a failure.

```mermaid
flowchart TD
    Start["Input Data"] --> Ensure{"Ensure(predicate)"}
    Ensure -- "Pass" --> Bind["Bind(Async Service Call)"]
    Ensure -- "Fail" --> FailTrack["Return Result.Failure"]

    Bind -- "Success" --> Map["Map(To DTO)"]
    Bind -- "Failure" --> FailTrack

    Map --> Tap["Tap(Side Effects / Cache / Logging)"]
    Tap --> Match{"Match / ToHttpResult"}

    Match -- "Success" --> OkRes["200 OK / Success Value"]
    Match -- "Failure" --> ProbRes["RFC 9457 ProblemDetails"]
```

---

## 3. Readonly Struct Memory & State Layout

Both `Result` and `Result<TValue>` are implemented as `readonly struct` value types with `[StructLayout(LayoutKind.Auto)]` to eliminate heap allocation overhead on the success path.

```mermaid
stateDiagram-v2
    [*] --> Uninitialized : "default(Result) / default(Result<T>)"
    Uninitialized --> Success : "Result.Success() / Result.Success(value)"
    Uninitialized --> Failure : "Result.Failure(error)"

    state Success {
        S1 : "IsSuccess = true, IsFailure = false"
        S2 : "Value = Valid Instance"
        S3 : "Error = Throws InvalidOperationException"
    }

    state Failure {
        F1 : "IsSuccess = false, IsFailure = true"
        F2 : "Value = Throws InvalidOperationException"
        F3 : "Error = Valid Error Instance"
    }

    state Uninitialized {
        U1 : "IsUninitialized = true"
        U2 : "Value = Throws InvalidOperationException"
        U3 : "Error = WellKnownErrors.UninitializedError"
    }
```

### Memory Footprint Comparison

| Component | Type | Heap Allocation |
|---|---|---|
| `Result` Envelope | `readonly struct` | **0 bytes** (allocated on stack or CPU register) |
| `Result<TValue>` Envelope | `readonly struct` | **0 bytes** (stack / register) |
| `Result<TValue, TError>` | `readonly struct` | **0 bytes** (strongly-typed compile-time error) |
| `Maybe<T>` Envelope | `readonly struct` | **0 bytes** (optional DDD entity wrapper) |
| `TValue` (Value Type e.g., `int`, `Guid`) | `struct` | **0 bytes** (stored inline within struct) |
| `TValue` (Reference Type e.g., `User`) | `class` | Allocated on heap when instantiated |
| `Error` | `sealed class` | Heap allocated on failure path only (`0` heap allocation on success via `readonly struct Result` / `Result<TValue>`, and `0` per-call allocation on static failures via `Error.Sentinel(...)`) |
| `ErrorBuilder` | `readonly struct` | **0 bytes** (stack-allocated builder for compound errors) |

---

## 4. ASP.NET Core HTTP Mapping Architecture

`EricksonLopez.Result.AspNetCore` integrates with ASP.NET Core via `.ToHttpResult()`, `.ToActionResult()`, `ProblemDetailsExceptionHandler`, and `ResultEndpointFilter`.

```mermaid
flowchart LR
    Res["Result / Result&lt;T&gt;"] --> Filter["ResultEndpointFilter / ToHttpResult"]
    Filter --> Check{"IsSuccess?"}
    Check -- "Yes" --> HTTP200["Results.Ok(value) / Results.NoContent()"]
    Check -- "No" --> MapError["Map ErrorType to HTTP Code"]

    MapError --> V["Validation -> 400 Bad Request"]
    MapError --> U["Unauthorized -> 401 Unauthorized"]
    MapError --> F["Forbidden -> 403 Forbidden"]
    MapError --> NF["NotFound -> 404 Not Found"]
    MapError --> C["Conflict -> 409 Conflict"]
    MapError --> S["Unavailable -> 503 Service Unavailable"]
    MapError --> E["Failure/Unexpected -> 500 Server Error"]

    V --> ProbDetails["RFC 9457 ProblemDetails Payload"]
    U --> ProbDetails
    F --> ProbDetails
    NF --> ProbDetails
    C --> ProbDetails
    S --> ProbDetails
    E --> ProbDetails
```

---

## 5. OpenTelemetry Activity & Metrics Pipeline

`EricksonLopez.Result.OpenTelemetry` attaches diagnostic attributes directly to OpenTelemetry `ActivitySource` spans and updates bounded-cardinality `ResultMetrics` statistics:

```mermaid
sequenceDiagram
    participant Code as "Domain / Service Layer"
    participant Activity as "OpenTelemetry Activity"
    participant Metrics as "ResultMetrics (Meter)"
    participant Exporter as "OTLP Collector / Prometheus"

    Code->>Activity: "TraceOutcome(opName, activity, metrics, options)"
    alt "Server/Unexpected Failure (5xx equivalent)"
        Activity->>Activity: "SetStatus(ActivityStatusCode.Error, error.Code)"
        Activity->>Activity: "SetTag(ericksonlopez.result.error.code, error.Code)"
        Activity->>Activity: "SetTag(error.type, error.Type)"
    else "Client/Domain Failure (4xx equivalent, default options)"
        Activity->>Activity: "Keep Status Unset and record error tags"
    else "Success Result"
        Activity->>Activity: "SetTag(ericksonlopez.result.outcome, success)"
    end

    Code->>Metrics: "TrackSuccess(opName) / TrackFailure(opName, code, type)"
    Metrics->>Metrics: "Counter.Add(1, bounded tags)"
    Metrics->>Exporter: "Export Telemetry Data"
```

---

## 6. System.Text.Json Serialization Architecture

`EricksonLopez.Result.Serialization` utilizes custom AOT-safe converters and source-generated `JsonSerializerContext` registrations emitted by `EricksonLopez.Result.Serialization.Generators`:

```mermaid
flowchart TD
    Obj["Result / Result&lt;T&gt; / Error / Maybe&lt;T&gt;"] --> Converter{"Converter Context"}
    Converter -- "Explicit Converters" --> Converters["ResultJsonConverter / ResultOfTJsonConverter&lt;T&gt;"]
    Converter -- "NativeAOT / Trimming" --> Context["ResultJsonSerializerContext / AddResultConverters()"]

    Converters --> JSON["JSON String Payload"]
    Context --> JSON

    JSON --> Deserializer["JsonSerializer.Deserialize"]
    Deserializer --> Obj
```

---

## 7. Asynchronous State Machine Wrapper Pattern (ADR-008)

To maximize compatibility with asynchronous code coverage and instrumentation tools and prevent testing deadlocks when dealing with `ValueTask`, asynchronous combinators use a state-machine splitting pattern:

```csharp
// 1. The Public Wrapper (No 'async' modifier, returns ValueTask)
public static ValueTask<Result> Map(this ValueTask<Result> task, Func<Result> next)
{
    if (task.IsCompletedSuccessfully)
    {
        return new ValueTask<Result>(task.Result.Map(next));
    }

    return new ValueTask<Result>(MapCore(task, next));
}

// 2. The Private Core Method (Generates the IAsyncStateMachine)
private static async Task<Result> MapCore(ValueTask<Result> task, Func<Result> next)
{
    var result = await task.ConfigureAwait(false);
    return result.Map(next);
}
```

---

## 8. Project Dependency Graph (All 20 Ecosystem Packages)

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
    Generators["EricksonLopez.Result.Serialization.Generators (netstandard2.0)"]
    DomainErrors["EricksonLopez.Result.DomainErrors.Generators (netstandard2.0)"]
    EFCore["EricksonLopez.Result.EntityFrameworkCore (net10.0)"]
    Polly["EricksonLopez.Result.Polly (net10.0)"]
    MassTransit["EricksonLopez.Result.MassTransit (net10.0)"]
    Dapr["EricksonLopez.Result.Dapr (net10.0)"]
    Grpc["EricksonLopez.Result.Grpc (net10.0)"]
    Testing["EricksonLopez.Result.Testing (net10.0)"]
    TestingXUnit["EricksonLopez.Result.Testing.XUnit (net10.0)"]
    TestingNUnit["EricksonLopez.Result.Testing.NUnit (net10.0)"]
    FluentVal["EricksonLopez.Result.FluentValidation (net10.0)"]
    MediatR["EricksonLopez.Result.MediatR (net10.0)"]

    Core -.->|"Bundled Analyzer"| Analyzers
    Generic --> Core
    Maybe --> Core
    AspNetCore --> Core
    OpenApi --> Core
    OTel --> Core
    Serialization --> Core
    Serialization -.->|"Bundled Generator"| Generators
    DomainErrors -.->|"Emits Error Factories"| Core
    EFCore --> Core
    EFCore --> Maybe
    Polly --> Core
    MassTransit --> Core
    Dapr --> Core
    Grpc --> Core
    Testing --> Core
    TestingXUnit --> Testing
    TestingNUnit --> Testing
    FluentVal --> Core
    MediatR --> Core
```

---

## 9. Ecosystem Extensions Architecture

### 9.1 Entity Framework Core Adapter (`EricksonLopez.Result.EntityFrameworkCore`)
Provides exception-safe persistence pipeline operations mapping EF Core concurrency conflicts and transient timeouts into domain `Result<T>` values (ADR-023):
- `SaveChangesAsyncToResult`: Traps `DbUpdateConcurrencyException` -> `Error.Conflict`, `DbUpdateException` -> `Error.Failure`, `TimeoutException` -> `Error.Unavailable(Transient)`. Preserves cooperative `OperationCanceledException`.
- Query extensions on `IQueryable<T>` (`FirstOrDefaultToResultAsync`, `SingleOrDefaultToResultAsync`, `ToListToResultAsync`) return clean result envelopes without throwing on missing records.

```mermaid
flowchart LR
    EFQuery["IQueryable Operation"] --> Exec{"Execute"}
    Exec -- "Row Found" --> Success["Result.Success(Entity)"]
    Exec -- "Missing" --> NotFound["Result.Failure(NotFoundError)"]
    Exec -- "Concurrency Conflict" --> Conflict["Result.Failure(ConflictError)"]
    Exec -- "Timeout" --> Timeout["Result.Failure(UnavailableError)"]
```

### 9.2 Polly v8 Resilience Pipeline (`EricksonLopez.Result.Polly`)
Integrates directly with Polly v8's zero-allocation `ResiliencePipeline` architecture (ADR-024):
- Exception-free retry & circuit-breaker evaluation (`AddResultRetry`, `AddResultCircuitBreaker`): Evaluates `result.IsFailure && (result.Error.IsRetryable || result.Error.Retryability == ErrorRetryability.Transient)`. Permanent errors abort immediately without retry delays.
- `TState` overloads on `ExecuteResult` and `ExecuteResultAsync` eliminate delegate closure allocations in high-throughput network calls.

### 9.3 MassTransit Distributed Message Faults (`EricksonLopez.Result.MassTransit`)
Coordinates asynchronous messaging boundaries and event-driven architectures (ADR-025):
- `ResultFault`: Immutable, transport-safe contract preserving `Code`, `Description`, `Type`, `Severity`, `Retryability`, `CorrelationId`, `TraceId`, and `Metadata` across broker networks.
- `ResultConsumeFilter<TMessage>` and `ResultConsumer<TMessage>`: Intercepts `IResultOutcome` payloads, publishes `ResultFault` on permanent failures, throws `ResultTransientFaultException` on transient failures, and redacts unhandled exception details by default.

### 9.4 Dapr Distributed State & Pub/Sub Integration (`EricksonLopez.Result.Dapr`)
Integrates with Dapr distributed application runtime sidecars (ADR-026):
- **State Management**: `GetStateWithResultAsync`, `GetStateAndETagWithResultAsync`, `SaveStateWithResultAsync`, and `DeleteStateWithResultAsync` map ETag concurrency conflicts directly to `Error.Conflict`, missing keys to `Error.NotFound` (via ETag presence check), and sidecar connectivity failures to `Error.Unavailable(Transient)`.
- **Pub/Sub Subscriptions**: `ToDaprTopicResult()` translates domain `Result` outcomes into Dapr callback HTTP responses: `200 OK` on success (ACK), `200 OK` with `{"status":"DROP"}` on permanent failures (`DaprErrorResponse`), and `503 Service Unavailable` on transient errors (RETRY).

```mermaid
flowchart LR
    DaprEvt["TopicEvent Event"] --> Handle{"Process Handler"}
    Handle -- "Success" --> TS["HTTP 200 OK (ACK)"]
    Handle -- "Transient Failure" --> TR["HTTP 503 (RETRY)"]
    Handle -- "Permanent Failure" --> TD["HTTP 200 DROP Payload"]
```

### 9.5 gRPC Server Interceptor & Status Code Mapping (`EricksonLopez.Result.Grpc`)
Bridges gRPC RPC boundaries and HTTP/2 protocols (ADR-027):
- **Server Interceptor**: `ResultServerInterceptor` intercepts unary RPC service methods, translating domain `ErrorType` failures into canonical gRPC `StatusCode` values with percent-encoded (`%u%`) metadata trailers (`error-code`, `error-type`, `error-severity`). Exception details and custom metadata are sanitized by default.
- **Client Extensions**: `ToResultAsync()` unpacks client-side `RpcException` responses back into strongly-typed `Result<T>` envelopes.

```mermaid
flowchart LR
    DomainErr["Domain Error"] --> Interceptor["ResultServerInterceptor"]
    Interceptor --> MapStatus{"Map ErrorType"}
    MapStatus --> V["Validation -> InvalidArgument"]
    MapStatus --> NF["NotFound -> NotFound"]
    MapStatus --> C["Conflict -> AlreadyExists"]
    MapStatus --> U["Unauthorized -> Unauthenticated"]
    MapStatus --> F["Forbidden -> PermissionDenied"]
    MapStatus --> S["Unavailable -> Unavailable"]
    MapStatus --> E["Failure/Unexpected -> Internal"]
    V --> RpcEx["RpcException + Trailers"]
    NF --> RpcEx
    C --> RpcEx
    U --> RpcEx
    F --> RpcEx
    S --> RpcEx
    E --> RpcEx
```

---

## 10. Roslyn Analyzers & Source Generators Architecture

The repository includes compiler tooling projects targeting `netstandard2.0`:

### `EricksonLopez.Result.Analyzers`

Bundled directly into `EricksonLopez.Result` (`OutputItemType="Analyzer"`).

| Diagnostic ID | Category | Severity | Description | Code Fix Available |
|---|---|---|---|---|
| `RESULT001` | Performance | Warning | Large value type (>32 bytes) used as `Result<T>` — excessive copying overhead. | No |
| `RESULT003` | Usage | **Error** | `ErrorBuilder.With*()` return value discarded — mutated struct copy is lost. | `ErrorBuilderDiscardedReturnCodeFix` |
| `RESULT004` | Performance | Warning | Lambda expression captures local variables in Result pipeline (closure allocation). | `ClosureCaptureCodeFix` |
| `RESULT005` | Performance | Warning | `Error.WithMetadata()` / `ErrorBuilder.WithMetadata()` chained consecutively 3+ times. | No |
| `RESULT006` | Performance | Warning | `ErrorBuilder.WithInnerError()` chained consecutively 2+ times without batching. | No |
| `RESULT007` | Reliability | Warning | `HashSet<Error>`, `Distinct()`, `GroupBy()`, or `ToHashSet()` used on `Error` without `ErrorEqualityComparer.Strict`. | `HashSetErrorEqualityCodeFix` |
| `RESULT008` | Usage | Warning | Endpoint returning `Result<T>` uses `AddResultEndpointFilter()` without `.Produces<T>()`. | No |
| `RESULT009` | Security | Warning | `IncludeDescription = true` set without environment guard — potential information disclosure. | No |
| `RESULT010` | Security | Warning | `ResultExceptionBehavior` custom error factory exposes raw `Exception.Message` / `StackTrace`. | No |
| `RESULT012` | Usage | Warning | Method returning `default(Result)` or `default(Result<T>)` — uninitialized state bug. | `DefaultResultReturnCodeFix` |
| `RESULT013` | Usage | Warning | Avoid implicit bool conversion of `Result` in condition contexts. | `BoolOperatorUsageCodeFix` |
| `RESULT014` | Reliability | Warning | Uninitialized `default(Result)` evaluated in boolean condition. | No |
| `RESULT_OTEL_001` | Observability | Info | `TraceOutcome()` called without `ResultMetrics` registered. | No |

### `EricksonLopez.Result.Serialization.Generators`

Incremental Roslyn Source Generator (`ResultJsonConverterGenerator`) bundled inside `EricksonLopez.Result.Serialization`:
- Emits `AddResultConverters(this JsonSerializerOptions)` and `Add<ContextName>ResultConverters(this JsonSerializerOptions)` for partial `JsonSerializerContext` types declaring `[JsonSerializable(typeof(Result<T>))]`.
- Emits diagnostic `RESULT_GEN_001` (Warning) when `[JsonSerializable(typeof(Result))]` is applied to non-generic `Result`.

### `EricksonLopez.Result.DomainErrors.Generators`

Incremental Roslyn Source Generator (`DomainErrorsGenerator`) monitoring `*.errors.json` / `*.domainerrors.json` `AdditionalFiles` (ADR-022):
- Emits compile-time `public static partial class` definitions with strongly-typed error factory methods (`RESULT_DOM_001`..`RESULT_DOM_004` warnings).
- Runs as a `netstandard2.0` compile-time Roslyn generator (`IsAotCompatible=false`) whose emitted C# error factories are 100% Native AOT compatible with zero runtime reflection overhead.

---

## 11. Core Contract Class Diagram

```mermaid
classDiagram
    class Result {
        <<readonly struct>>
        +bool IsSuccess
        +bool IsFailure
        +bool IsUninitialized
        +Error Error
        +Success()$ Result
        +Failure(Error error)$ Result
        +Combine(Result[] results)$ Result
        +Match~TOut~(Func onSuccess, Func onFailure) TOut
    }

    class Result~TValue~ {
        <<readonly struct>>
        +bool IsSuccess
        +bool IsFailure
        +bool IsUninitialized
        +TValue Value
        +Error Error
        +Success(TValue value)$ Result~TValue~
        +Failure(Error error)$ Result~TValue~
        +Map~TNext~(Func mapper) Result~TNext~
        +Bind~TNext~(Func bind) Result~TNext~
        +Tap(Action action) Result~TValue~
    }

    class Error {
        <<sealed class>>
        +string Code
        +string Description
        +ErrorType Type
        +ErrorSeverity Severity
        +ErrorRetryability Retryability
        +Validation(string code, string desc)$ Error
        +NotFound(string code, string desc)$ Error
        +Conflict(string code, string desc)$ Error
        +Failure(string code, string desc)$ Error
    }

    class ErrorType {
        <<enumeration>>
        Failure
        Validation
        NotFound
        Conflict
        Unauthorized
        Forbidden
        Unavailable
        Unexpected
        Domain
        Infrastructure
        Custom
    }

    class Maybe~T~ {
        <<readonly struct>>
        +bool HasValue
        +bool HasNoValue
        +T Value
        +Some(T value)$ Maybe~T~
        +None()$ Maybe~T~
    }

    Result --> Error : "encapsulates on failure"
    Result~TValue~ --> Error : "encapsulates on failure"
    Error --> ErrorType : "categorized by"
```

---

## 12. Invariants & Scope Boundaries (`WHAT / WHY / WHEN / TRADE-OFFS`)

- **WHAT (Formal Contract)**: `Result` and `Result<TValue>` are `readonly struct` value types with a 3-state discriminant (`Uninitialized = 0`, `Success = 1`, `Failure = 2`) that make expected failures explicit in method signatures while guarding against `default(Result)` misuse.
- **WHY (Architectural Motivation)**: Eliminates stack-trace capture and GC heap allocations caused by control-flow exceptions, removes primitive-obsession flags (`bool`/`null`), and avoids lambda closure allocations via `TState` overloads.
- **WHEN (Adoption & Non-Goals)**: Use for expected domain, validation, authorization, and integration failures across Domain, Application, and Edge adapters. Do **not** use `Result` to swallow fatal runtime corruption (`OutOfMemoryException`, `StackOverflowException`) or cooperative `OperationCanceledException` cancellation; use `Maybe<T>` (`EricksonLopez.Result.Maybe`) when absence is normal rather than an error.
- **TRADE-OFFS & Native AOT Boundaries**: Success envelopes allocate `0 B` on the heap, whereas failures allocate an immutable `Error` instance (or reuse cached `Error.Sentinel(...)` constants). Across the 20-package family, **12 runtime packages** (`Result`, `Generic`, `Maybe`, `AspNetCore`, `OpenApi`, `OpenTelemetry`, `Serialization`, `FluentValidation`, `Polly`, `Dapr`, `Grpc`, `Testing`) set `<IsAotCompatible>true</IsAotCompatible>` and `<EnableTrimAnalyzer>true</EnableTrimAnalyzer>`, **3 compiler tooling packages** (`Analyzers`, `Serialization.Generators`, `DomainErrors.Generators`) target `netstandard2.0` (`NotApplicable`), and **5 integration/test-adapter packages** (`EntityFrameworkCore`, `MassTransit`, `MediatR`, `Testing.XUnit`, `Testing.NUnit`) declare `<IsAotCompatible>false</IsAotCompatible>` (`EX-AOT-PARTIAL`) because upstream dependencies rely on dynamic reflection.

---

## 13. Known Limitations & Mitigations

### 1. `ResultEndpointFilter` Boxing & OpenAPI Type Metadata
When using `ResultEndpointFilter`, the filter receives `IResultOutcome`, which boxes the struct result on each request and emits `Ok<object?>` internally.
- **Mitigation for OpenAPI:** Call `.ProducesResult<T>()` on the endpoint builder.
- **Mitigation for Zero-Allocation:** Call `.ToHttpResult()` directly inside the endpoint handler.

### 2. Metadata Serialization Lossiness
`Error.Metadata` serializes numeric primitives into native JSON numbers. Deserialization restores numbers as `long` or `double`.
- **Mitigation:** Use typed DTO objects or `ErrorEqualityComparer.Default` for semantic equivalence rather than strict type-identity assertions after JSON round-tripping.
