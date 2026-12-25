# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [4.0.0] - 2026-12-25
### Breaking Changes
- **BC-020: Eager Fail-Fast Null Delegate Validation on `Result` and `Result<TValue>` Combinators**
  - **Component**: `Result` and `Result<TValue>` combinators (`Map`, `Bind`, `Match`, `TapOnSuccess`, `TapOnFailure`, `OrElse`, `Ensure`, `Recover`, `Inspect`) (`src/EricksonLopez.Result/ResultOfT.cs:135-660`)
  - **Previous State**: Null delegates passed to `Result` and `Result<TValue>` combinators were not uniformly validated at method entry on failed or short-circuited branches, deferring `NullReferenceException` until branch execution.
  - **Current State**: All `Result` and `Result<TValue>` combinators invoke `ArgumentNullException.ThrowIfNull(...)` eagerly before evaluating outcome state.
  - **Impact**: Callers passing `null` delegates on failure paths that previously relied on lazy short-circuiting now throw `ArgumentNullException` immediately at runtime.
  - **Migration**: Always pass non-null delegate arguments to combinators regardless of the input `Result` outcome.
    ```csharp
    using EricksonLopez.Result;

    // Before: Null delegate was ignored on failure path
    Result<int> failed = Result.Failure<int>(Error.Validation("E01", "Invalid"));
    Result<string> res = failed.Map<string>(null!); // Throws ArgumentNullException in 4.0.0

    // After: Always supply non-null delegates
    Result<string> res = failed.Map(static x => x.ToString());
    ```

- **BC-021: Bounded Recursion Depth and Iterative Traversal in `Error.Equals` and `Error.StrictEquals`**
  - **Component**: `Error.MaxRecursionDepth` (`32`), `Error.Equals(Error?)`, and `Error.StrictEquals(Error?)` (`src/EricksonLopez.Result/Error.cs:926-1135`)
  - **Previous State**: Deeply nested `Error.InnerErrors` chains traversed recursively without a stack-safety boundary, risking `StackOverflowException` on adversarial graphs.
  - **Current State**: `Error.Equals` and `Error.StrictEquals` bound recursive traversal at `MaxRecursionDepth = 32` and switch to explicit heap-allocated iterative traversal (`EqualsIterative` and `StrictEqualsIterative`) beyond depth 32, while `Error.GetHashCode()` caps constituent `InnerErrors` hashing at depth 32.
  - **Impact**: Deep composite error hierarchies exceeding 32 levels now complete structural and semantic equality checks deterministically without stack overflow, and hash codes beyond depth 32 reflect the bounded prefix.
  - **Migration**: No code change is required for standard hierarchies; treat equality across arbitrarily deep `InnerErrors` chains as deterministic and non-overflowing.
    ```csharp
    using EricksonLopez.Result;

    // Before: Deep InnerErrors chains (> 32) risked StackOverflowException during Equals/StrictEquals
    bool equal = deepErrorA.Equals(deepErrorB);

    // After: Bounded recursion at depth 32 switches to iterative traversal safely
    bool equal = deepErrorA.Equals(deepErrorB);
    ```

- **BC-022: New `RESULT014` Warning on Potentially Uninitialized `Result` in Boolean Conditions**
  - **Component**: `DefaultResultBooleanConditionAnalyzer` (`RESULT014`) (`src/EricksonLopez.Result.Analyzers/DefaultResultBooleanConditionAnalyzer.cs:21-38`)
  - **Previous State**: Evaluating `default(Result)`, `new Result()`, or an uninitialized `Result` local or private field in a boolean condition (`if (result)`, `while`, `?:`) compiled without a dedicated `RESULT014` diagnostic.
  - **Current State**: Emits `RESULT014` at `DiagnosticSeverity.Warning` (enabled by default) whenever a potentially uninitialized `Result` is evaluated in a boolean condition.
  - **Impact**: Projects with `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>` fail compilation with build error `RESULT014` when uninitialized `Result` expressions appear in boolean conditions.
  - **Migration**: Initialize every `Result` with `Result.Success()` or `Result.Failure(...)` before conditional evaluation and inspect `.IsSuccess`, `.IsFailure`, or `.IsUninitialized` explicitly.
    ```csharp
    using EricksonLopez.Result;

    // Before: Uninitialized local evaluated in conditional expression (triggers RESULT014)
    Result result = default;
    if (result) { /* ... */ }

    // After: Initialize explicitly and inspect explicit state properties
    Result result = Result.Success();
    if (result.IsSuccess) { /* ... */ }
    ```

- **BC-023: Enriched `ToString()` Diagnostic Output on `Error`, `Result`, and `Result<TValue>`**
  - **Component**: `Error.ToString()`, `Error.ToDetailedString(bool)`, `Result.ToString()`, and `Result<TValue>.ToString()` (`src/EricksonLopez.Result/Error.cs:1188-1200`)
  - **Previous State**: `Error.ToString()` emitted only `[Type] Code: Description` without diagnostic correlation fields, metadata, or inner errors.
  - **Current State**: `Error.ToString()` emits enriched single-line diagnostic output including `TraceId`, `CorrelationId`, redacted `Metadata`, and `InnerErrors` (with `ToDetailedString(includeMetadata: false)` available for compact output).
  - **Impact**: Log parsers or tests asserting exact string equality against legacy `Error.ToString()` or `Result.ToString()` output formats fail at runtime.
  - **Migration**: Assert structured properties (`error.Code`, `error.Description`, `error.Metadata`) or call `error.ToDetailedString(includeMetadata: false)` instead of matching exact `ToString()` formatting.
    ```csharp
    using EricksonLopez.Result;

    // Before: Asserted legacy minimal ToString() format when correlation fields are present
    Error error = Error.Validation("Code", "Description").WithCorrelationId("corr-1");
    string text = error.ToString(); // Previously omitted CorrelationId

    // After: Inspect structured contract properties directly
    string code = error.Code;
    string description = error.Description;
    string? correlationId = error.CorrelationId;
    ```

- **BC-024: Strict Truncated Stream and Uninitialized State Validation in JSON Converters**
  - **Component**: `ErrorJsonConverter`, `ResultJsonConverter`, and `ResultOfTJsonConverter<T>` (`src/EricksonLopez.Result.Serialization/ErrorJsonConverter.cs:52-115`)
  - **Previous State**: Truncated JSON streams, malformed uninitialized payloads (`{"isSuccess": false, "isFailure": false}`), and `{"isUninitialized": true}` states could deserialize silently as `default` or incomplete objects.
  - **Current State**: `ErrorJsonConverter`, `ResultJsonConverter`, and `ResultOfTJsonConverter<T>` reject truncated streams, `{"isUninitialized": true}`, and malformed uninitialized states with `JsonException`.
  - **Impact**: Deserializing truncated payloads or serialized uninitialized `Result` envelopes throws `JsonException` deterministically at runtime.
  - **Migration**: Ensure JSON producers never serialize uninitialized `Result` instances and always transmit complete, well-formed JSON payloads.
    ```csharp
    using System.Text.Json;
    using EricksonLopez.Result;
    using EricksonLopez.Result.Serialization;

    // Before: Uninitialized or truncated JSON deserialized silently to default(Result)
    Result invalid = JsonSerializer.Deserialize<Result>(
        "{\"isSuccess\":false,\"isFailure\":false}",
        ResultJsonSerializerContext.Default.Options);

    // After: Supply valid initialized Result JSON envelopes
    Result valid = JsonSerializer.Deserialize<Result>(
        "{\"isSuccess\":true,\"isFailure\":false}",
        ResultJsonSerializerContext.Default.Options);
    ```

- **BC-025: `Error.GetHashCode()` and Structural Equality Incorporate `InnerErrors`**
  - **Component**: `Error.Equals(Error?)` and `Error.GetHashCode()` (`src/EricksonLopez.Result/Error.cs:955-1075`)
  - **Previous State**: `Error.Equals` and `Error.GetHashCode()` ignored `InnerErrors`, causing composite errors with identical top-level `Code` and `Description` but distinct child errors to compare equal and collide in `HashSet<Error>` and `Dictionary<Error, T>`.
  - **Current State**: `Error.Equals` and `Error.GetHashCode()` incorporate constituent `InnerErrors` (bounded to depth 32 for hashing and iterative beyond depth 32 for equality).
  - **Impact**: Composite errors with different `InnerErrors` no longer compare equal or deduplicate in hash-based collections.
  - **Migration**: Expect composite errors created by `Result.Combine` or `ErrorBuilder.WithInnerErrors` to differentiate by their child errors, or compare `.Code` directly when only the root code matters.
    ```csharp
    using EricksonLopez.Result;

    // Before: Composite errors with different InnerErrors compared equal
    Error errWithChildA = Error.Validation("Composite", "Failed").WithInnerError(Error.Validation("A", "Child A"));
    Error errWithChildB = Error.Validation("Composite", "Failed").WithInnerError(Error.Validation("B", "Child B"));
    bool same = errWithChildA.Equals(errWithChildB); // Previously true

    // After: Composite errors with distinct InnerErrors are unequal; compare .Code if only root matters
    bool sameRootCode = errWithChildA.Code == errWithChildB.Code;
    ```

