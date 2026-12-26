# EricksonLopez.Result Feature Matrix & Compatibility Guide

> **Ecosystem:** `EricksonLopez.Result` | **Status:** Enterprise Production Ready | **Language:** English

---

## 1. Feature Support by Framework Version

| Feature / Package | Target Framework | .NET 10.0 LTS | Native AOT |
|---|:---:|:---:|:---:|
| `EricksonLopez.Result` (Core) | `net10.0` | ✅ Full | ✅ Certified |
| `EricksonLopez.Result.Maybe` | `net10.0` | ✅ Full | ✅ Certified |
| `EricksonLopez.Result.Generic` | `net10.0` | ✅ Full | ✅ Certified |
| `EricksonLopez.Result.AspNetCore` | `net10.0` | ✅ Full | ✅ Certified |
| `EricksonLopez.Result.OpenApi` | `net10.0` | ✅ Full | ✅ Certified |
| `EricksonLopez.Result.OpenTelemetry` | `net10.0` | ✅ Full | ✅ Certified |
| `EricksonLopez.Result.FluentValidation` | `net10.0` | ✅ Full | ✅ Certified |
| `EricksonLopez.Result.MediatR` | `net10.0` | ✅ Full | ⚠️ Non-AOT (Legacy, see ADR-018) |
| `EricksonLopez.Result.Serialization` | `net10.0` | ✅ Full | ✅ Certified |
| `EricksonLopez.Result.Serialization.Generators` | `netstandard2.0` | ✅ Compiler Host | ✅ Compiler Tool |
| `EricksonLopez.Result.DomainErrors.Generators` | `netstandard2.0` | ✅ Compiler Host | ✅ Compiler Tool |
| `EricksonLopez.Result.EntityFrameworkCore` | `net10.0` | ✅ Full | ❌ Incompatible (`EX-AOT-PARTIAL`) |
| `EricksonLopez.Result.Polly` | `net10.0` | ✅ Full | ✅ Certified |
| `EricksonLopez.Result.MassTransit` | `net10.0` | ✅ Full | ❌ Incompatible (`EX-AOT-PARTIAL`, ADR-025) |
| `EricksonLopez.Result.Dapr` | `net10.0` | ✅ Full | ✅ Certified |
| `EricksonLopez.Result.Grpc` | `net10.0` | ✅ Full | ✅ Certified |
| `EricksonLopez.Result.Analyzers` | `netstandard2.0` | ✅ Compiler Host | ✅ Compiler Tool |
| `EricksonLopez.Result.Testing` | `net10.0` | ✅ Full | ✅ Certified |
| `EricksonLopez.Result.Testing.XUnit` | `net10.0` | ✅ Full | ❌ Incompatible (`EX-AOT-PARTIAL`) |
| `EricksonLopez.Result.Testing.NUnit` | `net10.0` | ✅ Full | ❌ Incompatible (`EX-AOT-PARTIAL`) |

---

## 2. Monadic Operators Matrix

| Operator | Sync | Async (`Task`) | Async (`ValueTask`) | Closure-Free (`TState`) | LINQ Syntax |
|---|:---:|:---:|:---:|:---:|:---:|
| **`Map`** | ✅ Yes | ✅ Yes | ✅ Yes | ✅ Yes | `select` |
| **`MapError`** | ✅ Yes | ✅ Yes | ✅ Yes | ✅ Yes | — |
| **`Bind`** | ✅ Yes | ✅ Yes | ✅ Yes | ✅ Yes | `from ... in` |
| **`TapOnSuccess`** | ✅ Yes | ✅ Yes | ✅ Yes | ✅ Yes | — |
| **`TapOnFailure`** | ✅ Yes | ✅ Yes | ✅ Yes | ✅ Yes | — |
| **`Ensure`** | ✅ Yes | ✅ Yes | ✅ Yes | ✅ Yes | `where` |
| **`Match`** | ✅ Yes | ✅ Yes | ✅ Yes | ✅ Yes | — |
| **`Execute`** | ✅ Yes | ✅ Yes | ✅ Yes | ✅ Yes | — |
| **`Inspect`** | ✅ Yes | ✅ Yes | ✅ Yes | ✅ Yes | — |
| **`Recover`** | ✅ Yes | ✅ Yes | ✅ Yes | ✅ Yes | — |
| **`ValidateAll`** | ✅ `ReadOnlySpan` | ✅ `IReadOnlyList` | ✅ `ValueTask` | ✅ Yes | — |
| **`Combine`** | ✅ `ReadOnlySpan` | ✅ Tuples (2-5) | — | — | — |

