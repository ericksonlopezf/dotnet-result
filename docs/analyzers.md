# Roslyn Diagnostic Analyzers & Source Generator Diagnostics Reference

`EricksonLopez.Result` ships **13 Roslyn diagnostic analyzers and 5 automated CodeFix providers** in `EricksonLopez.Result.Analyzers` (bundled automatically inside `EricksonLopez.Result`), plus **5 incremental source generator diagnostics** across `EricksonLopez.Result.Serialization.Generators` (bundled inside `EricksonLopez.Result.Serialization`) and `EricksonLopez.Result.DomainErrors.Generators`.

---

## Diagnostic Rules Summary

| Diagnostic ID | Package | Category | Default Severity | Summary | CodeFix |
|---|---|---|---:|---|---:|
| [`RESULT001`](#result001) | `Analyzers` | Performance | Warning | `Result<T>` envelope exceeds 32-byte value-copy budget | No |
| *`RESULT002`* | *Reserved* | *Historical* | — | *Retired pre-v2 prototype ID (superseded by `RESULT003`/`RESULT012`)* | — |
| [`RESULT003`](#result003) | `Analyzers` | Usage | **Error** | `ErrorBuilder` fluent method return value is discarded | Yes |
| [`RESULT004`](#result004) | `Analyzers` | Performance | Warning | Lambda captures outer state in `Result` / `Maybe` pipeline | Yes (`TState`) |
| [`RESULT005`](#result005) | `Analyzers` | Performance | Warning | Consecutive `Error.WithMetadata()` calls allocate intermediate dictionaries | No |
| [`RESULT006`](#result006) | `Analyzers` | Performance | Warning | Consecutive `ErrorBuilder.WithInnerError()` calls exhibit $O(n^2)$ copying | No |
| [`RESULT007`](#result007) | `Analyzers` | Reliability | Warning | `Error` hashed/deduplicated without `ErrorEqualityComparer.Strict` | Yes |
| [`RESULT008`](#result008) | `Analyzers` | Usage | Warning | `AddResultEndpointFilter()` used on `RouteHandlerBuilder` without `.Produces<T>()` / `.ProducesResult<T>()` | No |
| [`RESULT009`](#result009) | `Analyzers` | Security | Warning | `ResultHttpOptions.IncludeDescription = true` assigned without `IsDevelopment()` guard | No |
| [`RESULT010`](#result010) | `Analyzers` | Security | Warning | Raw `Exception.Message`, `StackTrace`, or `ToString()` passed in `ResultExceptionBehavior` | No |
| *`RESULT011`* | *Reserved* | *Historical* | — | *Retired pre-v3 prototype ID (merged into `RESULT013`/`RESULT014`)* | — |
| [`RESULT012`](#result012) | `Analyzers` | Usage | Warning | Returning uninitialized `default(Result)` / `new Result()` | Yes |
| [`RESULT013`](#result013) | `Analyzers` | Usage | Warning | Implicit boolean operator (`operator true`) used on `Result` in condition | Yes (`.IsSuccess`) |
| [`RESULT014`](#result014) | `Analyzers` | Reliability | Warning | Uninitialized or `default` `Result` evaluated in boolean condition | No |
| [`RESULT_OTEL_001`](#result_otel_001) | `Analyzers` | Observability | Info | `TraceOutcome` / `TraceOnFailure` / `TraceOnSuccess` called without `ResultMetrics` | No |
| [`RESULT_GEN_001`](#result_gen_001) | `Serialization.Generators` | Usage | Warning | `[JsonSerializable(typeof(Result))]` used where `Result<T>` converter generation applies | No |
| [`RESULT_DOM_001`](#result_dom_001) | `DomainErrors.Generators` | Usage | Warning | Invalid C# identifier or type in `*.errors.json` / `*.domainerrors.json` | No |
| [`RESULT_DOM_002`](#result_dom_002) | `DomainErrors.Generators` | Usage | Warning | Duplicate domain error factory method in configuration | No |
| [`RESULT_DOM_003`](#result_dom_003) | `DomainErrors.Generators` | Usage | Warning | Malformed JSON or oversized (`> 1 MB` / depth `> 32`) `*.errors.json` | No |
| [`RESULT_DOM_004`](#result_dom_004) | `DomainErrors.Generators` | Usage | Warning | Unrecognized `type`, `severity`, or `retryability` value in `*.errors.json` (fallback applied) | No |

---

## Analyzer Rule Details

### RESULT001

**`Result<T>` envelope exceeds 32-byte value-copy budget**

#### Cause
A method parameter, return type (including `Task<Result<T>>` and `ValueTask<Result<T>>`), field, or property declares `Result<T>` whose total 64-bit struct envelope size (`sizeof(T)` + discriminant + `Error?` reference + alignment) exceeds 32 bytes.

#### How to Fix
Wrap large value types in a heap-allocated `sealed record` or pass `in Result<T>` by readonly reference.

---

### RESULT003

**`ErrorBuilder` fluent method return value is discarded**

#### Cause
`ErrorBuilder` is a `readonly struct`; every `With*` method returns a mutated copy. Discarding the return value silently loses the configured property.

#### How to Fix
Chain the `With*` call or assign the returned `ErrorBuilder` back to a writable local variable (`builder = builder.WithSeverity(ErrorSeverity.Warning);`).

---

### RESULT004

**Lambda captures outer variables or `this` in `Result` / `Maybe` pipeline**

#### Cause
A delegate passed to synchronous or asynchronous `Map`, `Bind`, `Tap`, `Ensure`, `Match`, `Recover`, or `Result.ValidateAll` captures local variables, parameters, or `this`, allocating a closure object on every invocation.

#### How to Fix
Use the companion `TState` overload (or apply the `RESULT004` CodeFix to rewrite single or multi-variable captures into a `static` lambda with `TState` / `ValueTuple` state):

```csharp
// ❌ Triggers RESULT004 (closure allocation):
var mapped = result.Map(x => x + offset);

// ✅ Zero-allocation TState overload:
var mapped = result.Map(offset, static (state, x) => x + state);
```

---

### RESULT005

**Avoid chaining consecutive `Error.WithMetadata()` calls**

#### Cause
Each `Error.WithMetadata(key, value)` call on an already-built `Error` clones the immutable metadata dictionary.

#### How to Fix
Populate metadata via `Error.Create(code, description).WithMetadata(...)` before `.Build()`, or pass a batch `IReadOnlyDictionary<string, object>` to `error.WithMetadata(entries)`.

---

### RESULT006

**Avoid chaining consecutive `ErrorBuilder.WithInnerError()` calls**

#### Cause
Repeated single-item `WithInnerError` calls copy the underlying `ImmutableArray<Error>` buffer ($O(n^2)$ across $n$ items).

#### How to Fix
Pass all inner errors in a single `WithInnerErrors(errors)` call.

---

### RESULT007

**Missing `ErrorEqualityComparer.Strict` in collection or LINQ deduplication**

#### Cause
`HashSet<Error>`, `Dictionary<Error, TValue>`, `ImmutableHashSet<Error>`, `FrozenSet<Error>`, or LINQ `Distinct` / `GroupBy` / `ToHashSet` / `ToDictionary` is invoked over `Error` keys without an explicit `IEqualityComparer<Error>`.

#### Rationale
`Error.Equals` compares semantic domain identity (`Code`, `Description`, `Type`, `Severity`, `Retryability`, `InnerErrors`) and ignores request-scoped `TraceId`, `CorrelationId`, and `Metadata`. Pass `ErrorEqualityComparer.Strict` when full diagnostic equality is required.

---

### RESULT008

**`ResultEndpointFilter` hides OpenAPI payload schema without explicit `.Produces<T>()` or `.ProducesResult<T>()`**

#### Cause
`AddResultEndpointFilter()` is attached to a Minimal API `RouteHandlerBuilder` returning `Result<T>` without `.Produces<T>()` or `.ProducesResult<T>()`. (`RouteGroupBuilder` registrations are exempt so individual endpoints can declare their own response schemas.)

---

### RESULT009

**`ResultHttpOptions.IncludeDescription = true` set without environment guard**

#### Cause
`options.IncludeDescription = true` is assigned unconditionally outside an `IsDevelopment()` or `IsEnvironment("Development")` guard. Prefer `options.IncludeDescriptionInDevelopment(builder.Environment)`.

---

### RESULT010

**Avoid exposing raw `Exception` messages or stack traces in `ResultExceptionBehavior`**

#### Cause
A custom `errorFactory` supplied to `AddResultExceptionBehavior(...)` or `new ResultExceptionBehavior<TRequest, TResponse>(...)` passes `ex.Message`, `ex.StackTrace`, or `ex.ToString()` into an `Error`.

---

### RESULT012

**Avoid returning uninitialized `default(Result)` or `new Result()`**

#### Cause
A method, lambda, ternary arm, or `switch` expression returning `Result`, `Result<T>`, or `Result<T, TError>` returns `default` or `new Result()`. Always construct initialized outcomes via `Result.Success(...)` or `Result.Failure(...)`.

---

### RESULT013

**Avoid implicit boolean conversion of `Result` in condition contexts**

#### Cause
An initialized `Result` or `Result<T>` expression is evaluated directly as a boolean condition (`if (result)`). Explicitly check `result.IsSuccess` or `result.IsFailure`.

---

### RESULT014

**Potentially uninitialized `Result` evaluated in boolean condition**

#### Cause
`default(Result)`, `new Result()`, or a local `Result` / `Result<T>` variable with a `default` assignment path reaches a boolean condition (`if (r)`), where both `operator true` and `IsFailure` evaluate to `false`.

---

### RESULT_OTEL_001

**`TraceOutcome` / `TraceOnFailure` / `TraceOnSuccess` called without `ResultMetrics` instance**

#### Cause
An OpenTelemetry `Activity` tracing extension is invoked without passing the DI-managed `ResultMetrics` service, recording span tags without incrementing `Meter` counters.

---

## Source Generator Diagnostics

### RESULT_GEN_001

**`[JsonSerializable(typeof(Result))]` does not require a generated generic `Result<T>` converter**

#### Cause
`ResultJsonConverterGenerator` emits `ResultOfTJsonConverter<T>` registrations for closed `[JsonSerializable(typeof(Result<T>))]` attributes; non-generic `Result` and `Error` are handled by `ResultJsonConverter` and `ErrorJsonConverter` (automatically included in `Add{ContextName}ResultConverters()` and `ResultJsonSerializerContext.Default`).

---

### RESULT_DOM_001

**Invalid C# identifier or error definition in `*.errors.json`**

#### Cause
An entry in `*.errors.json` or `*.domainerrors.json` declares an invalid `namespace`, `className`, factory method `name`, parameter type, or mismatched `{N}` format placeholder, or is missing required `code`/`message` fields.

---

### RESULT_DOM_002

**Duplicate domain error factory method in `*.errors.json`**

#### Cause
Two entries within the same generated domain error class resolve to duplicate factory method signatures and the duplicate entry is skipped.

---

### RESULT_DOM_003

**Malformed, deeply nested, or oversized `*.errors.json`**

#### Cause
An additional file matching `*.errors.json` or `*.domainerrors.json` fails RFC 8259 JSON parsing, exceeds the 1 MB file size limit, or exceeds 32 levels of JSON nesting.

---

### RESULT_DOM_004

**Unrecognized `type`, `severity`, or `retryability` in `*.errors.json`**

#### Cause
An error entry specifies an unrecognized enum string for `type`, `severity`, or `retryability`. Compilation succeeds using the documented safe default (`ErrorType.Failure`, `ErrorSeverity.Error`, or `ErrorRetryability.NotApplicable`) while emitting a warning so typos in `*.errors.json` are surfaced immediately.