- **BC-026: Added `TryGetRawValue<T>` to `IResultOutcome` for Zero-Boxing Value Extraction**
  - **Component**: `IResultOutcome.TryGetRawValue<T>([MaybeNullWhen(false)] out T value)` (`src/EricksonLopez.Result/IResultOutcome.cs:42-62`)
  - **Previous State**: `IResultOutcome` exposed only `object? RawValue`, forcing value-type `Result<TValue>` payloads to box on extraction through the interface.
  - **Current State**: Added `bool TryGetRawValue<T>([MaybeNullWhen(false)] out T value)` with a default interface implementation on `IResultOutcome` and a zero-boxing override on `Result<TValue>`.
  - **Impact**: Custom `IResultOutcome` implementations or reflection consumers inspecting `IResultOutcome` members observe the new interface method and should recompile against `4.0.0`.
  - **Migration**: Replace `(T?)outcome.RawValue` casts with `outcome.TryGetRawValue<T>(out var value)` to eliminate value-type boxing.
    ```csharp
    using EricksonLopez.Result;

    // Before: Boxed value types via IResultOutcome.RawValue
    IResultOutcome outcome = Result.Success(42);
    if (outcome.IsSuccess && outcome.RawValue is int id) { /* ... */ }

    // After: Zero-boxing extraction via TryGetRawValue<T>
    if (outcome.TryGetRawValue<int>(out int id)) { /* ... */ }
    ```

- **BC-027: Consolidated All 17 Runtime and Testing Packages Exclusively onto `.NET 10.0 LTS` (`net10.0`), Dropping `net8.0` and `net9.0`**
  - **Component**: All 17 runtime and testing `.csproj` packages (`src/EricksonLopez.Result/EricksonLopez.Result.csproj:4`)
  - **Previous State**: All 17 runtime and testing packages in `v3.0.0` multi-targeted `net8.0;net9.0;net10.0`.
  - **Current State**: All 17 runtime and testing packages target `<TargetFramework>net10.0</TargetFramework>` exclusively (while the 3 Roslyn analyzer and source generator packages retain `netstandard2.0`).
  - **Impact**: Downstream projects targeting `net8.0` or `net9.0` fail NuGet restore (`NU1202`) when upgrading to `4.0.0`.
  - **Migration**: Upgrade consuming applications and libraries to target `net10.0` on .NET SDK `10.0.100+`.
    ```xml
    <!-- Before (v3.0.0 consumer project) -->
    <TargetFramework>net8.0</TargetFramework>

    <!-- After (v4.0.0 consumer project) -->
    <TargetFramework>net10.0</TargetFramework>
    ```

- **BC-028: Removed `ResultMetricsVersionGenerator` and Generated `ResultMetricsVersionConstants`**
  - **Component**: `EricksonLopez.Result.Serialization.Generators` (`src/EricksonLopez.Result.OpenTelemetry/ResultMetrics.cs:37`)
  - **Previous State**: `EricksonLopez.Result.Serialization.Generators` shipped `ResultMetricsVersionGenerator`, emitting `ResultMetricsVersionConstants.Version` at compile time.
  - **Current State**: `ResultMetricsVersionGenerator` was removed; `ResultMetrics.AssemblyVersion` in `EricksonLopez.Result.OpenTelemetry` is now a build-time constant (`"4.0.0"`).
  - **Impact**: Consumer code referencing the generated `ResultMetricsVersionConstants` type fails compilation with `CS0103`.
  - **Migration**: Remove references to `ResultMetricsVersionConstants` and supply your own application assembly informational version or rely on `ResultMetrics` defaults.
    ```csharp
    using System.Reflection;

    // Before: Relied on generator-emitted ResultMetricsVersionConstants
    // string ver = ResultMetricsVersionConstants.Version;

    // After: Read informational version from entry assembly metadata
    string ver = typeof(Program).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "4.0.0";
    ```

- **BC-029: Bundled Roslyn Analyzers and Serialization Generators Inside Runtime NuGet Packages**
  - **Component**: `EricksonLopez.Result` (`analyzers/dotnet/cs/EricksonLopez.Result.Analyzers.dll`) and `EricksonLopez.Result.Serialization` (`analyzers/dotnet/cs/EricksonLopez.Result.Serialization.Generators.dll`) (`src/EricksonLopez.Result/EricksonLopez.Result.csproj:59-64`)
  - **Previous State**: In `v3.0.0`, neither `EricksonLopez.Result` nor `EricksonLopez.Result.Serialization` bundled `analyzers/dotnet/cs/*.dll` payloads inside the runtime `.nupkg`.
  - **Current State**: `EricksonLopez.Result` bundles `EricksonLopez.Result.Analyzers.dll` and `EricksonLopez.Result.Serialization` bundles `EricksonLopez.Result.Serialization.Generators.dll` under `analyzers/dotnet/cs/`.
  - **Impact**: Consuming projects with `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>` now automatically execute `RESULT001`–`RESULT014` and `RESULT_GEN_001` during compilation and fail on pre-existing violations.
  - **Migration**: Fix flagged Result anti-patterns (`RESULT001`–`RESULT014`) or configure rule severity in `.editorconfig` if an opt-out is explicitly justified.
    ```csharp
    using EricksonLopez.Result;

    // Before: Implicit bool conversion compiled silently without standalone Analyzers package
    Result outcome = Result.Success();
    if (outcome) { /* Triggers RESULT013 in 4.0.0 */ }

    // After: Use explicit outcome properties
    if (outcome.IsSuccess) { /* Clean compilation */ }
    ```

- **BC-030: Enabled `RESULT_DOM_001`–`RESULT_DOM_004` Compiler Warnings in `DomainErrorsGenerator`**
  - **Component**: `DomainErrorsGenerator` (`RESULT_DOM_001`, `RESULT_DOM_002`, `RESULT_DOM_003`, `RESULT_DOM_004`) (`src/EricksonLopez.Result.DomainErrors.Generators/DomainErrorsGenerator.cs:31-76`)
  - **Previous State**: Invalid identifiers (`RESULT_DOM_001`), duplicate error signatures (`RESULT_DOM_002`), malformed JSON (`RESULT_DOM_003`), and unrecognized `type`/`severity`/`retryability` values (`RESULT_DOM_004`) in `*.errors.json` were silently skipped or fell back without compiler warnings.
  - **Current State**: `DomainErrorsGenerator` reports `RESULT_DOM_001` through `RESULT_DOM_004` at `DiagnosticSeverity.Warning` (`isEnabledByDefault: true`).
  - **Impact**: Projects with `*.errors.json` files and `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>` fail compilation on invalid identifiers, duplicates, malformed JSON, or unrecognized enum names.
  - **Migration**: Fix malformed `*.errors.json` definitions to use valid C# identifiers, unique signatures, and recognized `ErrorType`/`ErrorSeverity`/`ErrorRetryability` names.
    ```json
    // Before: Unrecognized type value silently fell back in v3.0.0 (triggers RESULT_DOM_004)
    { "name": "InvalidOrder", "code": "Order.Invalid", "description": "Invalid", "type": "BadInput" }

    // After: Use valid ErrorType classification
    { "name": "InvalidOrder", "code": "Order.Invalid", "description": "Invalid", "type": "Validation" }
    ```