---

## 3. Error Taxonomy, HTTP & gRPC Status Code Mapping Matrix

| Error Type (`ErrorType`) | Default Severity | HTTP Status Code (RFC 9457) | gRPC Status Code | Typical Domain Scenario |
|---|---|:---:|:---:|---|
| `Validation` | `Warning` | **400 Bad Request** | `InvalidArgument` | Input data invariant violations, FluentValidation failures |
| `Unauthorized` | `Error` | **401 Unauthorized** | `Unauthenticated` | Missing or invalid authentication tokens |
| `Forbidden` | `Error` | **403 Forbidden** | `PermissionDenied` | Authenticated user lacks permission for the resource |
| `NotFound` | `Warning` | **404 Not Found** | `NotFound` | Requested entity or aggregate root does not exist |
| `Conflict` | `Warning` | **409 Conflict** | `AlreadyExists` | Optimistic concurrency conflict, unique constraint violation |
| `Domain` | `Error` | **422 Unprocessable Entity** | `FailedPrecondition` | Business rule or domain invariant violation |
| `Unavailable` | `Error` | **503 Service Unavailable** | `Unavailable` | Circuit breaker open, downstream service unavailable |
| `Infrastructure` | `Error` | **500 Internal Server Error** | `DataLoss` | Database, file system, or network I/O failure |
| `Failure` | `Error` | **500 Internal Server Error** | `Internal` | General unclassified domain or operation failure |
| `Unexpected` | `Critical` | **500 Internal Server Error** | `Internal` | Unexpected exception caught during pipeline execution |
| `Custom` | `Error` | **500 Internal Server Error** | `Internal` | Application-defined error type (configurable) |

---

## 4. Diagnostics & Roslyn Analyzers Matrix

| Diagnostic ID | Severity | Default | Category | Description | CodeFix Available |
|---|---|:---:|---|---|:---:|
| `RESULT001` | Warning | Enabled | Performance | `Result<T>` struct size exceeds 32-byte threshold | ❌ |
| `RESULT003` | **Error** | Enabled | Usage | `ErrorBuilder.With*()` return value is discarded | ✅ Assign Return |
| `RESULT004` | Warning | Enabled | Performance | Closure allocation detected in Result pipeline | ✅ Use `TState` |
| `RESULT005` | Warning | Enabled | Performance | `Error.WithMetadata()` chained 3+ times consecutively | ❌ |
| `RESULT006` | Warning | Enabled | Performance | `ErrorBuilder.WithInnerError()` chained 2+ times consecutively | ❌ |
| `RESULT007` | Warning | Enabled | Reliability | Missing `ErrorEqualityComparer.Strict` in collection deduplication | ✅ Use Comparer |
| `RESULT008` | Warning | Enabled | Usage | `ResultEndpointFilter` used without `.Produces<T>()` | ❌ |
| `RESULT009` | Warning | Enabled | Security | `IncludeDescription = true` set without environment guard | ❌ |
| `RESULT010` | Warning | Enabled | Security | `Exception.Message` used in `ResultExceptionBehavior` | ❌ |
| `RESULT012` | Warning | Enabled | Usage | Method returns `default(Result)` or `default(Result<T>)` | ✅ Return Result |
| `RESULT013` | Warning | Enabled | Usage | Avoid implicit boolean conversion of `Result` or `Result<T>` | ✅ Use `.IsSuccess` / `.IsFailure` |
| `RESULT014` | Warning | Enabled | Reliability | Potentially uninitialized `default(Result)` evaluated in boolean condition | ❌ |
| `RESULT_OTEL_001` | Info | Enabled | Observability | `TraceOutcome()` called without `ResultMetrics` registered | ❌ |
| `RESULT_GEN_001` | Warning | Enabled | Usage | `[JsonSerializable(typeof(Result))]` has no effect for converter generation | ❌ |
| `RESULT_DOM_001` | Warning | Enabled | Usage | Invalid C# identifier, parameter type, or placeholder in `*.errors.json` | ❌ |
| `RESULT_DOM_002` | Warning | Enabled | Usage | Duplicate domain error factory method in `*.errors.json` | ❌ |
| `RESULT_DOM_003` | Warning | Enabled | Usage | Malformed, deeply nested, or oversized JSON in `*.errors.json` | ❌ |
| `RESULT_DOM_004` | Warning | Enabled | Usage | Unrecognized `type`, `severity`, or `retryability` value in `*.errors.json` | ❌ |