- **BC-031: Changed `ResultEndpointRouteBuilderExtensions.ProducesResult<T>` Extension Receiver from `RouteHandlerBuilder` to `IEndpointConventionBuilder`**
  - **Component**: `ResultEndpointRouteBuilderExtensions.ProducesResult<T>` (`src/EricksonLopez.Result.AspNetCore/ResultEndpointRouteBuilderExtensions.cs:92-151`)
  - **Previous State**: `ProducesResult<T>(this RouteHandlerBuilder builder, int statusCode = 200)` was an extension method directly on `RouteHandlerBuilder` returning `RouteHandlerBuilder`.
  - **Current State**: `ProducesResult<T>(RouteHandlerBuilder builder, ...)` is no longer an extension method; extension methods now target `this RouteGroupBuilder` and `this IEndpointConventionBuilder` (returning `IEndpointConventionBuilder`) to avoid `CS0121` ambiguity with `EricksonLopez.Result.OpenApi`.
  - **Impact**: Fluent endpoint chains calling `RouteHandlerBuilder`-specific extensions after `.ProducesResult<T>()` fail compilation with `CS1061`, and binary callers bound to the old extension signature must recompile.
  - **Migration**: Chain `RouteHandlerBuilder`-specific calls (such as `.AddResultEndpointFilter()`) before `.ProducesResult<T>()`, or import `EricksonLopez.Result.OpenApi` for `RouteHandlerBuilder` OpenAPI metadata.
    ```csharp
    using EricksonLopez.Result;
    using EricksonLopez.Result.AspNetCore;
    using Microsoft.AspNetCore.Builder;

    // Before: Chained RouteHandlerBuilder-only method after ProducesResult<T>()
    app.MapGet("/orders", () => Result.Success("ok"))
        .ProducesResult<string>()
        .AddResultEndpointFilter();

    // After: Apply RouteHandlerBuilder extensions before IEndpointConventionBuilder extensions
    app.MapGet("/orders", () => Result.Success("ok"))
        .AddResultEndpointFilter()
        .ProducesResult<string>();
    ```

- **BC-032: Changed `ResultHttpOptions.IncludeMetadata` Default to `false`**
  - **Component**: `ResultHttpOptions.IncludeMetadata` (`src/EricksonLopez.Result.AspNetCore/ResultHttpOptions.cs:138-268`)
  - **Previous State**: All non-sensitive `Error.Metadata` entries were emitted in RFC 9457 `ProblemDetails` extensions by default.
  - **Current State**: `ResultHttpOptions.IncludeMetadata` defaults to `false`; metadata entries are omitted from `ProblemDetails` unless `IncludeMetadata = true` is set or specific keys are allowlisted via `ConfigureAllowedMetadataKey(...)`.
  - **Impact**: HTTP API clients or integration tests reading custom `Error.Metadata` properties from `ProblemDetails.Extensions` no longer receive them by default.
  - **Migration**: Allowlist specific safe metadata keys with `ConfigureAllowedMetadataKey(...)` or opt in explicitly during startup.
    ```csharp
    using EricksonLopez.Result.AspNetCore;
    using Microsoft.Extensions.DependencyInjection;

    // Before: Metadata emitted into ProblemDetails automatically
    builder.Services.AddResultHttpOptions();

    // After: Explicitly allowlist safe metadata keys
    builder.Services.AddResultHttpOptions(static options =>
        options.ConfigureAllowedMetadataKey("correlationSource"));
    ```

- **BC-033: `ResultExceptionBehavior` (MediatR) Redacts Unhandled Exception Messages and Type Names by Default**
  - **Component**: `ResultExceptionBehavior<TRequest, TResponse>` (`src/EricksonLopez.Result.MediatR/ResultExceptionBehavior.cs:96-143`)
  - **Previous State**: When no custom `errorFactory` was supplied, `ResultExceptionBehavior` emitted `Error.Unexpected($"Handler.{ex.GetType().Name}", ex.Message)`.
  - **Current State**: When `errorFactory` is `null`, `ResultExceptionBehavior` emits `Error.Unexpected("Handler.UnexpectedException", "An unexpected handler error occurred.")`, redacting internal exception type names and `ex.Message`.
  - **Impact**: Callers or tests asserting exception-derived error codes (`"Handler.SqlException"`) or `ex.Message` in `Error.Description` fail at runtime.
  - **Migration**: Supply an explicit sanitized `errorFactory` delegate only for controlled non-sensitive exception mapping.
    ```csharp
    using System;
    using EricksonLopez.Result;
    using EricksonLopez.Result.MediatR;

    // Before: Relied on default behavior exposing ex.GetType().Name and ex.Message
    var behavior = new ResultExceptionBehavior<MyCommand, Result>();

    // After: Supply explicit sanitized factory if custom error classification is required
    var behavior = new ResultExceptionBehavior<MyCommand, Result>(
        static ex => ex is TimeoutException
            ? Error.Unavailable("Handler.Timeout", "The downstream operation timed out.")
            : Error.Unexpected("Handler.UnexpectedException", "An unexpected handler error occurred."));
    ```

- **BC-034: `ResultServerInterceptor` (gRPC) Defaults to Redacted Exceptions/Metadata and `GrpcErrorMapper` Percent-Encodes Non-ASCII Trailers**
  - **Component**: `ResultServerInterceptor` and `GrpcErrorMapper.ToRpcException` (`src/EricksonLopez.Result.Grpc/ResultServerInterceptor.cs:27-44`)
  - **Previous State**: `ResultServerInterceptor` exposed `ex.Message` on unhandled faults and `GrpcErrorMapper.ToRpcException(Error)` emitted all valid ASCII metadata keys and raw `error.Description` in trailers.
  - **Current State**: `ResultServerInterceptor()` defaults to `includeExceptionDetails: false, includeMetadata: false` (redacting exception messages and metadata), and `GrpcErrorMapper` strips `-bin` keys, filters sensitive metadata keys, and encodes non-ASCII trailer values with `%u%` prefixing.
  - **Impact**: gRPC clients reading raw exception messages, non-ASCII trailer strings without `GrpcErrorMapper.ToResult`, or unallowlisted metadata trailers fail or observe redacted values.
  - **Migration**: Use `GrpcErrorMapper.ToResult(rpcException)` on clients to decode `%u%` trailers, or pass explicit opt-in flags in trusted internal services.
    ```csharp
    using EricksonLopez.Result.Grpc;

    // Before: Parameterless constructor exposed raw exception details and metadata
    var interceptor = new ResultServerInterceptor();

    // After: Opt in explicitly only within trusted internal service boundaries
    var interceptor = new ResultServerInterceptor(includeExceptionDetails: true, includeMetadata: true);
    ```

- **BC-035: `ResultConsumeFilter<TMessage>` (MassTransit) Enforces `IResultOutcome` Dispatch, Uninitialized Guard, and Exception Redaction**
  - **Component**: `ResultConsumeFilter<TMessage>` (`src/EricksonLopez.Result.MassTransit/ResultConsumeFilter.cs:45-134`)
  - **Previous State**: `ResultConsumeFilter` only intercepted thrown exceptions using `Error.Failure("Consumer.Fault", ex.Message)` and ignored `IResultOutcome` payloads attached to `ConsumeContext`.
  - **Current State**: `ResultConsumeFilter` inspects `IResultOutcome` payloads, throws `InvalidOperationException` on `IsUninitialized`, throws `ResultTransientFaultException` on transient errors, publishes `ResultFault` on permanent failures, and defaults unhandled exception `onFault` callbacks to `Error.Unexpected("Consumer.Fault", "An unhandled exception occurred while consuming the message.")` (`includeExceptionDetails: false`).
  - **Impact**: Consumers returning transient or permanent `Result` failures now trigger MassTransit retries (`ResultTransientFaultException`) or publish `ResultFault`, and exception `onFault` callbacks receive sanitized descriptions.
  - **Migration**: Configure retry filters to handle `ResultTransientFaultException` and pass `includeExceptionDetails: true` explicitly only when trusted fault callbacks require raw exception text.
    ```csharp
    using EricksonLopez.Result.MassTransit;
    using MassTransit;

    // Before: Raw ex.Message passed to onFault with ErrorType.Failure
    var filter = new ResultConsumeFilter<OrderSubmitted>((ctx, err) => LogAsync(err.Description));

    // After: Opt in explicitly when raw exception details are required in internal fault handlers
    var filter = new ResultConsumeFilter<OrderSubmitted>((ctx, err) => LogAsync(err.Description), includeExceptionDetails: true);
    ```

- **BC-036: `DaprResultPubSubExtensions.ToDaprTopicResult` Returns HTTP `200 OK` (`DROP`) Instead of `422` and `GetStateWithResultAsync<T>` Validates State ETag**
  - **Component**: `DaprResultPubSubExtensions.ToDaprTopicResult` and `DaprResultStateExtensions.GetStateWithResultAsync<T>` (`src/EricksonLopez.Result.Dapr/DaprResultPubSubExtensions.cs:25-115`)
  - **Previous State**: `ToDaprTopicResult` returned HTTP `422 Unprocessable Entity` for permanent failures, emitted `Error.Description` unconditionally, ignored `IsUninitialized`, and `GetStateWithResultAsync<T>` treated `default(T)` value-type misses with empty ETag as `Result.Success(default(T))`.
  - **Current State**: `ToDaprTopicResult` returns HTTP `200 OK` (`{"status":"DROP"}`) for permanent failures per Dapr Pub/Sub spec, omits `Error.Description` unless `includeDescription: true`, and throws `InvalidOperationException` on `IsUninitialized`; `GetStateWithResultAsync<T>` returns `Dapr.StateNotFound` failure when `etag` is empty and value equals `default(T)`.
  - **Impact**: Dapr Pub/Sub callers or tests asserting HTTP `422` or relying on `default(T)` success on missing state keys fail at runtime.
  - **Migration**: Assert HTTP `200 OK` with `status == "DROP"` on permanent Pub/Sub failures and handle `Dapr.StateNotFound` for missing value-type state entries.
    ```csharp
    using EricksonLopez.Result;
    using EricksonLopez.Result.Dapr;
    using Microsoft.AspNetCore.Http;

    // Before: Permanent failure returned 422 UnprocessableEntity with full Error.Description
    Result failure = Result.Failure(Error.Validation("Order.Invalid", "Bad payload"));
    IResult http = failure.ToDaprTopicResult();

    // After: Returns 200 OK {"status":"DROP"} (opt in to includeDescription if needed)
    IResult http = failure.ToDaprTopicResult(includeDescription: true);
    ```

- **BC-037: `ResultActivityExtensions.TraceOutcome` (OpenTelemetry) Redacts `Error.Description` and Leaves Client Errors `ActivityStatusCode.Unset` by Default**
  - **Component**: `ResultActivityExtensions.TraceOutcome` and `ResultTraceOptions` (`src/EricksonLopez.Result.OpenTelemetry/ResultActivityExtensions.cs:53-325`)
  - **Previous State**: `TraceOutcome` unconditionally wrote `error.Description` to `Activity.StatusDescription` and set `ActivityStatusCode.Error` on every failure regardless of `ErrorType` or `ErrorSeverity`.
  - **Current State**: `TraceOutcome` defaults to `ResultTraceOptions { IncludeErrorDescriptionInStatus = false, RecordClientErrorsAsActivityError = false }`, emitting `error.Code` in `StatusDescription` and leaving 4xx-equivalent domain errors below `ErrorSeverity.Error` as `ActivityStatusCode.Unset` on non-client spans.
  - **Impact**: APM alerts or tests inspecting `Activity.Status == ActivityStatusCode.Error` or `Activity.StatusDescription == error.Description` on validation/not-found errors observe `Unset` and `error.Code`.
  - **Migration**: Supply `ResultTraceOptions` explicitly when full descriptions or client-error span statuses are required.
    ```csharp
    using EricksonLopez.Result;
    using EricksonLopez.Result.OpenTelemetry;

    // Before: Activity.Status was Error with error.Description unconditionally
    Result res = Result.Failure(Error.Validation("Order.Invalid", "Missing SKU"));
    res.TraceOutcome("CreateOrder");

    // After: Opt in via ResultTraceOptions when legacy span behavior is required
    var options = new ResultTraceOptions
    {
        IncludeErrorDescriptionInStatus = true,
        RecordClientErrorsAsActivityError = true
    };
    res.TraceOutcome("CreateOrder", options: options);
    ```

- **BC-038: `EricksonLopez.Result.EntityFrameworkCore` Disables `IsAotCompatible` / `EnableTrimAnalyzer` and Redacts Unexpected Exception Messages**
  - **Component**: `EricksonLopez.Result.EntityFrameworkCore` (`src/EricksonLopez.Result.EntityFrameworkCore/EntityFrameworkResultExtensions.cs:76-219`)
  - **Previous State**: `EricksonLopez.Result.EntityFrameworkCore.csproj` declared `<IsAotCompatible>true</IsAotCompatible>` and `<EnableTrimAnalyzer>true</EnableTrimAnalyzer>`, and unexpected catch blocks copied `ex.Message` into `Error.Unexpected`.
  - **Current State**: `IsAotCompatible` and `EnableTrimAnalyzer` are set to `false` (matching EF Core runtime reflection constraints), and unexpected catch blocks emit the sanitized message `"An unexpected database error occurred."`.
  - **Impact**: Native AOT roots enforcing `IsAotCompatible` across all package references receive trimming/AOT warnings, and callers inspecting `Error.Description` on unexpected DB failures receive the sanitized message.
  - **Migration**: Inspect server logs for raw database exception details and avoid Native AOT trimming assertions on `EricksonLopez.Result.EntityFrameworkCore`.
    ```csharp
    using EricksonLopez.Result;
    using EricksonLopez.Result.EntityFrameworkCore;

    // Before: Unexpected EF Core exceptions exposed raw ex.Message in Error.Description
    Result<int> saved = await dbContext.SaveChangesAsyncToResult(ct);

    // After: Unexpected DB failures emit sanitized "An unexpected database error occurred."
    if (saved.IsFailure && saved.Error.Code == EntityFrameworkErrorCodes.Unexpected)
    {
        // Log structured diagnostics server-side; do not expect raw SQL/provider text in Error.Description
    }
    ```

- **BC-039: `EricksonLopez.Result.Testing.XUnit` Switches Assertion Dependency from `xunit.v3.assert` to `xunit.assert`**
  - **Component**: `EricksonLopez.Result.Testing.XUnit` (`src/EricksonLopez.Result.Testing.XUnit/EricksonLopez.Result.Testing.XUnit.csproj:31-33`)
  - **Previous State**: Referenced `xunit.v3.assert` (`4.0.1`).
  - **Current State**: References `xunit.assert` (`2.9.3`) with auto-registration `.targets` files.
  - **Impact**: Test projects referencing xUnit v3 exclusively without xUnit v2 `xunit.assert` (`2.9.3`) encounter NuGet dependency conflicts or base exception mismatches.
  - **Migration**: Align xUnit test projects to `xunit` / `xunit.assert` `2.9.3` or use framework-agnostic `EricksonLopez.Result.Testing`.
    ```xml
    <!-- Before (v3.0.0 xUnit test project) -->
    <PackageReference Include="xunit.v3.assert" Version="4.0.1" />

    <!-- After (v4.0.0 xUnit test project) -->
    <PackageReference Include="xunit.assert" Version="2.9.3" />
    ```

- **BC-040: `Maybe<T>.Map` Preserves Present `null` Projections (`Some`) Instead of Collapsing to `None`**
  - **Component**: `Maybe<T>.Map` and `Maybe<T>.MapOptional` (`src/EricksonLopez.Result.Maybe/Maybe.cs:132-182`)
  - **Previous State**: `Maybe<T>.Map` delegated to `Maybe<TNext>.From(...)`, silently collapsing `null` projection results into `Maybe<TNext>.None`.
  - **Current State**: `Maybe<T>.Map` delegates to `Maybe<TNext>.Some(...)` (preserving `HasValue == true` for lawful functor composition), while `Maybe<T>.MapOptional(...)` performs `null`-to-`None` collapsing.
  - **Impact**: Callers whose `Map` lambda returns `null` expecting `Maybe.None` (`HasValue == false`) now receive a present `Maybe` (`HasValue == true`, `Value == null`).
  - **Migration**: Replace `.Map(...)` with `.MapOptional(...)` wherever `null` projection results should collapse to `Maybe<TNext>.None`.
    ```csharp
    using EricksonLopez.Result.Maybe;

    // Before: Map collapsed null return value into Maybe<string>.None
    Maybe<string?> maybe = Maybe<int>.Some(42).Map(static _ => (string?)null);

    // After: Use MapOptional when null must collapse to None
    Maybe<string> maybe = Maybe<int>.Some(42).MapOptional(static _ => (string?)null);
    ```

- **BC-041: `Error.NullValue` Uses Context-Free `Error.Sentinel(...)` (`TraceId == null`) Instead of Capturing Ambient `Activity.Current`**
  - **Component**: `Error.NullValue` and `Error.Sentinel(...)` (`src/EricksonLopez.Result/Error.cs:465-476`)
  - **Previous State**: `Error.NullValue` was constructed via `Error.Failure(...)`, capturing `Activity.Current.TraceId` if a static constructor initialized inside an active trace.
  - **Current State**: `Error.NullValue` (alongside `Error.None` and `Error.ValidationError`) is constructed via `Error.CreateSentinel(...)` / `Error.Sentinel(...)` with `TraceId == null`.
  - **Impact**: Consumers expecting `Error.NullValue.TraceId` to reflect an ambient `Activity` present during type initialization always observe `null`.
  - **Migration**: Use `Error.Sentinel(...)` for `static readonly` error fields, and call `.WithTraceId(...)` per request when a trace identifier is needed on a sentinel error.
    ```csharp
    using System.Diagnostics;
    using EricksonLopez.Result;

    // Before: Static field used Error.Failure and risked cross-request TraceId capture
    // public static readonly Error CustomSentinel = Error.Failure("App.Sentinel", "Sentinel");

    // After: Use Error.Sentinel for static catalogs and enrich per request if needed
    Error requestError = Error.NullValue.WithTraceId(Activity.Current?.TraceId ?? default);
    ```

### Added
- **Core (`EricksonLopez.Result`, `Maybe`, `Generic`)**:
  - Added `Error.Sentinel(...)` factory for ambient-trace-free static domain error definitions, `Error.ValidationError` sentinel, `Error.EntityNotFound<TKey>(string entityName, TKey id)` unambiguous helper, `Error.WithCategory(...)`/`WithSuggestedAction(...)`/`WithRetryAfter(...)`/`WithDocumentationUrl(...)`/`WithValidationErrors(...)`/`WithRequestId(...)`/`WithTimestamp(...)`/`WithSdkVersion(...)`/`WithDetails(...)`, `IResultFactory<TSelf>` for reflection-free failure creation, and `IResultOutcome.TryGetRawValue<T>([MaybeNullWhen(false)] out T value)`.
  - Added `Result.Combine(IEnumerable<Result>)`, `Result.ValidateAll` array overloads, `Result.TryAsyncValue(...)` `ValueTask` overloads, `Maybe.Some<T>(T)` / `Maybe<T>.MapOptional`, and full `TState` / `Ensure` / `TapOnSuccess` / `TapOnFailure` / `Recover` parity on `Result<TValue, TError>`.
- **Roslyn Analyzers & Source Generators (`Analyzers`, `Serialization.Generators`, `DomainErrors.Generators`)**:
  - Added `RESULT014` (`DefaultResultBooleanConditionAnalyzer`), `RESULT_DOM_001`–`RESULT_DOM_004` diagnostics in `DomainErrorsGenerator`, and AST-rewriting `TState` CodeFix for `RESULT004`.
- **Ecosystem Integrations (`AspNetCore`, `OpenApi`, `OpenTelemetry`, `Polly`, `Dapr`, `EntityFrameworkCore`, `MassTransit`, `Testing`)**:
  - Added `ResultHttpOptions.IncludeMetadata`, `IncludeCorrelationId`, `ConfigureAllowedMetadataKey`, `ProblemDetailsExceptionHandler`, `ResultMvcExtensions`, `ResultTraceOptions`, `ResultMetrics` cardinality guard (`DefaultMaxDistinctErrorCodes = 256`), `DaprClient.GetStateAndETagWithResultAsync<T>`, `DaprJsonSerializerContext`, `ResultConsumer<TMessage>`, `ResultTransientFaultException`, `AddResultCircuitBreaker`, and full `ResiliencePipeline<Result>` `ExecuteResult*` overloads.

### Changed
- **Toolchain & `.NET 10.0 LTS` Alignment**:
  - Consolidated all 17 runtime and testing packages exclusively onto `.NET 10.0 LTS` (`net10.0`, C# 14, `LangVersion=14.0`, `AnalysisLevel=10.0-recommended`, `ImplicitUsings=disable`), upgraded internal synchronization and span-based dictionary/set lookups to `System.Threading.Lock` and `GetAlternateLookup<ReadOnlySpan<char>>()`, and aligned the 3 Roslyn compiler packages (`EricksonLopez.Result.Analyzers`, `EricksonLopez.Result.DomainErrors.Generators`, and `EricksonLopez.Result.Serialization.Generators`) on `Microsoft.CodeAnalysis.CSharp 5.9.0` (`netstandard2.0`).
  - Enabled `<IsAotCompatible>true</IsAotCompatible>` on `EricksonLopez.Result.Serialization` and replaced committed strong-name private key material with public key signing (`PublicSign=true` by default; CI full-signs when `SNK_KEY` is provided).
  - Decoupled `Polly.Core` from `EricksonLopez.Result.AspNetCore` and cleaned up stale historical signatures in `PublicAPI.Shipped.txt`.

### Fixed
- **Core & Memory Safety**:
  - Collapsed `Error`'s 3-field `TraceId` cache into a single pre-materialized reference (`-24 B` per `Error`), added null-element guards in `ErrorBuilder.WithInnerError(s)`, sensitive metadata redaction in `ErrorBuilder` and `Error.ToString()`, and completed-`ValueTask` token consumption before `ThrowIfCancellationRequested()` across async combinators.
- **Distributed, Boundary & Security**:
  - Hardened `DomainErrorsGenerator` with a zero-dependency RFC 8259 JSON parser and XML escaping; fixed `Testing.XUnit`/`Testing.NUnit` `.targets` auto-registration; hardened `ErrorJsonConverter` cumulative depth and comment handling; and gated `ProblemDetails` metadata, `X-Correlation-ID`, and `CWE-117` log paths.

## [3.0.0] - 2026-09-20

### Added
- **Core (`EricksonLopez.Result`)**:
  - Added implicit conversion operator `Result(in Result<TValue>)` enabling direct type decay from typed `Result<T>` to non-generic `Result` while preserving outcome state and error.
  - Added `Error.Message` property alias for `Error.Description`.
  - Added sentinel and factory helpers: `Error.None`, `Error.NullValue`, and `Error.Business(string, string)`.
  - Added `Error.NotFound<TId>(string entity, TId id) where TId : struct` strongly-typed entity missing helper.
  - Added `Error.Validation` and `Error.Conflict` factory overloads accepting structured metadata `IReadOnlyDictionary<string, object>`.
  - Added `Result.ValidateAllParallelAsync` overloads executing validation rules concurrently via `Task.WhenAll` with error accumulation.
  - Added `Result.Tap` and `Result<TValue>.Tap` instance methods (and their zero-allocation `TState` overloads) as aliases for `TapOnSuccess`.
- **Generic (`EricksonLopez.Result.Generic`)**:
  - Added `Result<TValue, TError>.IsUninitialized` property to detect default struct states.
- **Serialization (`EricksonLopez.Result.Serialization`)**:
  - Added `ErrorJsonConverter.MaxAllowedDepth` public constant (value 32) defining the recursion threshold.
- **Domain Errors Source Generator (`EricksonLopez.Result.DomainErrors.Generators`)**:
  - Introduced incremental Roslyn source generator emitting compile-time type-safe static `Error` factory classes from `*.errors.json` additional file definitions.
- **Entity Framework Core Adapter (`EricksonLopez.Result.EntityFrameworkCore`)**:
  - Added `SaveChangesAsyncToResult`, `FirstOrDefaultToResultAsync`, `SingleOrDefaultToResultAsync`, and `ToListToResultAsync` extensions mapping `DbUpdateConcurrencyException`, `DbUpdateException`, and timeouts to standardized domain `Result<T>` envelopes.
- **Polly v8 Resilience (`EricksonLopez.Result.Polly`)**:
  - Added `AddResultRetry` strategy and `ExecuteResult`/`ExecuteResultAsync` extensions directly on Polly v8 `ResiliencePipeline`, evaluating `ErrorRetryability.Transient` without exception allocations.
- **MassTransit Bus Integration (`EricksonLopez.Result.MassTransit`)**:
  - Added immutable transport-safe `ResultFault` message contract and `ResultConsumeFilter` middleware for distributed message error propagation.
- **Roslyn Analyzers & CodeFixes (`EricksonLopez.Result.Analyzers`)**:
  - Added `DefaultResultReturnCodeFix` for `RESULT012` to rewrite uninitialized `default` returns to explicit factory calls.
- **Roslyn Analyzers & CodeFixes (`EricksonLopez.Result.Analyzers` Continued)**:
  - Added `HashSetErrorEqualityCodeFix` for `RESULT007` to automatically pass `ErrorEqualityComparer.Strict`.
  - Added `BoolOperatorUsageCodeFix` for `RESULT013` to convert implicit boolean evaluation to `.IsSuccess` or `.IsFailure`.
- **Dapr Integration (`EricksonLopez.Result.Dapr`)**:
  - Added `DaprResultStateExtensions` for state store operations with ETag concurrency mapping (`Error.Conflict` on mismatch) and bulk operations.
  - Added `DaprResultPubSubExtensions` translating domain `Result` outcomes into canonical `TopicEventResponse` (Success, Drop, Retry).
- **gRPC Integration (`EricksonLopez.Result.Grpc`)**:
  - Added `ResultServerInterceptor` automatically mapping domain failures to canonical `RpcException` with corresponding `StatusCode` (`InvalidArgument`, `NotFound`, `PermissionDenied`, etc.).
  - Added rich metadata trailer propagation including error code, error type, severity, retryability, trace ID, and correlation ID.
  - Added client extensions for unpacking `RpcException` into structured domain `Result<T>` envelopes.
- **Showcase & Reference Implementations**:
  - Added progressive interactive showcase documentation across 11 pedagogical levels (`docs/showcase/` Levels 00 to 10).
  - Added runnable showcase sample modules 22 through 34 in `samples/EricksonLopez.Result.Sample`.
- **Repository Tooling & Governance**:
  - Added `global.json` at repository root pinning .NET SDK 10 (`version: 10.0.100`, `rollForward: latestFeature`).
  - Added automated Link Integrity & Linux Case-Sensitivity gate to `scripts/verify-compliance.ps1`.

### Fixed
- **CI/CD (`.github/workflows/publish.yml`)**:
  - Fixed packaging gap in `publish.yml` by adding explicit `dotnet pack` commands and GitHub Release manifests for `EricksonLopez.Result.Dapr` and `EricksonLopez.Result.Grpc`.

### Breaking Changes
- **BC-012: Strict Uninitialized Guard on Monadic Operators**
  - **Component**: `Result<TValue, TError>.Map`, `MapError`, `Bind`, `Match`, `ToResult` (`src/EricksonLopez.Result.Generic/Result.Generic.cs:182`)
  - **Previous State**: Invoking monadic operators on `default(Result<TValue, TError>)` executed the failure branch with a `null` error.
  - **Current State**: Throws `InvalidOperationException` if invoked on an uninitialized default struct (`default(Result<TValue, TError>)`).
  - **Impact**: Code operating on default uninitialized structs will throw `InvalidOperationException` at the guard point rather than executing the failure branch with `null` error.
  - **Migration**: Always initialize results using `Result<TValue, TError>.Success(value)` or `Result<TValue, TError>.Failure(error)`. Guard uninitialized instances using `.IsUninitialized`.
    ```csharp
    // Before (Uninitialized Struct Executed Failure Branch)
    var res = default(Result<int, string>);
    var mapped = res.Map(x => x * 2); // Executed failure branch with null error

    // After (Guarded Monadic Execution)
    var res = Result<int, string>.Success(21);
    var mapped = res.Map(x => x * 2); // Properly initialized result
    ```

- **BC-013: Corrected `IsFailure` and `TryGetError` Semantics on Default Struct**
  - **Component**: `Result<TValue, TError>.IsFailure`, `TryGetError` (`src/EricksonLopez.Result.Generic/Result.Generic.cs:46`)
  - **Previous State**: `IsFailure` and `TryGetError` returned `true` on uninitialized `default(Result<TValue, TError>)`.
  - **Current State**: Returns `false` on uninitialized `default(Result<TValue, TError>)`, matching the non-generic `Result` and `Result<T>` core contract.
  - **Impact**: Code relying on `if (result.IsFailure)` to catch default uninitialized structs will no longer enter the branch.
  - **Migration**: Update guard logic from `if (result.IsFailure)` to `if (result.IsFailure || result.IsUninitialized)`.
    ```csharp
    // Before (IsFailure Was True on Default Struct)
    var res = default(Result<int, string>);
    if (res.IsFailure) { /* Entered branch */ }

    // After (IsFailure False on Default Struct)
    var res = default(Result<int, string>);
    if (res.IsFailure || res.IsUninitialized) { /* Explicit uninitialized handling */ }
    ```

- **BC-014: Updated `ToString()` Representation on Default Struct**
  - **Component**: `Result<TValue, TError>.ToString()` (`src/EricksonLopez.Result.Generic/Result.Generic.cs:288-293`)
  - **Previous State**: `ToString()` on an uninitialized `default(Result<TValue, TError>)` returned `"Failure()"`.
  - **Current State**: `Result<TValue, TError>.ToString()` on an uninitialized struct now returns `"Uninitialized"` instead of `"Failure()"`.
  - **Impact**: String parsing or test assertions expecting `"Failure()"` on default structs will fail.
  - **Migration**: Update assertions to expect `"Uninitialized"`.
    ```csharp
    // Before (Emitted Failure() on Default Struct)
    Assert.Equal("Failure()", default(Result<int, string>).ToString());

    // After (Emits Uninitialized on Default Struct)
    Assert.Equal("Uninitialized", default(Result<int, string>).ToString());
    ```

- **BC-015: Automatic Redaction of Sensitive Properties in Error Metadata**
  - **Component**: `FluentValidationResultExtensions.ToValidationResult` (`src/EricksonLopez.Result.FluentValidation/FluentValidationResultExtensions.cs:73-79,235-305`)
  - **Previous State**: `ToValidationResult` stored raw `attemptedValue` in error metadata even for sensitive property names.
  - **Current State**: Redacts `attemptedValue` to `"[REDACTED]"` when the failing property name matches sensitive patterns (`password`, `token`, `secret`, `creditcard`, `cardnumber`, `cvv`, `ssn`, `pin`, `apikey`, `auth`).
  - **Impact**: Test assertions or logging pipelines expecting plain-text values in `error.Metadata["attemptedValue"]` for sensitive fields will receive `"[REDACTED]"`.
  - **Migration**: Update test expectations for sensitive property validations.
    ```csharp
    // Before (Plain-Text Sensitive Metadata)
    // error.Metadata["attemptedValue"] contained raw password/token

    // After (Automatic Sensitive Value Redaction)
    // error.Metadata["attemptedValue"] returns "[REDACTED]" for sensitive fields
    ```

- **BC-016: New `RESULT013` Warning on Direct Boolean Conversion**
  - **Component**: `BoolOperatorUsageAnalyzer` (`RESULT013`) (`src/EricksonLopez.Result.Analyzers/BoolOperatorUsageAnalyzer.cs:36`)
  - **Previous State**: Using `Result` or `Result<T>` directly in conditional expressions (`if (result)`) compiled without a dedicated analyzer diagnostic.
  - **Current State**: Emits `RESULT013` with default `Warning` severity when `Result` or `Result<T>` is used directly in conditional expressions.
  - **Impact**: In projects with `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>`, existing code using `if (result)` will fail compilation with build error `RESULT013`.
  - **Migration**: Use the provided Roslyn code fix to rewrite `if (result)` to `if (result.IsSuccess)` or `if (result.IsFailure)`. Alternatively, suppress `RESULT013` in `.editorconfig` if implicit boolean evaluation is explicitly desired.
    ```csharp
    // Before (Implicit Boolean Cast in If Condition)
    if (result) { /* Compiled without dedicated warning */ }

    // After (Explicit Property Inspection Required)
    if (result.IsSuccess) { /* Evaluates explicit success outcome */ }
    ```

- **BC-017: Deserialization Recursion Depth Defense**
  - **Component**: `ErrorJsonConverter.MaxAllowedDepth` (`src/EricksonLopez.Result.Serialization/ErrorJsonConverter.cs:34`)
  - **Previous State**: Recursive `Error` JSON deserialization had no custom depth cap beyond `JsonSerializerOptions.MaxDepth`.
  - **Current State**: `ErrorJsonConverter` enforces a maximum nesting depth of 32 (`MaxAllowedDepth`), throwing `JsonException` when exceeded.
  - **Impact**: Highly nested error graphs exceeding 32 levels will fail deserialization.
  - **Migration**: Ensure inner error chains and nested metadata dictionaries do not exceed 32 levels before serializing.
    ```csharp
    // Before (Unbounded Deserialization Recursion)
    var error = JsonSerializer.Deserialize<Error>(deepErrorGraphJson);

    // After (Capped at 32 Recursion Levels)
    // Highly nested structures > 32 throw JsonException to prevent DoS
    ```

- **BC-018: Uninitialized Result Telemetry Error Classification**
  - **Component**: `ResultActivityExtensions.TraceOutcome` (`src/EricksonLopez.Result.OpenTelemetry/ResultActivityExtensions.cs:116-125,265-274`)
  - **Previous State**: Calling `TraceOutcome` on an uninitialized `Result` or `Result<T>` did not classify the span as an uninitialized error outcome.
  - **Current State**: Marks the target `Activity` with `ActivityStatusCode.Error` (description: `"Result is uninitialized"`) and sets tag `result.outcome = "uninitialized"`.
  - **Impact**: Tracing default structs now flags spans as errors in APM monitors and telemetry dashboards.
  - **Migration**: Ensure only initialized results are piped into telemetry tracing extensions.
    ```csharp
    // Before (No Error Status on Uninitialized Activity)
    activity.TraceOutcome(default(Result));

    // After (Classified as ActivityStatusCode.Error)
    activity.TraceOutcome(default(Result)); // Sets ActivityStatusCode.Error and result.outcome = "uninitialized"
    ```

- **BC-019: Wire Format Serialization Discriminator for Uninitialized Results**
  - **Component**: `ResultJsonConverter`, `ResultOfTJsonConverter<T>` (`src/EricksonLopez.Result.Serialization/ResultJsonConverter.cs:52-55,127-130`)
  - **Previous State**: Uninitialized `Result` and `Result<T>` instances serialized only `"isSuccess": false, "isFailure": false`.
  - **Current State**: Uninitialized `Result` and `Result<T>` instances now serialize with `"isUninitialized": true` in addition to `"isSuccess": false, "isFailure": false`.
  - **Impact**: Strict JSON schema validators disallowing unknown properties (`additionalProperties: false`) will fail if not updated.
  - **Migration**: Update downstream JSON schema definitions to accept the optional boolean property `isUninitialized`.
    ```csharp
    // Before (Serialized Without isUninitialized Flag)
    // {"isSuccess": false, "isFailure": false}

    // After (Emits Explicit isUninitialized Discriminator)
    // {"isSuccess": false, "isFailure": false, "isUninitialized": true}
    ```


## [2.0.0] - 2026-08-24

### Added
- **`EricksonLopez.Result.Generic` Package**:
  - Introduced `Result<TValue, TError>` readonly struct for compile-time strongly-typed domain error hierarchies with zero heap allocation.
  - Includes monadic operators (`Map`, `MapError`, `Bind`, `Match`), `TryGetValue`/`TryGetError` guards, implicit conversions, and `ToResult(Func<TError, Error>)` projection to standard Result.
- **`EricksonLopez.Result.Maybe` Package**:
  - Introduced `Maybe<T>` readonly struct for allocation-free optionality modeling.
  - Supports monadic transformations (`Map`, `Bind`, `Match`, `Ensure`), fallback accessors (`GetValueOrDefault`, `GetValueOrFallback`), and conversion to `Result<T>` via `.ToResult(Error)`.
- **`EricksonLopez.Result.OpenApi` Package**:
  - Added Minimal API endpoint metadata extensions: `ProducesResult<TResponse>()`, `ProducesResult()`, and `ProducesResultProblemDetails()` for RFC 9457 OpenAPI / Swagger schema generation.
- **Compound Async Validation**:
  - Added `Result.ValidateAll` and `Result.ValidateAllAsync` overloads supporting sequential and parallel validation pipelines with error accumulation.
- **Roslyn Analyzers**:
  - Added **`RESULT012`** (`DefaultResultReturnAnalyzer`): Emits a compile-time warning when `default` or `default(Result)` / `default(Result<T>)` is returned from a method, preventing uninitialized struct bugs.

### Changed
- **Centralized Package Management (CPM)**: Enabled `Directory.Packages.props` across the solution to centrally manage all NuGet package versions.
- **Project Structure**: Modularized test and sample suites for 1:1 symmetry across all ecosystem packages.

### Breaking Changes
- **BC-001 (`EricksonLopez.Result`): Removed Synchronous `Finally` Monadic Operators**
  - **Component**: `EricksonLopez.Result`
  - **Previous State**: `Result` and `Result<TValue>` exposed `Result.Finally(Action<Result>)` and `Result<TValue>.Finally(Action<Result<TValue>>)`.
  - **Current State**: Removed `Finally` instance methods from `Result` and `Result<TValue>`.
  - **Impact**: Code calling `.Finally(...)` will fail compilation with `CS1061`.
  - **Migration**: Replace `.Finally(...)` with `.Inspect(...)`, which provides identical inspection semantics without naming ambiguity.
- **BC-002 (`EricksonLopez.Result`): Removed Asynchronous `ResultExtensions.Finally` Operators**
  - **Component**: `EricksonLopez.Result`
  - **Previous State**: `ResultExtensions` exposed `.Finally(...)` extension methods on `Task<Result>` and `Task<Result<T>>`.
  - **Current State**: Removed asynchronous `.Finally(...)` extension methods.
  - **Impact**: Code awaiting or chaining `.Finally(...)` on `Task<Result>` or `Task<Result<T>>` will fail compilation with `CS1061`.
  - **Migration**: Replace `await task.Finally(...)` with `await task.Inspect(...)`.
- **BC-003 (`EricksonLopez.Result`): Removed Obsolete `FoldError` Methods**
  - **Component**: `EricksonLopez.Result`
  - **Previous State**: `Result` and `Result<TValue>` exposed obsolete `FoldError<TOut>` and `FoldError<TState, TOut>` methods.
  - **Current State**: Removed `FoldError<TOut>` and `FoldError<TState, TOut>` from `Result` and `Result<TValue>`.
  - **Impact**: Removed from assembly metadata; causes compilation errors and runtime `MissingMethodException` for un-recompiled binaries.
  - **Migration**: Replace `.FoldError(onFailure, default)` with `.MapFailure(onFailure, default)`.
- **BC-004 (`EricksonLopez.Result`): Removed Obsolete `ToResult()` and `WithoutValue()` Methods**
  - **Component**: `EricksonLopez.Result`
  - **Previous State**: `Result<TValue>` exposed obsolete `ToResult()` and `WithoutValue()` methods.
  - **Current State**: Removed `Result<TValue>.ToResult()` and `Result<TValue>.WithoutValue()` from `Result<TValue>`.
  - **Impact**: Removed from assembly metadata (`CS1061` / `MissingMethodException`).
  - **Migration**: Replace with `.DiscardValue()`.
- **BC-005 (`EricksonLopez.Result.OpenTelemetry`): Removed Obsolete Static `RecordSuccess` / `RecordFailure`**
  - **Component**: `EricksonLopez.Result.OpenTelemetry`
  - **Previous State**: `ResultMetrics` exposed static `RecordSuccess(string)` and `RecordFailure(string, string, string)` methods.
  - **Current State**: Removed `ResultMetrics.RecordSuccess(string)` and `ResultMetrics.RecordFailure(string, string, string)`.
  - **Impact**: Compile-time error `CS0117` when referencing `RecordSuccess` or `RecordFailure`.
  - **Migration**: Replace with `ResultMetrics.StaticTrackSuccess(...)` and `ResultMetrics.StaticTrackFailure(...)`.
- **BC-006 (`EricksonLopez.Result.FluentValidation`): Dependency Upgrade to FluentValidation v12**
  - **Component**: `EricksonLopez.Result.FluentValidation`
  - **Previous State**: Depended on `FluentValidation 11.11.0`.
  - **Current State**: Upgraded minimum package dependency to `FluentValidation 12.1.1`.
  - **Impact**: NuGet package dependency resolution will require FluentValidation 12.x+.
  - **Migration**: Update host applications to FluentValidation 12.1.1 or higher.
- **BC-007 (`EricksonLopez.Result.MediatR`): Dependency Upgrade to MediatR v14**
  - **Component**: `EricksonLopez.Result.MediatR`
  - **Previous State**: Depended on `MediatR 12.4.1`.
  - **Current State**: Upgraded minimum package dependency to `MediatR 14.2.0`.
  - **Impact**: NuGet package dependency resolution will require MediatR 14.x+.
  - **Migration**: Update host applications to MediatR 14.2.0 or higher.
- **BC-008 (`EricksonLopez.Result.Testing.NUnit`): NUnit Dependency Upgrade to v4.6.1**
  - **Component**: `EricksonLopez.Result.Testing.NUnit`
  - **Previous State**: Targeted older `NUnit` 4.x baseline.
  - **Current State**: Upgraded `NUnit` dependency in `EricksonLopez.Result.Testing.NUnit.csproj` to `4.6.1`.
  - **Impact**: Test projects using NUnit assertions must align their NUnit framework version to `4.6.1+`.
  - **Migration**: Upgrade `NUnit` package reference in test projects to `4.6.1` or higher.
- **BC-009 (`EricksonLopez.Result`): Strict Uninitialized Guard on `Merge` and `Combine`**
  - **Component**: `EricksonLopez.Result`
  - **Previous State**: Passing an uninitialized `default(Result)` or `default(Result<T>)` to `Result.Merge` or `Result.Combine` returned a fallback or passed through silently.
  - **Current State**: `Result.Merge` and `Result.Combine` throw `InvalidOperationException` if any operand is an uninitialized default struct (`default(Result)` / `default(Result<T>)`).
  - **Impact**: Uninitialized results that previously returned a fallback or passed through silently will now fail fast at the call site.
  - **Migration**: Always construct results using `Result.Success` or `Result.Failure`.
- **BC-010 (`EricksonLopez.Result.Testing.XUnit`): xUnit v3 Assert Dependency Upgrade**
  - **Component**: `EricksonLopez.Result.Testing.XUnit`
  - **Previous State**: Targeted earlier `xunit.assert` baseline.
  - **Current State**: Upgraded `xunit.v3.assert` to `4.0.0` in `EricksonLopez.Result.Testing.XUnit`.
  - **Impact**: Test projects using xUnit assertions must align their assertion library version.
  - **Migration**: Align `xunit.v3.assert` to `4.0.0` or higher in consuming test projects.
- **BC-011 (`EricksonLopez.Result.Analyzers`): New `RESULT012` Warning on Default Result Return**
  - **Component**: `EricksonLopez.Result.Analyzers`
  - **Previous State**: Returning `default`, `default(Result)`, or `default(Result<T>)` from a method compiled without analyzer warnings.
  - **Current State**: Added `RESULT012` (`DefaultResultReturnAnalyzer`) with default `Warning` severity flagging default result return statements.
  - **Impact**: In projects with `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>`, returning `default` results will fail compilation with build error `RESULT012`.
  - **Migration**: Always construct results explicitly using `Result.Success` or `Result.Failure`.

## [1.0.0] - 2026-08-01

### Breaking Changes
- **BC-101: `Error.InnerErrors` Return Type Changed to `ImmutableArray<Error>`**
  - **Component**: `Error.InnerErrors` (`src/EricksonLopez.Result/Error.cs`)
  - **Previous State**: `Error.InnerErrors` returned `IReadOnlyList<Error>` backed by dual `_innerErrors` and `_innerErrorsImmutable` fields.
  - **Current State**: `Error.InnerErrors` returns a non-default `ImmutableArray<Error>` directly.
  - **Impact**: Compile-time breaking change (`CS0266` / `CS1061`) for callers assigning `InnerErrors` to an explicit `IReadOnlyList<Error>` variable or calling `.Count` instead of `.Length`.
  - **Migration**: Replace `IReadOnlyList<Error>` type annotations with `ImmutableArray<Error>` or `var`; use `.Length` instead of `.Count` and `.IsEmpty` instead of null checks.
    ```csharp
    using System.Collections.Immutable;
    using EricksonLopez.Result;

    // Before: Assigned Error.InnerErrors to IReadOnlyList<Error> and checked .Count
    // IReadOnlyList<Error> children = error.InnerErrors; int count = children.Count;

    // After: Consume ImmutableArray<Error> and use .Length / .IsEmpty
    ImmutableArray<Error> children = error.InnerErrors;
    int count = children.Length;
    ```

### Added
- **Core (`EricksonLopez.Result`)**:
  - Introduced `readonly struct Result` and `readonly struct Result<TValue>` zero-allocation envelopes with explicit uninitialized state detection (`IsUninitialized`, `ResultState`), `Error` taxonomy (`ErrorType`, `ErrorSeverity`, `ErrorRetryability`, lazy `TraceId`, `CorrelationId`, immutable `Metadata`), and fluent `ErrorBuilder`.
  - Added closure-free `TState` monadic operators (`Map`, `Bind`, `TapOnSuccess`, `TapOnFailure`, `Match`, `Execute`, `Ensure`, `Recover`), `Task<Result<T>>` / `ValueTask<Result<T>>` async overloads, `ResultSyncExtensions.Ensure` lazy `Func<Error>` and `Func<TValue, Error>` overloads, `Result.Combine`, `Result.MapFailure`, `operator true`/`operator false`, `TryAsync(Func<ValueTask>)`, and LINQ query extensions (`Select`, `SelectMany`).
- **ASP.NET Core, OpenAPI, Serialization & OpenTelemetry**:
  - Added `EricksonLopez.Result.AspNetCore` (`ToHttpResult()`, `ResultEndpointFilter`, `ResultHttpOptions`, `AspNetCoreJsonSerializerContext`, `ProducesResult<T>()`, and recursive `TraceId`/`CorrelationId` propagation in `ProblemDetails`), `EricksonLopez.Result.Serialization` (`ResultJsonConverterFactory`, `ErrorJsonConverter`, `ResultJsonSerializerContext`), `EricksonLopez.Result.Serialization.Generators`, and `EricksonLopez.Result.OpenTelemetry` (`ResultActivityExtensions`, `ResultMetrics`).
- **Validation, MediatR, Testing & Roslyn Analyzers**:
  - Added `EricksonLopez.Result.FluentValidation` (`ToValidationResult`, `Validate`, `EnsureValid`), `EricksonLopez.Result.MediatR` (`ResultExceptionBehavior<TRequest, TResponse>`, `AddResultExceptionBehavior()`), `EricksonLopez.Result.Testing` (`ShouldBeSuccess()`, `ShouldBeFailure()`, `ShouldHaveError()`), and `EricksonLopez.Result.Analyzers` (`RESULT001`, `RESULT003`–`RESULT009`, `RESULT_OTEL_001`) with `ClosureCaptureCodeFix` and `ErrorBuilderDiscardedReturnCodeFix`.
  - Added `EricksonLopez.Result.AotSmokeTest` (`PublishAot=true`) and Stryker.NET mutation quality gate (`break=95`, `low=99`, `high=100`).

### Changed
- **Analyzers & Core**:
  - Raised `RESULT003` (`LargeResultValueAnalyzer`) struct size threshold from `24` to `32` bytes and included captured variable names in `RESULT004` diagnostics; removed `RS0016` and `RS0017` from global `NoWarn`.
  - Exposed async `TState` extension overloads uniformly in IntelliSense, reordered `ResultActivityExtensions` and `ResultActivityAsyncExtensions` signatures, and added `ResultMetrics(Meter meter, bool disposeMeter)`.
- **Mutation & Benchmark Infrastructure**:
  - Replaced Stryker `ignore-methods` wildcards with an explicit 36-method allowlist and added `docs/mutation-score.md`; updated `BenchmarkDotNet` to `0.15.8` with `RuntimeMoniker.Net10_0`.

### Fixed
- **Core & Serialization**:
  - Fixed `ResultSyncExtensions` (`Map`, `Bind`, `Ensure`, `Match`) to throw `InvalidOperationException` on uninitialized default structs; corrected `operator false` XML docs; fixed `ErrorBuilder` metadata aliasing; made `Error` direct construction `protected`; reduced `ResultJsonConverterFactory` visibility to `internal` and enabled recursive metadata deserialization.
- **Integrations & Testing**:
  - Fixed `ResultEndpointFilter` uninitialized/null-error guard and `GetDescriptiveTitle(ErrorType.Validation)` (`"Validation Error"`); moved `[RequiresDynamicCode]` / `[RequiresUnreferencedCode]` to class level on `ResultExceptionBehavior`; standardized FluentValidation `ToValidationResult` naming; updated `ResultMetrics.GetAssemblyVersion()` to read `AssemblyInformationalVersionAttribute`; flushed `PublicAPI.Unshipped.txt` to `PublicAPI.Shipped.txt`; and optimized `ResultAssertions.GetFriendlyTypeName`.

### Security
- Documented `ResultExceptionBehavior` + `IncludeDescription` information disclosure risks and mitigations (`IncludeDescription = false`, `RESULT009`, environment guards, custom `errorFactory`) in `SECURITY.md`.

[Unreleased]: https://github.com/ericksonlopezf/dotnet-result/compare/v4.0.0...HEAD
[4.0.0]: https://github.com/ericksonlopezf/dotnet-result/compare/v3.0.0...v4.0.0
[3.0.0]: https://github.com/ericksonlopezf/dotnet-result/compare/v2.0.0...v3.0.0
[2.0.0]: https://github.com/ericksonlopezf/dotnet-result/compare/v1.0.0...v2.0.0
[1.0.0]: https://github.com/ericksonlopezf/dotnet-result/releases/tag/v1.0.0

