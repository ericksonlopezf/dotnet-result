# API Reference (Microsoft Learn Style)

> **Namespace Root:** `EricksonLopez.Result` | **Assemblies:** All 20 packages in `EricksonLopez.Result.slnx` | **Target Frameworks:** `.NET 10.0 LTS` (`net10.0`), `.NET Standard 2.0` (`netstandard2.0` for Roslyn components)

Exhaustive technical reference for the public API surface of the `EricksonLopez.Result` ecosystem. Every signature below matches the Roslyn AST of `src/` and is verified in `samples/EricksonLopez.Result.Showcase`.

---

## Index of Documented Public APIs

1. [`EricksonLopez.Result.Result.Success`](#ericksonlopezresultresultsuccess)
2. [`EricksonLopez.Result.Result.Failure`](#ericksonlopezresultresultfailure)
3. [`EricksonLopez.Result.Result.Combine`](#ericksonlopezresultresultcombine)
4. [`EricksonLopez.Result.Result.ValidateAll`](#ericksonlopezresultresultvalidateall)
5. [`EricksonLopez.Result.Result.Try`](#ericksonlopezresultresulttry)
6. [`EricksonLopez.Result.Result<TValue>.Map`](#ericksonlopezresultresulttvaluemap)
7. [`EricksonLopez.Result.Result<TValue>.Bind`](#ericksonlopezresultresulttvaluebind)
8. [`EricksonLopez.Result.Result<TValue>.Ensure`](#ericksonlopezresultresulttvalueensure)
9. [`EricksonLopez.Result.Result<TValue>.Recover`](#ericksonlopezresultresulttvaluerecover)
10. [`EricksonLopez.Result.Result<TValue>.Match`](#ericksonlopezresultresulttvaluematch)
11. [`EricksonLopez.Result.Error.Sentinel`](#ericksonlopezresulterrorsentinel)
12. [`EricksonLopez.Result.Error.Create`](#ericksonlopezresulterrorcreate)
13. [`EricksonLopez.Result.IResultOutcome.TryGetRawValue`](#ericksonlopezresultiresultoutcometrygetrawvalue)
14. [`EricksonLopez.Result.IResultFactory<TSelf>.CreateFailure`](#ericksonlopezresultiresultfactorytselfcreatefailure)
15. [`EricksonLopez.Result.Generic.Result<TValue, TError>.Success`](#ericksonlopezresultgenericresulttvalue-terrorsuccess)
16. [`EricksonLopez.Result.Maybe.Maybe<T>.MapOptional`](#ericksonlopezresultmaybemaybetmapoptional)
17. [`EricksonLopez.Result.AspNetCore.ResultHttpExtensions.ToHttpResult`](#ericksonlopezresultaspnetcoreresulthttpextensionstohttpresult)
18. [`EricksonLopez.Result.AspNetCore.ResultMvcExtensions.ToActionResult`](#ericksonlopezresultaspnetcoreresultmvcextensionstoactionresult)
19. [`EricksonLopez.Result.AspNetCore.ProblemDetailsExceptionHandler.TryHandleAsync`](#ericksonlopezresultaspnetcoreproblemdetailsexceptionhandlertryhandleasync)
20. [`EricksonLopez.Result.OpenApi.ResultOpenApiExtensions.ProducesResult`](#ericksonlopezresultopenapiresultopenapiextensionsproducesresult)
21. [`EricksonLopez.Result.EntityFrameworkCore.EntityFrameworkResultExtensions.SaveChangesAsyncToResult`](#ericksonlopezresultentityframeworkcoreentityframeworkresultextensionssavechangesasynctoresult)
22. [`EricksonLopez.Result.FluentValidation.SecurityValidationExtensions.MustBePublicHttpsOrHttpUrl`](#ericksonlopezresultfluentvalidationsecurityvalidationextensionsmustbepublichttpsorhttpurl)
23. [`EricksonLopez.Result.MediatR.ResultExceptionBehavior<TRequest, TResponse>.Handle`](#ericksonlopezresultmediatrresultexceptionbehaviortrequest-tresponsehandle)
24. [`EricksonLopez.Result.Polly.ResultResilienceStrategyBuilderExtensions.AddResultCircuitBreaker`](#ericksonlopezresultpollyresultresiliencestrategybuilderextensionsaddresultcircuitbreaker)
25. [`EricksonLopez.Result.MassTransit.ResultConsumeFilter<TMessage>.Send`](#ericksonlopezresultmasstransitresultconsumefiltertmessagesend)
26. [`EricksonLopez.Result.OpenTelemetry.ResultActivityExtensions.TraceOutcome`](#ericksonlopezresultopentelemetryresultactivityextensionstraceoutcome)
27. [`EricksonLopez.Result.Serialization.Generators.ResultJsonConverterGenerator.Initialize`](#ericksonlopezresultserializationgeneratorsresultjsonconvertergeneratorinitialize)
28. [`EricksonLopez.Result.Testing.ResultAssertions.ShouldBeSuccess`](#ericksonlopezresulttestingresultassertionsshouldbesuccess)
29. [`EricksonLopez.Result.Dapr.DaprResultStateExtensions.GetStateAndETagWithResultAsync`](#ericksonlopezresultdaprdaprresultstateextensionsgetstateandetagwithresultasync)
30. [`EricksonLopez.Result.Dapr.DaprResultPubSubExtensions.ToDaprTopicResult`](#ericksonlopezresultdaprdaprresultpubsubextensionstodaprtopicresult)
31. [`EricksonLopez.Result.Grpc.GrpcErrorMapper.ToRpcException`](#ericksonlopezresultgrpcgrpcerrormappertorpcexception)
32. [`EricksonLopez.Result.DomainErrors.Generators.DomainErrorsGenerator.Initialize`](#ericksonlopezresultdomainerrorsgeneratorsdomainerrorsgeneratorinitialize)

---

## `EricksonLopez.Result.Result.Success`

### 1. Signature
```csharp
public static Result Success();
public static Result<TValue> Success<TValue>(TValue value);
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `value` | `TValue` | Payload encapsulated in the generic success envelope (`Success<TValue>` overload only). | Must satisfy `TValue` type constraints; `null` permitted when `TValue` is nullable. | Required |

### 3. Returns
`Result` or `Result<TValue>` readonly struct with `IsSuccess == true`, `IsFailure == false`, and `IsUninitialized == false`.

### 4. Exceptions & Failure Contracts
- **Guard Exceptions**: None. Does not throw for valid values (including `null` when `TValue` is nullable).
- **Failure Contracts**: Represents the success rail; does not produce an `Error`.

### 5. Remarks
Value-type stack/register representation guarantees 0 bytes of GC heap allocation for the envelope itself and full thread-safety.

### 6. Basic Example
```csharp
using EricksonLopez.Result;

Result ok = Result.Success();
Result<int> count = Result.Success(42);
```

### 7. Advanced Example
```csharp
using System;
using EricksonLopez.Result;

public sealed class OrderHandler
{
    public Result<Guid> PlaceOrder(decimal amount) =>
        amount > 0m
            ? Result.Success(Guid.NewGuid())
            : Error.Validation("Order.Amount", "Amount must be positive.");
}
```

### 8. Best Practices
- Use `Result.Success()` for command/mutation operations without return payloads and `Result.Success<TValue>(value)` (or implicit conversion) when returning DTOs or entities.

### 9. Performance Profile
- **Time Complexity**: $O(1)$ (~0.3 ns).
- **Heap Allocation**: 0 bytes for the `Result` / `Result<TValue>` envelope.

### 10. Common Errors
- Returning `default(Result)` instead of `Result.Success()`, which yields `IsUninitialized == true` and triggers `RESULT012`.

### 11. When to Use
- Concluding any domain, application, or infrastructure operation successfully.

### 12. When NOT to Use
- When absence of a lookup item is normal and not a failure; use `Maybe<T>.None` from `EricksonLopez.Result.Maybe`.

---

## `EricksonLopez.Result.Result.Failure`

### 1. Signature
```csharp
public static Result Failure(Error error);
public static Result<TValue> Failure<TValue>(Error error);
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `error` | `Error` | Structured domain or operational `Error` instance wrapped by the failure envelope. | Must be non-null (`ArgumentNullException`). | Required |

### 3. Returns
`Result` or `Result<TValue>` readonly struct with `IsFailure == true`, `IsSuccess == false`, and `IsUninitialized == false`.

### 4. Exceptions & Failure Contracts
- **Guard Exceptions**: Throws `ArgumentNullException` if `error` is `null`.
- **Failure Contracts**: Encapsulates expected domain, validation, conflict, or infrastructure failures cleanly as values.

### 5. Remarks
Immutable and thread-safe. Combining `Error.Sentinel(...)` with `Result.Failure` avoids heap allocations on repeated failure paths.

### 6. Basic Example
```csharp
using EricksonLopez.Result;

Result failed = Result.Failure(Error.NotFound("Order.NotFound", "Order does not exist."));
```

### 7. Advanced Example
```csharp
using EricksonLopez.Result;

Result<string> expired = AuthService.RejectExpired();

public static class AuthErrors
{
    public static readonly Error TokenExpired =
        Error.Sentinel("Auth.Expired", "Token expired.", ErrorType.Unauthorized, ErrorSeverity.Warning);
}

public static class AuthService
{
    public static Result<string> RejectExpired() => Result.Failure<string>(AuthErrors.TokenExpired);
}
```

### 8. Best Practices
- Prefer `Error.Sentinel(...)` for reusable constant failures and semantic factories (`Error.Validation`, `Error.NotFound`, `Error.Conflict`) for contextual failures.

### 9. Performance Profile
- **Time Complexity**: $O(1)$.
- **Heap Allocation**: 0 bytes for the `Result` envelope; 0 bytes additional when reusing `Error.Sentinel`.

### 10. Common Errors
- Passing `null!` as `error` or accessing `.Value` on the returned failure result (`InvalidOperationException`).

### 11. When to Use
- Reporting any expected domain invariant violation, validation error, or handled operational failure.

### 12. When NOT to Use
- Unrecoverable programmer bugs (null arguments, corrupted invariants); throw guard exceptions such as `ArgumentNullException` instead.

---

## `EricksonLopez.Result.Result.Combine`

### 1. Signature
```csharp
public static Result Combine(params ReadOnlySpan<Result> results);
public static Result Combine(params Result[] results);
public static Result Combine(IEnumerable<Result> results);
public static Result<IReadOnlyList<T>> Combine<T>(params ReadOnlySpan<Result<T>> results);
public static Result<IReadOnlyList<T>> Combine<T>(params Result<T>[] results);
public static Result<IReadOnlyList<T>> Combine<T>(IEnumerable<Result<T>> results);
public static Result<(T1, T2)> Combine<T1, T2>(in Result<T1> r1, in Result<T2> r2);
public static Result<(T1, T2, T3)> Combine<T1, T2, T3>(in Result<T1> r1, in Result<T2> r2, in Result<T3> r3);
public static Result<(T1, T2, T3, T4)> Combine<T1, T2, T3, T4>(in Result<T1> r1, in Result<T2> r2, in Result<T3> r3, in Result<T4> r4);
public static Result<(T1, T2, T3, T4, T5)> Combine<T1, T2, T3, T4, T5>(in Result<T1> r1, in Result<T2> r2, in Result<T3> r3, in Result<T4> r4, in Result<T5> r5);
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `results` / `r1..r5` | `ReadOnlySpan<Result>`, `Result[]`, `IEnumerable<Result>`, or `in Result<Ti>` | Result instances to aggregate into a unified outcome. | Collection must be non-null (`ArgumentNullException`); no operand may be `IsUninitialized` (`InvalidOperationException`). | Required |

### 3. Returns
`Result`, `Result<IReadOnlyList<T>>`, or `Result<(T1, ...)>` containing all values on full success, the single `Error` if one failed, or a combined `Error` (`WellKnownErrors.CombinedFailuresCode`) if multiple failed.

### 4. Exceptions & Failure Contracts
- **Guard Exceptions**: Throws `ArgumentNullException` on null enumerables/arrays and `InvalidOperationException` if any operand is `IsUninitialized`.
- **Failure Contracts**: Aggregates all failing errors into `Error.InnerErrors`.

### 5. Remarks
Uses `ArrayPool<Error>` internally so 0-error and 1-error paths avoid intermediate list allocations.

### 6. Basic Example
```csharp
using EricksonLopez.Result;

Result<(int Id, string Name)> combined = Result.Combine(Result.Success(1), Result.Success("Alice"));
```

### 7. Advanced Example
```csharp
using System.Collections.Generic;
using EricksonLopez.Result;

IEnumerable<Result<int>> batch = [Result.Success(10), Result.Success(20)];
Result<IReadOnlyList<int>> totals = Result.Combine(batch);
```

### 8. Best Practices
- Use the `in Result<Ti>` tuple overloads for 2–5 heterogeneous dependencies to avoid boxing or array allocations.

### 9. Performance Profile
- **Time Complexity**: $O(n)$ over the input count.
- **Heap Allocation**: Pooled `ArrayPool<Error>` scratch buffer; 0 bytes extra on 0-error or 1-error non-generic paths.

### 10. Common Errors
- Passing `default(Result)` inside an array to `Combine`, which throws `InvalidOperationException`.

### 11. When to Use
- Joining independent parallel or sequential `Result` values before constructing an aggregate.

### 12. When NOT to Use
- When you want to run rule predicates lazily against an input model; use `Result.ValidateAll`.

---

## `EricksonLopez.Result.Result.ValidateAll`

### 1. Signature
```csharp
public static Result ValidateAll(params ReadOnlySpan<Func<Result>> validators);
public static Result<T> ValidateAll<T>(T value, params ReadOnlySpan<Func<T, Result>> validators);
public static Result ValidateAll(params Func<Result>[] validators);
public static Result<T> ValidateAll<T>(T value, params Func<T, Result>[] validators);
public static Task<Result> ValidateAllAsync(IReadOnlyList<Func<CancellationToken, Task<Result>>> validators, CancellationToken cancellationToken = default);
public static Task<Result<T>> ValidateAllAsync<T>(T value, IReadOnlyList<Func<T, CancellationToken, Task<Result>>> validators, CancellationToken cancellationToken = default);
public static ValueTask<Result> ValidateAllAsync(IReadOnlyList<Func<CancellationToken, ValueTask<Result>>> validators, CancellationToken cancellationToken = default);
public static ValueTask<Result<T>> ValidateAllAsync<T>(T value, IReadOnlyList<Func<T, CancellationToken, ValueTask<Result>>> validators, CancellationToken cancellationToken = default);
public static Task<Result> ValidateAllParallelAsync(IReadOnlyList<Func<CancellationToken, Task<Result>>> validators, CancellationToken cancellationToken = default);
public static Task<Result<T>> ValidateAllParallelAsync<T>(T value, IReadOnlyList<Func<T, CancellationToken, Task<Result>>> validators, CancellationToken cancellationToken = default);
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `value` | `T` | Input value passed to each validator delegate. | Forwarded as-is to every validator rule. | Required (`T` overload) |
| `validators` | `ReadOnlySpan<Func<...>>`, `Func<...>[]`, or `IReadOnlyList<...>` | Rule delegates returning `Result` outcomes. | Collection and every element delegate must be non-null (`ArgumentNullException`). | Required |
| `cancellationToken` | `CancellationToken` | Cooperative cancellation token forwarded to async validators. | Rethrows `OperationCanceledException` when canceled. | `default` |

### 3. Returns
`Result` or `Result<T>` carrying `value` on full success or an aggregated validation `Error` when 1+ rules fail.

### 4. Exceptions & Failure Contracts
- **Guard Exceptions**: Throws `ArgumentNullException` if `validators` or any element is `null`; throws `OperationCanceledException` when canceled.
- **Failure Contracts**: Accumulates every rule violation without short-circuiting.

### 5. Remarks
Uses `ArrayPool<Error>` for intermediate error storage and preserves cooperative `CancellationToken` semantics.

### 6. Basic Example
```csharp
using EricksonLopez.Result;

Result<int> validated = Result.ValidateAll(
    25,
    static age => age >= 18 ? Result.Success() : Error.Validation("Age.Min", "Must be 18+."));
```

### 7. Advanced Example
```csharp
using System.Threading;
using System.Threading.Tasks;
using EricksonLopez.Result;

Task<Result<string>> task = Result.ValidateAllParallelAsync(
    "ORD-100",
    [static (id, ct) => Task.FromResult(id.StartsWith("ORD-") ? Result.Success() : Error.Validation("Order.Id", "Invalid ID"))],
    CancellationToken.None);
```

### 8. Best Practices
- Use `static` lambdas in `ValidateAll` rules to eliminate closure allocations.

### 9. Performance Profile
- **Time Complexity**: $O(n)$ sequential or parallel fan-out over validators.
- **Heap Allocation**: Pooled `ArrayPool<Error>` buffer; 0 bytes when all rules succeed with `static` delegates.

### 10. Common Errors
- Passing `null` elements inside `validators`, or sharing non-thread-safe `DbContext` instances across `ValidateAllParallelAsync`.

### 11. When to Use
- Accumulating all field and invariant validation failures in one pass.

### 12. When NOT to Use
- Complex multi-property object graphs with nested collections; use `FluentValidation` with `ValidateToResult`.

---

## `EricksonLopez.Result.Result.Try`

### 1. Signature
```csharp
public static Result Try(Action action, Func<Exception, Error> errorHandler);
public static Result Try<TState>(TState state, Action action, Func<TState, Exception, Error> errorHandler);
public static Result Try<TState>(TState state, Action<TState> action, Func<TState, Exception, Error> errorHandler);
public static Result<T> Try<T>(Func<T> func, Func<Exception, Error> errorHandler);
public static Result<T> Try<TState, T>(TState state, Func<T> func, Func<TState, Exception, Error> errorHandler);
public static Result<T> Try<TState, T>(TState state, Func<TState, T> func, Func<TState, Exception, Error> errorHandler);
public static Task<Result> TryAsync(Func<Task> action, Func<Exception, Error> errorHandler);
public static Task<Result> TryAsync(Func<CancellationToken, Task> action, Func<Exception, Error> errorHandler, CancellationToken cancellationToken = default);
public static Task<Result<T>> TryAsync<T>(Func<Task<T>> func, Func<Exception, Error> errorHandler);
public static Task<Result<T>> TryAsync<T>(Func<CancellationToken, Task<T>> func, Func<Exception, Error> errorHandler, CancellationToken cancellationToken = default);
public static ValueTask<Result> TryAsyncValue(Func<ValueTask> action, Func<Exception, Error> errorHandler);
public static ValueTask<Result> TryAsyncValue(Func<CancellationToken, ValueTask> action, Func<Exception, Error> errorHandler, CancellationToken cancellationToken = default);
public static ValueTask<Result<T>> TryAsyncValue<T>(Func<ValueTask<T>> func, Func<Exception, Error> errorHandler);
public static ValueTask<Result<T>> TryAsyncValue<T>(Func<CancellationToken, ValueTask<T>> func, Func<Exception, Error> errorHandler, CancellationToken cancellationToken = default);
public static ValueTask<Result<T>> TryAsyncValue<TState, T>(TState state, Func<ValueTask<T>> func, Func<TState, Exception, Error> errorHandler);
public static ValueTask<Result<T>> TryAsyncValue<TState, T>(TState state, Func<CancellationToken, ValueTask<T>> func, Func<TState, Exception, Error> errorHandler, CancellationToken cancellationToken = default);
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `state` | `TState` | Allocation-free state passed into `static` delegates. | Forwarded without closure allocation (`TState` overloads). | Required (`TState` overload) |
| `action` / `func` | `Action`, `Func<...>`, `Func<Task*>`, or `Func<ValueTask*>` | Throwing operation wrapped at an external exception boundary. | Must be non-null (`ArgumentNullException`). | Required |
| `errorHandler` | `Func<Exception, Error>` or `Func<TState, Exception, Error>` | Non-cancellation exception-to-`Error` translator. | Must be non-null (`ArgumentNullException`) and return a non-null `Error`. | Required |
| `cancellationToken` | `CancellationToken` | Cooperative cancellation token forwarded to async delegates. | Rethrows `OperationCanceledException` without invoking `errorHandler`. | `default` |

### 3. Returns
`Result`, `Result<T>`, `Task<Result*>`, or `ValueTask<Result*>` wrapping the return value or the mapped `Error`.

### 4. Exceptions & Failure Contracts
- **Guard Exceptions**: Throws `ArgumentNullException` for null delegates; rethrows `OperationCanceledException` when cancellation is requested.
- **Failure Contracts**: Non-cancellation exceptions are converted via `errorHandler` into `Result.Failure`.

### 5. Remarks
Never swallows `OperationCanceledException` when `cancellationToken` is canceled.

### 6. Basic Example
```csharp
using System;
using EricksonLopez.Result;

Result<int> parsed = Result.Try(
    static () => int.Parse("42"),
    static _ => Error.Validation("Parse.Failed", "Input could not be parsed as an integer."));
```

### 7. Advanced Example
```csharp
using System.Threading;
using System.Threading.Tasks;
using EricksonLopez.Result;

ValueTask<Result<int>> vt = Result.TryAsyncValue(
    state: "42",
    func: static (ct) => ValueTask.FromResult(42),
    errorHandler: static (s, _) => Error.Failure("Try.Failed", $"Input '{s}' failed processing."),
    cancellationToken: CancellationToken.None);
```

### 8. Best Practices
- Use `Try` / `TryAsync` / `TryAsyncValue` strictly at I/O or third-party boundaries, not around normal validation logic.

### 9. Performance Profile
- **Time Complexity**: $O(1)$ wrapper overhead; 0 closure allocations with `TState` overloads.

### 10. Common Errors
- Returning raw `ex.Message` directly to public HTTP responses without sanitization.

### 11. When to Use
- Wrapping BCL/third-party APIs that signal expected errors via exceptions (parsing, file I/O, HTTP calls).

### 12. When NOT to Use
- Inside EF Core `DbContext` calls; prefer `EntityFrameworkResultExtensions` which map concurrency conflicts specifically.

---

## `EricksonLopez.Result.Result<TValue>.Map`

### 1. Signature
```csharp
public Result<TNext> Map<TNext>(Func<TValue, TNext> mapper);
public Result<TNext> Map<TState, TNext>(TState state, Func<TState, TValue, TNext> mapper);
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `state` | `TState` | Explicit state parameter avoiding closure allocations (`RESULT004`). | Forwarded directly to `mapper` (`TState` overload). | Required (`TState` overload) |
| `mapper` | `Func<TValue, TNext>` or `Func<TState, TValue, TNext>` | Pure projection delegate executed only when `IsSuccess`. | Must be non-null (`ArgumentNullException`); receiver must not be `IsUninitialized`. | Required |

### 3. Returns
`Result<TNext>` carrying the projected value if successful, or the original `Error` unchanged on failure.

### 4. Exceptions & Failure Contracts
- **Guard Exceptions**: Throws `InvalidOperationException` if invoked on `default(Result<TValue>)` (`IsUninitialized`); throws `ArgumentNullException` if `mapper` is `null`.
- **Failure Contracts**: Short-circuits on `IsFailure` without invoking `mapper`.

### 5. Remarks
Companion `in`-parameter overloads in `ResultSyncExtensions` eliminate struct copying for large `TValue`, and `ResultExtensions` adds `Task`/`ValueTask` async chaining.

### 6. Basic Example
```csharp
using EricksonLopez.Result;

Result<string> text = Result.Success(42).Map(static x => x.ToString());
```

### 7. Advanced Example
```csharp
using EricksonLopez.Result;

Result<string> labeled = Result.Success(100)
    .Map("USD", static (currency, amount) => $"{amount} {currency}");
```

### 8. Best Practices
- Use the `TState` overload with `static` lambdas whenever outer variables are needed (`RESULT004`).

### 9. Performance Profile
- **Time Complexity**: $O(1)$ plus `mapper`.
- **Heap Allocation**: 0 bytes on `TState` + `static` lambda paths.

### 10. Common Errors
- Returning `Result<TNext>` inside `Map` (producing `Result<Result<TNext>>`); use `.Bind()` for monadic flattening.

### 11. When to Use
- Transforming a success payload synchronously into another type (e.g., entity to DTO).

### 12. When NOT to Use
- When the transformation itself can fail and returns a `Result<TNext>`; use `Bind`.

---

## `EricksonLopez.Result.Result<TValue>.Bind`

### 1. Signature
```csharp
public Result<TNext> Bind<TNext>(Func<TValue, Result<TNext>> bind);
public Result<TNext> Bind<TState, TNext>(TState state, Func<TState, TValue, Result<TNext>> bind);
public Result Bind(Func<TValue, Result> bind);
public Result Bind<TState>(TState state, Func<TState, TValue, Result> bind);
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `state` | `TState` | Explicit state parameter avoiding closure allocations. | Forwarded directly to `bind` (`TState` overload). | Required (`TState` overload) |
| `bind` | `Func<TValue, Result<TNext>>`, `Func<TState, TValue, Result<TNext>>`, `Func<TValue, Result>`, or `Func<TState, TValue, Result>` | Fallible continuation delegate executed only when `IsSuccess`. | Must be non-null (`ArgumentNullException`); receiver must not be `IsUninitialized`. | Required |

### 3. Returns
Flattened `Result<TNext>` or `Result` preserving the first failure in the chain.

### 4. Exceptions & Failure Contracts
- **Guard Exceptions**: Throws `InvalidOperationException` on `IsUninitialized`; throws `ArgumentNullException` if `bind` is `null`.
- **Failure Contracts**: Short-circuits immediately if the receiver is already `IsFailure`.

### 5. Remarks
Also exposed as `ResultExtensions.Bind` on `Task<Result*>` / `ValueTask<Result*>` and `ResultSyncExtensions.Bind` (`in` receiver).

### 6. Basic Example
```csharp
using EricksonLopez.Result;

Result<int> parsed = Result.Success("42").Bind(static s => int.TryParse(s, out int v) ? Result.Success(v) : Error.Validation("Int.Parse", "Invalid int"));
```

### 7. Advanced Example
```csharp
using System.Threading;
using System.Threading.Tasks;
using EricksonLopez.Result;

Task<Result<string>> chain = Task.FromResult(Result.Success(10))
    .Bind(static (id, ct) => Task.FromResult(Result.Success($"Order-{id}")), CancellationToken.None);
```

### 8. Best Practices
- Chain dependent fallible operations sequentially with `.Bind()` or LINQ `from ... in ... select`.

### 9. Performance Profile
- **Time Complexity**: $O(1)$ plus `bind`.
- **Heap Allocation**: 0 bytes with `TState` + `static` delegates.

### 10. Common Errors
- Using `.Map()` instead of `.Bind()` when calling a method that returns `Result<T>`.

### 11. When to Use
- Composing multi-step workflows where any step may return a failure `Result`.

### 12. When NOT to Use
- When the step cannot fail; use `.Map()`.

---

## `EricksonLopez.Result.Result<TValue>.Ensure`

### 1. Signature
```csharp
public Result<TValue> Ensure(Func<TValue, bool> predicate, Error error);
public Result<TValue> Ensure<TState>(TState state, Func<TState, TValue, bool> predicate, Error error);
public Result<TValue> Ensure(Func<TValue, bool> predicate, Func<Error> errorFactory);
public Result<TValue> Ensure<TState>(TState state, Func<TState, TValue, bool> predicate, Func<Error> errorFactory);
public Result<TValue> Ensure(Func<TValue, bool> predicate, Func<TValue, Error> errorFactory);
public Result<TValue> Ensure<TState>(TState state, Func<TState, TValue, bool> predicate, Func<TState, TValue, Error> errorFactory);
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `state` | `TState` | Explicit state forwarded to `predicate` and `errorFactory`. | Passed without closure allocation (`TState` overloads). | Required (`TState` overload) |
| `predicate` | `Func<TValue, bool>` or `Func<TState, TValue, bool>` | Domain invariant check evaluated when `IsSuccess`. | Must be non-null (`ArgumentNullException`); receiver must not be `IsUninitialized`. | Required |
| `error` / `errorFactory` | `Error` or `Func<...>` | Pre-allocated error or lazy factory evaluated when `predicate` returns `false`. | Must be non-null (`ArgumentNullException`) and produce a non-null `Error`. | Required |

### 3. Returns
Original `Result<TValue>` if `predicate` returns `true`, or `Result.Failure<TValue>(error)` if `false`.

### 4. Exceptions & Failure Contracts
- **Guard Exceptions**: Throws `InvalidOperationException` on `IsUninitialized`; throws `ArgumentNullException` if `predicate` or `error`/`errorFactory` is `null`.
- **Failure Contracts**: Converts predicate failure into `IsFailure`.

### 5. Remarks
Lazy `errorFactory` overloads avoid allocating contextual `Error` objects on the happy path.

### 6. Basic Example
```csharp
using EricksonLopez.Result;

Result<int> positive = Result.Success(5).Ensure(static x => x > 0, Error.Validation("Val.Pos", "Must be > 0"));
```

### 7. Advanced Example
```csharp
using EricksonLopez.Result;

Result<int> bounded = Result.Success(150).Ensure(
    state: 100,
    predicate: static (max, val) => val <= max,
    errorFactory: static (max, val) => Error.Validation("Val.Max", $"{val} exceeds {max}."));
```

### 8. Best Practices
- Use lazy `Func<TValue, Error>` or `Error.Sentinel(...)` so passing checks allocate zero bytes.

### 9. Performance Profile
- **Time Complexity**: $O(1)$ plus `predicate`.
- **Heap Allocation**: 0 bytes on success when using `TState` + lazy factory or `Error.Sentinel`.

### 10. Common Errors
- Eagerly calling `Error.Validation("Code", $"...")` before `Ensure` when a lazy factory `() => Error.Validation(...)` would skip string interpolation on success.

### 11. When to Use
- Enforcing domain invariants inline in a Railway-Oriented pipeline.

### 12. When NOT to Use
- Accumulating multiple errors simultaneously; use `Result.ValidateAll`.

---

## `EricksonLopez.Result.Result<TValue>.Recover`

### 1. Signature
```csharp
public Result<TValue> Recover(Func<Error, Result<TValue>> recovery);
public Result<TValue> Recover<TState>(TState state, Func<TState, Error, Result<TValue>> recovery);
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `state` | `TState` | Explicit state forwarded to `recovery`. | Passed without closure allocation (`TState` overload). | Required (`TState` overload) |
| `recovery` | `Func<Error, Result<TValue>>` or `Func<TState, Error, Result<TValue>>` | Fallback strategy invoked only when `IsFailure`. | Must be non-null (`ArgumentNullException`); receiver must not be `IsUninitialized`. | Required |

### 3. Returns
Original `Result<TValue>` if `IsSuccess`, or the recovery result if `IsFailure`.

### 4. Exceptions & Failure Contracts
- **Guard Exceptions**: Throws `InvalidOperationException` on `IsUninitialized`; throws `ArgumentNullException` if `recovery` is `null`.
- **Failure Contracts**: May transition from `Failure` back to `Success`, or emit a replacement failure.

### 5. Remarks
Skipped completely on the success path.

### 6. Basic Example
```csharp
using EricksonLopez.Result;

Result<string> recovered = Result.Failure<string>(Error.NotFound("Cache.Miss", "Miss"))
    .Recover(static _ => Result.Success("fallback-value"));
```

### 7. Advanced Example
```csharp
using EricksonLopez.Result;

Result<string> selective = Result.Failure<string>(Error.Unavailable("Cache.Down", "Down"))
    .Recover("default", static (fb, err) =>
        err.Type == ErrorType.Unavailable ? Result.Success(fb) : Result.Failure<string>(err));
```

### 8. Best Practices
- Inspect `err.Type` or `err.Code` inside `recovery` so only recoverable errors fall back.

### 9. Performance Profile
- **Time Complexity**: $O(1)$ on success (no-op); $O(1)$ + `recovery` on failure.

### 10. Common Errors
- Blindly masking `Unauthorized` or `Validation` errors with a default value.

### 11. When to Use
- Degrading gracefully (e.g., cache miss -> database fallback, secondary provider failover).

### 12. When NOT to Use
- Automated backoff retries on transient errors; use `EricksonLopez.Result.Polly`.

---

## `EricksonLopez.Result.Result<TValue>.Match`

### 1. Signature
```csharp
public TOut Match<TOut>(Func<TValue, TOut> onSuccess, Func<Error, TOut> onFailure);
public TOut Match<TState, TOut>(TState state, Func<TState, TValue, TOut> onSuccess, Func<TState, Error, TOut> onFailure);
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `state` | `TState` | Explicit state forwarded to both handlers. | Passed without closure allocation (`TState` overload). | Required (`TState` overload) |
| `onSuccess` | `Func<TValue, TOut>` or `Func<TState, TValue, TOut>` | Success branch projection delegate. | Must be non-null (`ArgumentNullException`); receiver must not be `IsUninitialized`. | Required |
| `onFailure` | `Func<Error, TOut>` or `Func<TState, Error, TOut>` | Failure branch projection delegate. | Must be non-null (`ArgumentNullException`); receiver must not be `IsUninitialized`. | Required |

### 3. Returns
`TOut` produced by whichever branch matches the result state.

### 4. Exceptions & Failure Contracts
- **Guard Exceptions**: Throws `InvalidOperationException` on `IsUninitialized`; throws `ArgumentNullException` if either delegate is `null`.

### 5. Remarks
Guarantees compile-time exhaustive handling of both `Success` and `Failure` branches.

### 6. Basic Example
```csharp
using EricksonLopez.Result;

string text = Result.Success(42).Match(static v => $"OK:{v}", static e => $"ERR:{e.Code}");
```

### 7. Advanced Example
```csharp
using EricksonLopez.Result;

string formatted = Result.Failure<int>(Error.Validation("V.1", "Bad"))
    .Match("Req-1", static (id, v) => $"{id}:{v}", static (id, e) => $"{id}:{e.Code}");
```

### 8. Best Practices
- Use `Match` at boundary layers (controllers, UI presenters, message handlers) to exit the `Result` monad cleanly.

### 9. Performance Profile
- **Time Complexity**: $O(1)$; 0 heap allocations with `TState`.

### 10. Common Errors
- Using `if (res.IsSuccess) return res.Value;` without handling `else`, bypassing exhaustiveness.

### 11. When to Use
- Projecting a `Result` or `Result<T>` into a concrete response, DTO, or exit code.

### 12. When NOT to Use
- Mid-pipeline transformations; use `Map` / `Bind` / `MapError`.

---

## `EricksonLopez.Result.Error.Sentinel`

### 1. Signature
```csharp
public static Error Sentinel(
    string code,
    string description,
    ErrorType type = ErrorType.Failure,
    ErrorSeverity severity = ErrorSeverity.Error,
    ErrorRetryability retryability = ErrorRetryability.NotApplicable);
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `code` | `string` | Machine-readable error code. | Must be non-null and non-whitespace (`ArgumentException`). | Required |
| `description` | `string` | Human-readable error description. | Must be non-null and non-whitespace (`ArgumentException`). | Required |
| `type` | `ErrorType` | Semantic classification of the error. | Defined `ErrorType` enum member. | `ErrorType.Failure` |
| `severity` | `ErrorSeverity` | Operational severity level. | Defined `ErrorSeverity` enum member. | `ErrorSeverity.Error` |
| `retryability` | `ErrorRetryability` | Transient retryability hint. | Defined `ErrorRetryability` enum member. | `ErrorRetryability.NotApplicable` |

### 3. Returns
Immutable `Error` instance with `TraceId == null` (skips `Activity.Current` capture).

### 4. Exceptions & Failure Contracts
- **Guard Exceptions**: Throws `ArgumentException` / `ArgumentNullException` if `code` or `description` is null/whitespace.

### 5. Remarks
Introduced in v4.0.0 so `static readonly Error` definitions never capture an arbitrary `Activity.Current.TraceId` during static class initialization.

### 6. Basic Example
```csharp
using EricksonLopez.Result;

public static class DomainErrors
{
    public static readonly Error DuplicateSku = Error.Sentinel("Catalog.DuplicateSku", "SKU already exists.", ErrorType.Conflict);
}
```

### 7. Advanced Example
```csharp
using EricksonLopez.Result;

Error perRequestError = DomainErrors.DuplicateSku.WithTraceId("w3c-trace-001").WithMetadata("Sku", "SKU-1");
```

### 8. Best Practices
- Always declare `static readonly Error` constants with `Error.Sentinel(...)`.

### 9. Performance Profile
- **Time Complexity**: $O(1)$ at static init; 0 bytes per subsequent failure return.

### 10. Common Errors
- Using `Error.Validation(...)` in a `static readonly` field when an `Activity` is active during initialization.

### 11. When to Use
- Static domain error catalogs and reusable sentinel fields.

### 12. When NOT to Use
- Per-request contextual errors where ambient `Activity.Current` tracing is desired; use `Error.Validation`, `Error.NotFound`, or `Error.Create`.

---

## `EricksonLopez.Result.Error.Create`

### 1. Signature
```csharp
public static ErrorBuilder Create(string code, string description);
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `code` | `string` | Machine-readable error code. | Must be non-null and non-whitespace (`ArgumentException`). | Required |
| `description` | `string` | Human-readable error description. | Must be non-null and non-whitespace (`ArgumentException`). | Required |

### 3. Returns
Stack-allocated `ErrorBuilder` readonly struct ready for fluent `.With*()` configuration and `.Build()`.

### 4. Exceptions & Failure Contracts
- **Guard Exceptions**: Throws `ArgumentException` / `ArgumentNullException` for null/whitespace `code` or `description`.

### 5. Remarks
`ErrorBuilder` is a `readonly struct`: every `With*` method returns a new builder copy (`RESULT003` prevents discarding return values).

### 6. Basic Example
```csharp
using EricksonLopez.Result;

Error err = Error.Create("Payment.Declined", "Card declined.")
    .WithType(ErrorType.Failure)
    .WithSeverity(ErrorSeverity.Warning)
    .Build();
```

### 7. Advanced Example
```csharp
using System;
using EricksonLopez.Result;

Error rich = Error.Create("Gateway.Timeout", "Upstream gateway timed out.")
    .WithType(ErrorType.Unavailable)
    .WithRetryability(ErrorRetryability.Transient)
    .WithCategory("Payments")
    .WithRetryAfter(TimeSpan.FromSeconds(10))
    .WithSuggestedAction("Retry with exponential backoff.")
    .WithRequestId(Guid.NewGuid())
    .Build();
```

### 8. Best Practices
- Call `.Build()` once after chaining all `With*` properties, and use `WithMetadata(IReadOnlyDictionary)` / `WithInnerErrors(IEnumerable)` for batches (`RESULT005` / `RESULT006`).

### 9. Performance Profile
- **Time Complexity**: $O(1)$ per builder call; 0 intermediate `Error` allocations until `.Build()`.

### 10. Common Errors
- Calling `builder.WithSeverity(ErrorSeverity.Warning);` without assigning the return value (`RESULT003`).

### 11. When to Use
- Constructing enriched `Error` instances with metadata, categories, retry hints, or inner errors.

### 12. When NOT to Use
- Simple errors that only need `code` + `description`; use `Error.Validation`, `Error.NotFound`, or `Error.Sentinel`.

---

## `EricksonLopez.Result.IResultOutcome.TryGetRawValue`

### 1. Signature
```csharp
bool TryGetRawValue<T>([MaybeNullWhen(false)] out T value);
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `value` | `out T` | Receives the strongly-typed payload on success. | Set to `default` on failure, uninitialized state, or type mismatch. | Output (`out`) |

### 3. Returns
`true` if `IsSuccess` and the underlying payload is compatible with `T`; otherwise `false`.

### 4. Exceptions & Failure Contracts
- **Guard Exceptions**: None. Safe to call even on uninitialized outcomes (returns `false`).

### 5. Remarks
`Result<TValue>` overrides `TryGetRawValue<T>` to extract value types without boxing (`Unsafe.As`), avoiding the `RawValue` `object?` allocation.

### 6. Basic Example
```csharp
using EricksonLopez.Result;

IResultOutcome outcome = Result.Success(42);
if (outcome.TryGetRawValue<int>(out int id))
{
    System.Console.WriteLine(id);
}
```

### 7. Advanced Example
```csharp
using EricksonLopez.Result;

static bool TryExtractId(IResultOutcome outcome, out int id) => outcome.TryGetRawValue(out id);
```

### 8. Best Practices
- Prefer `TryGetRawValue<T>(out T)` over `RawValue` in filters and interceptors when the expected `T` is known.

### 9. Performance Profile
- **Time Complexity**: $O(1)$.
- **Heap Allocation**: 0 bytes on `Result<TValue>` when `T == TValue`.

### 10. Common Errors
- Reading `RawValue` for `int`/`Guid` structs when `TryGetRawValue<T>` avoids boxing.

### 11. When to Use
- Writing polymorphic ASP.NET Core filters, gRPC interceptors, or telemetry helpers over `IResultOutcome`.

### 12. When NOT to Use
- When you already have a concrete `Result<TValue>`; use `result.TryGetValue(out value)` directly.

---

## `EricksonLopez.Result.IResultFactory<TSelf>.CreateFailure`

### 1. Signature
```csharp
static abstract TSelf CreateFailure(Error error);
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `error` | `Error` | Structured error describing the failure. | Must be non-null (`ArgumentNullException`). | Required |

### 3. Returns
Failed `TSelf` (`Result` or `Result<TValue>`) encapsulating `error`.

### 4. Exceptions & Failure Contracts
- **Guard Exceptions**: Throws `ArgumentNullException` if `error` is `null`.

### 5. Remarks
Enables reflection-free, Native AOT-compatible failure instantiation in generic pipeline behaviors constrained with `where TResponse : IResultFactory<TResponse>`.

### 6. Basic Example
```csharp
using EricksonLopez.Result;

static TOutcome Fail<TOutcome>(Error err) where TOutcome : IResultFactory<TOutcome> =>
    TOutcome.CreateFailure(err);
```

### 7. Advanced Example
```csharp
using EricksonLopez.Result;

Result<string> res = Fail<Result<string>>(Error.Validation("Code", "Invalid"));
static T Fail<T>(Error e) where T : IResultFactory<T> => T.CreateFailure(e);
```

### 8. Best Practices
- Constrain generic pipeline helpers with `where TResult : IResultFactory<TResult>` instead of using `Activator.CreateInstance` or `Expression.Compile`.

### 9. Performance Profile
- **Time Complexity**: $O(1)$ virtual static call.
- **Heap Allocation**: 0 bytes reflection/boxing overhead.

### 10. Common Errors
- Using `MethodInfo.MakeGenericMethod` inside generic middleware instead of `IResultFactory<TSelf>`.

### 11. When to Use
- Generic CQRS behaviors, endpoint middleware, and AOT-safe factory utilities.

### 12. When NOT to Use
- Concrete non-generic code; call `Result.Failure(...)` directly.

---

## `EricksonLopez.Result.Generic.Result<TValue, TError>.Success`

### 1. Signature
```csharp
public static Result<TValue, TError> Success(TValue value);
public static Result<TValue, TError> Failure(TError error);
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `value` | `TValue` | Success payload encapsulated by `Result<TValue, TError>.Success`. | Must satisfy `TValue` constraints. | Required (`Success` overload) |
| `error` | `TError` | Closed domain error instance encapsulated by `Result<TValue, TError>.Failure`. | Must be non-null (`where TError : class`, `ArgumentNullException`). | Required (`Failure` overload) |

### 3. Returns
`Result<TValue, TError>` readonly struct.

### 4. Exceptions & Failure Contracts
- **Guard Exceptions**: Throws `ArgumentNullException` if `error` is `null`; throws `InvalidOperationException` if `.Value`, `.Error`, or monadic methods are invoked on `default(Result<TValue, TError>)`.

### 5. Remarks
Projects to standard `Result<TValue>` via `.ToResult(Func<TError, Error>)` at application/HTTP boundaries.

### 6. Basic Example
```csharp
using EricksonLopez.Result.Generic;

Result<int, AuthErr> ok = Result<int, AuthErr>.Success(1);

public sealed record AuthErr(string Reason);
```

### 7. Advanced Example
```csharp
using EricksonLopez.Result;
using EricksonLopez.Result.Generic;

Result<int> projected = Result<int, DomainErr>.Failure(new DomainErr("E01"))
    .ToResult("Auth", static (prefix, e) => Error.Unauthorized($"{prefix}.{e.Code}", "Denied."));

public sealed record DomainErr(string Code);
```

### 8. Best Practices
- Model closed domain error hierarchies as `abstract record` hierarchies and project via `.ToResult(...)` at the HTTP/API edge.

### 9. Performance Profile
- **Time Complexity**: $O(1)$; 0 bytes envelope allocation.

### 10. Common Errors
- Accessing `.IsFailure` expecting it to detect `default(Result<TValue, TError>)`; check `.IsUninitialized` explicitly.

### 11. When to Use
- Strict domain cores requiring compile-time exhaustive `switch` over a closed error hierarchy.

### 12. When NOT to Use
- General application layers where standard `Error` + RFC 9457 / OpenTelemetry / Polly adapters are used directly.

---

## `EricksonLopez.Result.Maybe.Maybe<T>.MapOptional`

### 1. Signature
```csharp
public Maybe<TNext> MapOptional<TNext>(Func<T, TNext?> mapper);
public Maybe<TNext> MapOptional<TState, TNext>(TState state, Func<TState, T, TNext?> mapper);
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `state` | `TState` | Explicit state passed to `mapper`. | Avoids closure allocation (`TState` overload). | Required (`TState` overload) |
| `mapper` | `Func<T, TNext?>` or `Func<TState, T, TNext?>` | Projection delegate that may return `null` to transition `Some` into `None`. | Must be non-null (`ArgumentNullException`). | Required |

### 3. Returns
`Maybe<TNext>` (`Some` if `HasValue` and `mapper` returns non-null; otherwise `Maybe<TNext>.None`).

### 4. Exceptions & Failure Contracts
- **Guard Exceptions**: Throws `ArgumentNullException` if `mapper` is `null`.

### 5. Remarks
Eliminates `Maybe.Map(x => Maybe.From(f(x)))` + `Bind` boilerplate when projecting optional properties.

### 6. Basic Example
```csharp
using EricksonLopez.Result.Maybe;

Maybe<string> tag = Maybe<string>.Some("user@example.com")
    .MapOptional(static e => e.Contains('@') ? "valid" : null);
```

### 7. Advanced Example
```csharp
using EricksonLopez.Result.Maybe;

Maybe<string> scoped = Maybe<string>.Some("alpha")
    .MapOptional("prod", static (env, val) => val.Length > 0 ? $"{env}:{val}" : null);
```

### 8. Best Practices
- Pair `MapOptional` with `.ToResult(Error.NotFound(...))` at repository-to-application boundaries.

### 9. Performance Profile
- **Time Complexity**: $O(1)$; 0 heap allocations for `Maybe<T>` and `TState` overloads.

### 10. Common Errors
- Using `.Map()` instead of `.MapOptional()` when the projection can return `null`, creating a `Some(null)` state.

### 11. When to Use
- Projecting optional fields or lookups that may return `null`.

### 12. When NOT to Use
- When absence constitutes a domain error with diagnostics; convert to `Result<T>` via `.ToResult(...)`.

---

## `EricksonLopez.Result.AspNetCore.ResultHttpExtensions.ToHttpResult`

### 1. Signature
```csharp
public static Microsoft.AspNetCore.Http.IResult ToHttpResult(this in Result result, ResultHttpOptions? options = null);
public static Microsoft.AspNetCore.Http.IResult ToHttpResult<T>(this in Result<T> result, ResultHttpOptions? options = null);
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `result` | `in Result` or `in Result<T>` | Initialized result struct passed by `in` reference. | Must not be `IsUninitialized` (`InvalidOperationException`). | Required |
| `options` | `ResultHttpOptions?` | Optional HTTP mapping & security configuration. | When `null`, uses `ResultHttpOptions` defaults (`IncludeDescription = false`). | `null` |

### 3. Returns
`Microsoft.AspNetCore.Http.IResult` (`200 OK`, `204 No Content`, custom `DefaultSuccessStatusCode`, or RFC 9457 `ProblemDetails`).

### 4. Exceptions & Failure Contracts
- **Guard Exceptions**: Throws `InvalidOperationException` if `result.IsUninitialized` or `Error` is malformed.

### 5. Remarks
Native AOT compatible via `AspNetCoreJsonSerializerContext`; respects `ResultHttpOptions.IncludeMetadata` (`false` by default) and `ConfigureAllowedMetadataKey(...)`.

### 6. Basic Example
```csharp
using EricksonLopez.Result;
using EricksonLopez.Result.AspNetCore;

Microsoft.AspNetCore.Http.IResult http = Result.Success("ok").ToHttpResult();
```

### 7. Advanced Example
```csharp
using EricksonLopez.Result;
using EricksonLopez.Result.AspNetCore;

var opts = new ResultHttpOptions { IncludeMetadata = true, IncludeCorrelationId = true }
    .ConfigureAllowedMetadataKey("requestTrace");
Microsoft.AspNetCore.Http.IResult response = Result.Failure<string>(
    Error.NotFound("Order.NotFound", "Missing").WithMetadata("requestTrace", "t-1")).ToHttpResult(opts);
```

### 8. Best Practices
- Call `.ToHttpResult()` directly in hot-path Minimal APIs to avoid `ResultEndpointFilter` struct boxing.

### 9. Performance Profile
- **Time Complexity**: $O(1)$ on success; $O(k)$ over allowed metadata & inner errors on failure.

### 10. Common Errors
- Leaving `IncludeDescription = true` unconditionally without an `IsDevelopment()` guard (`RESULT009`).

### 11. When to Use
- ASP.NET Core Minimal API endpoints returning HTTP responses from domain `Result` outcomes.

### 12. When NOT to Use
- Classic MVC `[ApiController]` actions returning `IActionResult`; use `ToActionResult`.

---

## `EricksonLopez.Result.AspNetCore.ResultMvcExtensions.ToActionResult`

### 1. Signature
```csharp
public static IActionResult ToActionResult<T>(this in Result<T> result, ResultHttpOptions? options = null);
public static IActionResult ToActionResult(this in Result result, ResultHttpOptions? options = null);
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `result` | `in Result<T>` or `in Result` | Initialized outcome passed by `in` reference. | Must not be `IsUninitialized` (`InvalidOperationException`). | Required |
| `options` | `ResultHttpOptions?` | Optional HTTP mapping options. | When `null`, uses `ResultHttpOptions` defaults (`IncludeDescription = false`). | `null` |

### 3. Returns
`Microsoft.AspNetCore.Mvc.IActionResult` (`OkObjectResult`, `NoContentResult`, or `ObjectResult` wrapping `ProblemDetails`).

### 4. Exceptions & Failure Contracts
- **Guard Exceptions**: Throws `InvalidOperationException` if `result.IsUninitialized`.

### 5. Remarks
Honors `ErrorHttpMetadataExtensions.WithHttpStatus(...)` overrides and `ResultHttpOptions.DefaultFallbackDescription`.

### 6. Basic Example
```csharp
using EricksonLopez.Result;
using EricksonLopez.Result.AspNetCore;
using Microsoft.AspNetCore.Mvc;

IActionResult action = Result.Success(42).ToActionResult();
```

### 7. Advanced Example
```csharp
using EricksonLopez.Result;
using EricksonLopez.Result.AspNetCore;
using Microsoft.AspNetCore.Mvc;

Error err = Error.Validation("Pay.Invalid", "Invalid payload").WithHttpStatus(422);
IActionResult action = Result.Failure<string>(err).ToActionResult(new ResultHttpOptions { IncludeTraceId = true });
```

### 8. Best Practices
- Share a singleton `ResultHttpOptions` instance via `IOptions<ResultHttpOptions>` across controllers.

### 9. Performance Profile
- **Time Complexity**: $O(1)$ on success; zero reflection.

### 10. Common Errors
- Expecting `IResult` return types from MVC controllers; use `ToActionResult` in MVC and `ToHttpResult` in Minimal APIs.

### 11. When to Use
- ASP.NET Core MVC controllers returning `IActionResult`.

### 12. When NOT to Use
- Minimal API endpoints (`MapGet`/`MapPost`); use `ToHttpResult` or `AddResultEndpointFilter`.

---

## `EricksonLopez.Result.AspNetCore.ProblemDetailsExceptionHandler.TryHandleAsync`

### 1. Signature
```csharp
public async ValueTask<bool> TryHandleAsync(
    HttpContext httpContext,
    Exception exception,
    CancellationToken cancellationToken);
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `httpContext` | `HttpContext` | Current ASP.NET Core request context. | Must be non-null (`ArgumentNullException`). | Required |
| `exception` | `Exception` | Unhandled exception intercepted by ASP.NET Core `IExceptionHandler`. | Must be non-null (`ArgumentNullException`). | Required |
| `cancellationToken` | `CancellationToken` | Request abort token. | Propagates cancellation cleanly if response write is canceled. | Required |

### 3. Returns
`ValueTask<bool>` (`true` once RFC 9457 `ProblemDetails` is written to `httpContext.Response`).

### 4. Exceptions & Failure Contracts
- **Guard Exceptions**: Throws `ArgumentNullException` if `httpContext` or `exception` is `null`.
- **Failure Contracts**: Redacts `exception.Message` in non-Development environments unless configured otherwise.

### 5. Remarks
Register via `services.AddResultExceptionHandler(configure)`.

### 6. Basic Example
```csharp
using EricksonLopez.Result.AspNetCore;
using Microsoft.Extensions.DependencyInjection;

var services = new ServiceCollection();
services.AddResultExceptionHandler();
```

### 7. Advanced Example
```csharp
using EricksonLopez.Result.AspNetCore;
using Microsoft.Extensions.DependencyInjection;

var services = new ServiceCollection();
services.AddResultExceptionHandler(opts =>
{
    opts.IncludeTraceId = true;
    opts.TypeUriBase = "https://errors.example.com/";
});
```

### 8. Best Practices
- Pair `app.UseExceptionHandler()` with `AddResultExceptionHandler()` so even unexpected infrastructure exceptions emit consistent RFC 9457 payloads.

### 9. Performance Profile
- **Time Complexity**: $O(1)$ using AOT-safe `AspNetCoreJsonSerializerContext`.

### 10. Common Errors
- Registering `AddResultExceptionHandler()` without calling `app.UseExceptionHandler()`.

### 11. When to Use
- Global ASP.NET Core exception-to-ProblemDetails fallback pipeline.

### 12. When NOT to Use
- Expected domain/validation errors; return `Result` + `ToHttpResult()` instead.

---

## `EricksonLopez.Result.OpenApi.ResultOpenApiExtensions.ProducesResult`

### 1. Signature
```csharp
public static RouteHandlerBuilder ProducesResult<TResponse>(this RouteHandlerBuilder builder, int statusCode = StatusCodes.Status200OK);
public static RouteHandlerBuilder ProducesResult(this RouteHandlerBuilder builder, int statusCode = StatusCodes.Status204NoContent);
public static RouteHandlerBuilder ProducesResultProblemDetails(this RouteHandlerBuilder builder);
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `builder` | `RouteHandlerBuilder` | Minimal API route handler builder. | Must be non-null (`ArgumentNullException`). | Required |
| `statusCode` | `int` | Expected HTTP status code for success responses. | Valid 2xx HTTP status code (`ProducesResult<T>` defaults to `200`; non-generic defaults to `204`). | `200` / `204` |

### 3. Returns
The same `RouteHandlerBuilder` for fluent chaining.

### 4. Exceptions & Failure Contracts
- **Guard Exceptions**: Throws `ArgumentNullException` if `builder` is `null`.

### 5. Remarks
Prevents OpenAPI schema degradation when `AddResultEndpointFilter()` boxes `IResultOutcome` (`RESULT008`).

### 6. Basic Example
```csharp
using EricksonLopez.Result;
using EricksonLopez.Result.AspNetCore;
using EricksonLopez.Result.OpenApi;
using Microsoft.AspNetCore.Builder;

var app = WebApplication.CreateBuilder().Build();
app.MapGet("/ping", () => Result.Success()).ProducesResult();
```

### 7. Advanced Example
```csharp
using EricksonLopez.Result;
using EricksonLopez.Result.AspNetCore;
using EricksonLopez.Result.OpenApi;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

var app = WebApplication.CreateBuilder().Build();
app.MapGet("/orders/{id}", (int id) => Result.Success(id))
   .AddResultEndpointFilter()
   .ProducesResult<int>(StatusCodes.Status200OK)
   .ProducesResultProblemDetails();
```

### 8. Best Practices
- Always pair `AddResultEndpointFilter()` with `.ProducesResult<T>()` and `.ProducesResultProblemDetails()`.

### 9. Performance Profile
- **Time Complexity**: $O(1)$ at application startup only (0 runtime per-request cost).

### 10. Common Errors
- Calling `AddResultEndpointFilter()` on a `RouteHandlerBuilder` without `.ProducesResult<T>()` (`RESULT008`).

### 11. When to Use
- Generating accurate OpenAPI/Swagger documents for Minimal APIs returning `Result` / `Result<T>`.

### 12. When NOT to Use
- Background workers or non-HTTP services.

---

## `EricksonLopez.Result.EntityFrameworkCore.EntityFrameworkResultExtensions.SaveChangesAsyncToResult`

### 1. Signature
```csharp
public static Task<Result<int>> SaveChangesAsyncToResult(this DbContext context, CancellationToken cancellationToken = default);
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `context` | `DbContext` | EF Core database context to save. | Must be non-null (`ArgumentNullException`). | Required |
| `cancellationToken` | `CancellationToken` | Cooperative cancellation token. | Rethrows `OperationCanceledException` when canceled. | `default` |

### 3. Returns
`Task<Result<int>>` containing affected row count or mapped `Error` (`EntityFrameworkErrorCodes`).

### 4. Exceptions & Failure Contracts
- **Guard Exceptions**: Throws `ArgumentNullException` if `context` is `null`; rethrows `OperationCanceledException` when canceled.
- **Failure Contracts**: Maps `DbUpdateConcurrencyException` -> `Error.Conflict` (`EntityFrameworkErrorCodes.ConcurrencyConflict`), `DbUpdateException` -> `Error.Failure` (`UpdateFailed`), `TimeoutException` -> `Error.Unavailable` (`Timeout`, `Transient`).

### 5. Remarks
Preserves cooperative cancellation without catching `OperationCanceledException` as an operational failure.

### 6. Basic Example
```csharp
using System.Threading;
using System.Threading.Tasks;
using EricksonLopez.Result;
using EricksonLopez.Result.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

static Task<Result<int>> SaveAsync(DbContext db, CancellationToken ct) =>
    db.SaveChangesAsyncToResult(ct);
```

### 7. Advanced Example
```csharp
using System.Threading.Tasks;
using EricksonLopez.Result;
using EricksonLopez.Result.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

static async Task<Result<int>> CommitWithConflictCheck(DbContext db) =>
    (await db.SaveChangesAsyncToResult())
        .Ensure(static rows => rows >= 0, Error.Failure("Db.ZeroRows", "Unexpected state."));
```

### 8. Best Practices
- Check `error.Code == EntityFrameworkErrorCodes.ConcurrencyConflict` for optimistic concurrency recovery.

### 9. Performance Profile
- **Time Complexity**: Dominated by database round-trip; zero overhead on success path.

### 10. Common Errors
- Catching `DbUpdateException` manually around `SaveChangesAsyncToResult` (already handled).

### 11. When to Use
- Any EF Core write boundary inside Infrastructure repositories / Unit of Work.

### 12. When NOT to Use
- High-throughput bulk PostgreSQL `UNNEST` operations using Dapper directly.

---

## `EricksonLopez.Result.FluentValidation.SecurityValidationExtensions.MustBePublicHttpsOrHttpUrl`

### 1. Signature
```csharp
public static IRuleBuilderOptions<T, string?> MustBePublicHttpsOrHttpUrl<T>(
    this IRuleBuilder<T, string?> ruleBuilder,
    bool requireHttps = false);
public static bool IsPublicHttpOrHttpsUrl(string rawUrl, bool requireHttps = false);
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `ruleBuilder` | `IRuleBuilder<T, string?>` | FluentValidation rule builder for a URL string property. | Must be non-null (`ArgumentNullException`). | Required (`MustBePublicHttpsOrHttpUrl`) |
| `rawUrl` | `string` | Raw URL string evaluated by `IsPublicHttpOrHttpsUrl`. | Rejects loopback, link-local, and RFC 1918 addresses. | Required (`IsPublicHttpOrHttpsUrl`) |
| `requireHttps` | `bool` | When `true`, rejects plain `http://` schemes. | Enforces `https://` scheme only when `true`. | `false` |

### 3. Returns
`IRuleBuilderOptions<T, string?>` for rule chaining, or `bool` from `IsPublicHttpOrHttpsUrl`.

### 4. Exceptions & Failure Contracts
- **Guard Exceptions**: Throws `ArgumentNullException` if `ruleBuilder` is `null`.
- **Failure Contracts**: Rejects loopback (`127.0.0.1`, `::1`), `localhost`, link-local (`169.254.x.x`), and private RFC 1918 IP ranges.

### 5. Remarks
Companion methods `MustNotContainHtml`, `MustNotContainNullBytes`, `MustBeDefinedEnum`, `MustBeValidEnum`, and `MustBeValidEnumName` protect against XSS, null-byte truncation, and invalid enums.

### 6. Basic Example
```csharp
using EricksonLopez.Result.FluentValidation;
using FluentValidation;

public sealed record WebhookDto(string CallbackUrl);
public sealed class WebhookDtoValidator : AbstractValidator<WebhookDto>
{
    public WebhookDtoValidator() => RuleFor(x => x.CallbackUrl).MustBePublicHttpsOrHttpUrl(requireHttps: true);
}
```

### 7. Advanced Example
```csharp
using EricksonLopez.Result;
using EricksonLopez.Result.FluentValidation;

bool allowed = SecurityValidationExtensions.IsPublicHttpOrHttpsUrl("https://hooks.example.com/v1", requireHttps: true);
bool blocked = SecurityValidationExtensions.IsPublicHttpOrHttpsUrl("http://127.0.0.1:8080/internal");
```

### 8. Best Practices
- Always pass `requireHttps: true` for outbound webhook callbacks in production.

### 9. Performance Profile
- **Time Complexity**: $O(1)$ URI/IP parsing; zero external network DNS calls.

### 10. Common Errors
- Assuming `IsPublicHttpOrHttpsUrl` performs async DNS resolution of public hostnames; pair with egress IP filtering at the HTTP client socket layer.

### 11. When to Use
- Validating user-supplied callback URLs, external integration endpoints, and text/enum DTO fields.

### 12. When NOT to Use
- Internal service-to-service URLs targeting `localhost` or cluster-private DNS names.

---

## `EricksonLopez.Result.MediatR.ResultExceptionBehavior<TRequest, TResponse>.Handle`

### 1. Signature
```csharp
public Task<TResponse> Handle(
    TRequest request,
    RequestHandlerDelegate<TResponse> next,
    CancellationToken cancellationToken);
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `request` | `TRequest` | Incoming MediatR request (`IRequest<TResponse>`). | Forwarded to `next` pipeline handler. | Required |
| `next` | `RequestHandlerDelegate<TResponse>` | Next pipeline behavior or handler delegate. | Must be non-null (`ArgumentNullException`). | Required |
| `cancellationToken` | `CancellationToken` | Cooperative cancellation token. | Rethrows `OperationCanceledException` when canceled. | Required |

### 3. Returns
`Task<TResponse>` where unhandled non-cancellation exceptions are converted into failed `TResponse` outcomes.

### 4. Exceptions & Failure Contracts
- **Guard Exceptions**: Throws `ArgumentNullException` if `next` is `null`; rethrows `OperationCanceledException` when canceled.
- **Failure Contracts**: Defaults to sanitized `"Handler.UnexpectedException"` (`"An unexpected handler error occurred."`) unless a custom `errorFactory` is provided.

### 5. Remarks
Uses `IResultFactory<TSelf>` fast path for `Result` and `Result<T>` without dynamic code when registered on AOT-compatible responses; `RESULT010` flags custom factories exposing `ex.Message`.

### 6. Basic Example
```csharp
using EricksonLopez.Result.MediatR;
using Microsoft.Extensions.DependencyInjection;

var services = new ServiceCollection();
services.AddResultExceptionBehavior();
```

### 7. Advanced Example
```csharp
using EricksonLopez.Result;
using EricksonLopez.Result.MediatR;

var behavior = new ResultExceptionBehavior<MyRequest, Result<string>>(
    static _ => Error.Unexpected("Order.Unhandled", "Sanitized order processing fault."));
public sealed record MyRequest : MediatR.IRequest<Result<string>>;
```

### 8. Best Practices
- Keep `errorFactory` sanitized (`static _ => Error.Unexpected(...)`) to prevent information disclosure (`RESULT010`).

### 9. Performance Profile
- **Time Complexity**: $O(1)$ on `try/catch` fast path; zero reflection via `IResultFactory<TSelf>`.

### 10. Common Errors
- Returning `ex.Message` or `ex.ToString()` inside `errorFactory` (`RESULT010`).

### 11. When to Use
- MediatR CQRS pipelines returning `Result` or `Result<T>`.

### 12. When NOT to Use
- Handlers that intentionally throw exceptions for framework middleware like ASP.NET Core `IExceptionHandler`.

---

## `EricksonLopez.Result.Polly.ResultResilienceStrategyBuilderExtensions.AddResultCircuitBreaker`

### 1. Signature
```csharp
public static ResiliencePipelineBuilder<Result<T>> AddResultCircuitBreaker<T>(
    this ResiliencePipelineBuilder<Result<T>> builder,
    double failureRatio = 0.5,
    int minimumThroughput = 10,
    TimeSpan? samplingDuration = null,
    TimeSpan? breakDuration = null);
public static ResiliencePipelineBuilder<Result> AddResultCircuitBreaker(
    this ResiliencePipelineBuilder<Result> builder,
    double failureRatio = 0.5,
    int minimumThroughput = 10,
    TimeSpan? samplingDuration = null,
    TimeSpan? breakDuration = null);
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `builder` | `ResiliencePipelineBuilder<Result*>` | Polly v8 pipeline builder. | Must be non-null (`ArgumentNullException`). | Required |
| `failureRatio` | `double` | Ratio of transient failures required to open the circuit. | Must lie in `(0.0, 1.0]`. | `0.5` |
| `minimumThroughput` | `int` | Minimum calls within `samplingDuration` before evaluating ratio. | Must be `>= 2`. | `10` |
| `samplingDuration` | `TimeSpan?` | Rolling sampling window duration. | Uses Polly default (`30s`) when `null`; must be positive if specified. | `null` |
| `breakDuration` | `TimeSpan?` | Open-circuit duration before half-open probe. | Uses Polly default (`5s`) when `null`; must be positive if specified. | `null` |

### 3. Returns
Configured `ResiliencePipelineBuilder<Result*>` for fluent chaining.

### 4. Exceptions & Failure Contracts
- **Guard Exceptions**: Throws `ArgumentNullException` if `builder` is `null`; Polly throws `BrokenCircuitException` when open (caught cleanly by `ExecuteResult` / `ExecuteResultAsync` as `Error.Unavailable`?). *Note*: `AddResultCircuitBreaker` evaluates `HandleRetryableError()` so permanent domain errors never trip the breaker.

### 5. Remarks
Pair with `AddResultRetry` and `PollyResultExtensions.ExecuteResultAsync` (`TState` overloads).

### 6. Basic Example
```csharp
using EricksonLopez.Result;
using EricksonLopez.Result.Polly;
using Polly;

var pipeline = new ResiliencePipelineBuilder<Result<string>>()
    .AddResultCircuitBreaker()
    .Build();
```

### 7. Advanced Example
```csharp
using System;
using System.Threading.Tasks;
using EricksonLopez.Result;
using EricksonLopez.Result.Polly;
using Polly;

var pipeline = new ResiliencePipelineBuilder<Result>()
    .AddResultRetry(maxRetryAttempts: 2, delay: TimeSpan.FromMilliseconds(25))
    .AddResultCircuitBreaker(failureRatio: 0.5, minimumThroughput: 8, samplingDuration: TimeSpan.FromSeconds(15), breakDuration: TimeSpan.FromSeconds(10))
    .Build();
ValueTask<Result> res = pipeline.ExecuteResultAsync("op", static (_, ct) => ValueTask.FromResult(Result.Success()));
```

### 8. Best Practices
- Place `AddResultCircuitBreaker` inside or outside `AddResultRetry` deliberately based on whether individual retry attempts should count toward circuit health.

### 9. Performance Profile
- **Time Complexity**: $O(1)$ per call; 0 closure allocations with `TState` `ExecuteResult*`.

### 10. Common Errors
- Using `ErrorRetryability.Transient` on `400 Validation` errors, causing invalid user requests to trip the circuit breaker.

### 11. When to Use
- Protecting downstream HTTP/gRPC/database dependencies returning `Result` / `Result<T>`.

### 12. When NOT to Use
- In-memory pure domain validation pipelines.

---

## `EricksonLopez.Result.MassTransit.ResultConsumeFilter<TMessage>.Send`

### 1. Signature
```csharp
public Task Send(ConsumeContext<TMessage> context, IPipe<ConsumeContext<TMessage>> next);
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `context` | `ConsumeContext<TMessage>` | Active MassTransit consume context. | Must be non-null (`ArgumentNullException`). | Required |
| `next` | `IPipe<ConsumeContext<TMessage>>` | Downstream consumer pipe. | Must be non-null (`ArgumentNullException`). | Required |

### 3. Returns
`Task` completing when message consumption succeeds or fault handling completes.

### 4. Exceptions & Failure Contracts
- **Guard Exceptions**: Throws `ResultTransientFaultException` when an `IResultOutcome` failure has `ErrorRetryability.Transient` (triggering broker retry).
- **Failure Contracts**: Publishes `ResultFault` on permanent `IResultOutcome` failures and redacts unhandled exception messages unless `includeExceptionDetails: true`.

### 5. Remarks
Use `ResultConsumer<TMessage>` as a base consumer when returning `Task<Result>` directly from `ConsumeResult`.

### 6. Basic Example
```csharp
using EricksonLopez.Result.MassTransit;
using MassTransit;

static void Configure(IConsumePipeConfigurator cfg) => cfg.UseResultFilter<OrderSubmitted>();
public sealed record OrderSubmitted(System.Guid OrderId);
```

### 7. Advanced Example
```csharp
using System.Threading.Tasks;
using EricksonLopez.Result;
using EricksonLopez.Result.MassTransit;
using MassTransit;

public sealed class OrderSubmittedConsumer : ResultConsumer<OrderSubmitted>
{
    protected override Task<Result> ConsumeResult(ConsumeContext<OrderSubmitted> context) =>
        Task.FromResult(Result.Success());
}
public sealed record OrderSubmitted(System.Guid OrderId);
```

### 8. Best Practices
- Classify transient broker/DB errors as `ErrorRetryability.Transient` so `ResultConsumeFilter` raises `ResultTransientFaultException` only for retryable errors.

### 9. Performance Profile
- **Time Complexity**: $O(1)$ wrapper overhead around `next.Send(context)`.

### 10. Common Errors
- Returning `ErrorRetryability.Transient` for permanent schema validation failures, causing retry storms.

### 11. When to Use
- MassTransit consumer pipelines handling `Result`-returning consumers or `IResultOutcome` responses.

### 12. When NOT to Use
- Dapr Pub/Sub HTTP callbacks; use `DaprResultPubSubExtensions.ToDaprTopicResult`.

---

## `EricksonLopez.Result.OpenTelemetry.ResultActivityExtensions.TraceOutcome`

### 1. Signature
```csharp
public static Result TraceOutcome(this in Result result, string operationName, Activity? targetActivity = null, ResultMetrics? metrics = null);
public static Result TraceOutcome(this in Result result, string operationName, Activity? targetActivity, ResultMetrics? metrics, ResultTraceOptions? options);
public static Result<T> TraceOutcome<T>(this in Result<T> result, string operationName, Activity? targetActivity = null, ResultMetrics? metrics = null);
public static Result<T> TraceOutcome<T>(this in Result<T> result, string operationName, Activity? targetActivity, ResultMetrics? metrics, ResultTraceOptions? options);
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `result` | `in Result` or `in Result<T>` | Outcome passed by `in` reference. | Must not be `IsUninitialized` (`InvalidOperationException`). | Required |
| `operationName` | `string` | Logical operation name for tags and metrics. | Must be non-null (`ArgumentNullException`). | Required |
| `targetActivity` | `Activity?` | Explicit span to enrich. | Falls back to `Activity.Current` when `null`. | `null` |
| `metrics` | `ResultMetrics?` | Optional scoped metrics tracker (`RESULT_OTEL_001` if omitted). | When non-null, increments outcome counters under cardinality guard. | `null` |
| `options` | `ResultTraceOptions?` | Controls description redaction and client-error `ActivityStatusCode`. | Uses default `ResultTraceOptions` when `null`. | `null` (4-arg overload) |

### 3. Returns
The original `Result` or `Result<T>` unchanged for fluent chaining.

### 4. Exceptions & Failure Contracts
- **Guard Exceptions**: Throws `ArgumentNullException` if `operationName` is `null`.

### 5. Remarks
Default `ResultTraceOptions` omits `Error.Description` from `Activity.StatusDescription` and keeps 4xx-equivalent failures as `ActivityStatusCode.Unset`. `ResultMetrics` bounds distinct `error.code` tag cardinality to `MaxDistinctErrorCodes` (default `256`).

### 6. Basic Example
```csharp
using System.Diagnostics;
using System.Diagnostics.Metrics;
using EricksonLopez.Result;
using EricksonLopez.Result.OpenTelemetry;

using var meter = new Meter("App.Orders");
using var metrics = new ResultMetrics(meter);
Result<int> res = Result.Success(42).TraceOutcome("GetOrder", Activity.Current, metrics);
```

### 7. Advanced Example
```csharp
using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Threading.Tasks;
using EricksonLopez.Result;
using EricksonLopez.Result.OpenTelemetry;

using var meter = new Meter("App.Orders");
using var metrics = new ResultMetrics(meter, ownsMeter: true, maxDistinctErrorCodes: 128);
var opts = new ResultTraceOptions { IncludeErrorDescriptionInStatus = false, SetOkStatusOnSuccess = true };
Task<Result<int>> traced = Task.FromResult(Result.Success(42)).TraceOutcome("CreateOrder", Activity.Current, metrics, opts);
```

### 8. Best Practices
- Always pass a DI-registered `ResultMetrics` instance to `TraceOutcome` (`RESULT_OTEL_001`).

### 9. Performance Profile
- **Time Complexity**: $O(1)$ tag attachment; bounded $O(1)$ lookup for metric cardinality guard.

### 10. Common Errors
- Emitting unbounded dynamic error codes (e.g., GUIDs inside `Error.Code`), hitting `OverflowTagValue = "__other__"`.

### 11. When to Use
- Instrumenting application use cases and service boundaries with BCL-only W3C traces and metrics.

### 12. When NOT to Use
- Pure inner value objects or tight inner loops where per-iteration span tagging is excessive.

---

## `EricksonLopez.Result.Serialization.Generators.ResultJsonConverterGenerator.Initialize`

### 1. Signature
```csharp
public void Initialize(IncrementalGeneratorInitializationContext context);
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `context` | `IncrementalGeneratorInitializationContext` | Roslyn incremental generator host context. | Supplied by the Roslyn compiler host during incremental initialization. | Required |

### 3. Returns
`void` (registers syntax pipeline emitting `<Context>ResultConverters.g.cs` and reporting `RESULT_GEN_001`).

### 4. Exceptions & Failure Contracts
- **Guard Exceptions**: None; reports `RESULT_GEN_001` warning if `[JsonSerializable(typeof(Result))]` is applied without `[JsonSerializable(typeof(Result<T>))]`.

### 5. Remarks
Consumed at compile time via `OutputItemType="Analyzer" ReferenceOutputAssembly="false"` (or automatically via `EricksonLopez.Result.Serialization`). Emits `AddResultConverters(this JsonSerializerOptions)` and `Add<Context>ResultConverters(this JsonSerializerOptions)`.

### 6. Basic Example
```csharp
using System.Text.Json;
using System.Text.Json.Serialization;
using EricksonLopez.Result;
using EricksonLopez.Result.Serialization;

[JsonSerializable(typeof(string))]
[JsonSerializable(typeof(Result<string>))]
internal sealed partial class AppJsonContext : JsonSerializerContext;
```

### 7. Advanced Example
```csharp
using System.Text.Json;

// Calls the compile-time generated extension method on JsonSerializerOptions:
// var options = new JsonSerializerOptions(JsonSerializerDefaults.Web) { TypeInfoResolver = AppJsonContext.Default }
//     .AddAppJsonContextResultConverters();
```

### 8. Best Practices
- Set `TypeInfoResolver = MyJsonContext.Default` alongside `.Add<Context>ResultConverters()` for 100% Native AOT serialization.

### 9. Performance Profile
- **Time Complexity**: Incremental Roslyn compile-time generation; **0 runtime reflection** (`MakeGenericType` eliminated).

### 10. Common Errors
- Forgetting `[JsonSerializable(typeof(T))]` alongside `[JsonSerializable(typeof(Result<T>))]`.

### 11. When to Use
- Every Native AOT or trimmed application serializing `Result<T>` via `System.Text.Json`.

### 12. When NOT to Use
- Non-AOT apps only serializing non-generic `Result` and `Error`; `ResultJsonSerializerContext.Default` already handles them.

---

## `EricksonLopez.Result.Testing.ResultAssertions.ShouldBeSuccess`

### 1. Signature
```csharp
public static Result ShouldBeSuccess(this in Result result, string? message = null);
public static T ShouldBeSuccess<T>(this in Result<T> result, string? message = null);
public static Task<Result> ShouldBeSuccessAsync(this Task<Result> task, string? message = null);
public static Task<T> ShouldBeSuccessAsync<T>(this Task<Result<T>> task, string? message = null);
public static ValueTask<Result> ShouldBeSuccessAsync(this ValueTask<Result> task, string? message = null);
public static ValueTask<T> ShouldBeSuccessAsync<T>(this ValueTask<Result<T>> task, string? message = null);
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `result` / `task` | `in Result*`, `Task<Result*>`, or `ValueTask<Result*>` | Result outcome under test. | Asserts `IsSuccess == true` and `IsUninitialized == false`. | Required |
| `message` | `string?` | Optional custom assertion failure context. | Included in thrown assertion exception when non-null. | `null` |

### 3. Returns
Original `Result` or unwrapped `T` value on success.

### 4. Exceptions & Failure Contracts
- **Guard Exceptions**: Throws `ResultAssertionException` (or `ResultAssertionXUnitException` / `ResultAssertionNUnitException` when configured) if `IsFailure` or `IsUninitialized`.

### 5. Remarks
`Testing.XUnit` and `Testing.NUnit` provide `[ModuleInitializer]` packages (`UseXUnitExceptions()`, `UseNUnitExceptions()`) so failures integrate natively into test runners.

### 6. Basic Example
```csharp
using EricksonLopez.Result;
using EricksonLopez.Result.Testing;

int value = Result.Success(42).ShouldBeSuccess();
```

### 7. Advanced Example
```csharp
using System.Threading.Tasks;
using EricksonLopez.Result;
using EricksonLopez.Result.Testing;
using EricksonLopez.Result.Testing.XUnit;

ResultXUnitAssertionConfig.UseXUnitExceptions();
int value = await ValueTask.FromResult(Result.Success(42)).ShouldBeSuccessAsync("Expected valid order ID");
```

### 8. Best Practices
- Use `ShouldBeSuccessAsync` on `ValueTask<Result<T>>` directly instead of `.AsTask()` to avoid allocations and Coverlet deadlocks.

### 9. Performance Profile
- **Time Complexity**: $O(1)$ on success; 0 allocations on sync assertions.

### 10. Common Errors
- Forgetting to reference `EricksonLopez.Result.Testing.XUnit` or `.NUnit`, causing generic `ResultAssertionException` instead of native runner failures.

### 11. When to Use
- Unit and integration tests verifying `Result` / `Result<T>` outcomes.

### 12. When NOT to Use
- Production runtime code (`ResultAssertions` is strictly a test-time assertion library).

---

## `EricksonLopez.Result.Dapr.DaprResultStateExtensions.GetStateAndETagWithResultAsync`

### 1. Signature
```csharp
public static Task<Result<(T Value, string ETag)>> GetStateAndETagWithResultAsync<T>(
    this DaprClient daprClient,
    string storeName,
    string key,
    ConsistencyMode? consistencyMode = null,
    IReadOnlyDictionary<string, string>? metadata = null,
    CancellationToken cancellationToken = default);
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `daprClient` | `DaprClient` | Dapr client instance. | Must be non-null (`ArgumentNullException`). | Required |
| `storeName` | `string` | Dapr state store component name. | Must be non-null and non-whitespace (`ArgumentException`). | Required |
| `key` | `string` | State entry key. | Must be non-null and non-whitespace (`ArgumentException`). | Required |
| `consistencyMode` | `ConsistencyMode?` | Optional Dapr read consistency mode. | Uses component default when `null`. | `null` |
| `metadata` | `IReadOnlyDictionary<string, string>?` | Optional store request metadata. | Passed to Dapr state store when non-null. | `null` |
| `cancellationToken` | `CancellationToken` | Cooperative cancellation token. | Rethrows `OperationCanceledException` when canceled. | `default` |

### 3. Returns
`Task<Result<(T Value, string ETag)>>` with `DaprErrorCodes.StateNotFound` when ETag is absent, or `DaprErrorCodes.SidecarUnavailable` on `DaprException` / `RpcException`.

### 4. Exceptions & Failure Contracts
- **Guard Exceptions**: Throws `ArgumentNullException` if `daprClient` is `null`; rethrows `OperationCanceledException` when canceled.
- **Failure Contracts**: Checks `string.IsNullOrEmpty(etag)` (fixing v3 value-type false positives).

### 5. Remarks
Pair with `SaveStateWithResultAsync` and `DeleteStateWithResultAsync` for optimistic ETag concurrency (`DaprErrorCodes.EtagMismatch`).

### 6. Basic Example
```csharp
using System.Threading.Tasks;
using Dapr.Client;
using EricksonLopez.Result;
using EricksonLopez.Result.Dapr;

static Task<Result<(string Value, string ETag)>> LoadAsync(DaprClient client) =>
    client.GetStateAndETagWithResultAsync<string>("statestore", "order-1");
```

### 7. Advanced Example
```csharp
using System.Threading.Tasks;
using Dapr.Client;
using EricksonLopez.Result;
using EricksonLopez.Result.Dapr;

static async Task<Result<string>> IncrementAsync(DaprClient client)
{
    var state = await client.GetStateAndETagWithResultAsync<string>("statestore", "order-1");
    if (state.IsFailure) return state.Error;
    return await client.SaveStateWithResultAsync("statestore", "order-1", "updated", state.Value.ETag);
}
```

### 8. Best Practices
- Always pass the returned `ETag` into `SaveStateWithResultAsync` / `DeleteStateWithResultAsync`.

### 9. Performance Profile
- **Time Complexity**: Single Dapr sidecar gRPC call; zero reflection.

### 10. Common Errors
- Using `GetStateWithResultAsync<int>` in v3 expecting `default(int)` to be treated as missing; v4 checks ETag presence accurately.

### 11. When to Use
- Optimistic concurrency state updates against Dapr state stores.

### 12. When NOT to Use
- When ETag is not needed; use `GetStateWithResultAsync<T>`.

---

## `EricksonLopez.Result.Dapr.DaprResultPubSubExtensions.ToDaprTopicResult`

### 1. Signature
```csharp
public static Microsoft.AspNetCore.Http.IResult ToDaprTopicResult(this Result result);
public static Microsoft.AspNetCore.Http.IResult ToDaprTopicResult(this Result result, bool includeDescription);
public static Microsoft.AspNetCore.Http.IResult ToDaprTopicResult<T>(this Result<T> result);
public static Microsoft.AspNetCore.Http.IResult ToDaprTopicResult<T>(this Result<T> result, JsonTypeInfo<T> jsonTypeInfo, bool includeDescription = false);
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `result` | `Result` or `Result<T>` | Initialized outcome mapped to Dapr Pub/Sub HTTP response. | Must not be `IsUninitialized` (`InvalidOperationException`). | Required |
| `jsonTypeInfo` | `JsonTypeInfo<T>` | Source-generated type metadata for Native AOT `Result<T>` serialization. | Must be non-null (`ArgumentNullException`). | Required (`JsonTypeInfo` overload) |
| `includeDescription` | `bool` | Controls whether `Error.Description` is emitted in `DaprErrorResponse`. | Redacted when `false` to prevent information disclosure. | `false` |

### 3. Returns
`200 OK` on success (ACK), `503 Service Unavailable` on `Transient` / `IsRetryable` errors (RETRY), or `200 OK` with `{"status":"DROP"}` (`DaprErrorResponse`) on permanent errors (DROP).

### 4. Exceptions & Failure Contracts
- **Guard Exceptions**: Throws `InvalidOperationException` if `result.IsUninitialized`; throws `ArgumentNullException` if `jsonTypeInfo` is `null`.

### 5. Remarks
Under Native AOT, always prefer `ToDaprTopicResult(jsonTypeInfo)` or non-generic `Result.ToDaprTopicResult()`.

### 6. Basic Example
```csharp
using EricksonLopez.Result;
using EricksonLopez.Result.Dapr;

Microsoft.AspNetCore.Http.IResult resp = Result.Success().ToDaprTopicResult();
```

### 7. Advanced Example
```csharp
using System.Text.Json.Serialization.Metadata;
using EricksonLopez.Result;
using EricksonLopez.Result.Dapr;

static Microsoft.AspNetCore.Http.IResult HandleTopic<T>(Result<T> outcome, JsonTypeInfo<T> typeInfo) =>
    outcome.ToDaprTopicResult(typeInfo, includeDescription: false);
```

### 8. Best Practices
- Leave `includeDescription: false` in production to avoid leaking internal error text to sidecar logs.

### 9. Performance Profile
- **Time Complexity**: $O(1)$ using `DaprJsonSerializerContext.Default.DaprErrorResponse` (0 reflection).

### 10. Common Errors
- Passing `default(Result)` which throws `InvalidOperationException`.

### 11. When to Use
- Dapr HTTP Pub/Sub topic subscription endpoints.

### 12. When NOT to Use
- Standard REST HTTP endpoints; use `ResultHttpExtensions.ToHttpResult`.

---

## `EricksonLopez.Result.Grpc.GrpcErrorMapper.ToRpcException`

### 1. Signature
```csharp
public static StatusCode ToStatusCode(this ErrorType errorType);
public static RpcException ToRpcException(this Error error);
public static RpcException ToRpcException(this Error error, bool includeMetadata);
public static Error ToError(this RpcException rpcException);
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `errorType` / `error` | `ErrorType` or `Error` | Error classification or instance mapped to gRPC status and trailers. | `error` must be non-null (`ArgumentNullException`). | Required |
| `includeMetadata` | `bool` | Controls forwarding non-sensitive `Error.Metadata` as HTTP/2 trailers. | `ToRpcException(Error)` forwards `true`; 2-arg overload accepts explicit value. | `true` (1-arg) / Required (2-arg) |
| `rpcException` | `RpcException` | Client-side `RpcException` to reconstruct into `Error`. | Must be non-null (`ArgumentNullException`). | Required (`ToError`) |

### 3. Returns
gRPC `StatusCode`, `RpcException`, or reconstituted `Error`.

### 4. Exceptions & Failure Contracts
- **Guard Exceptions**: Throws `ArgumentNullException` if `error` or `rpcException` is `null`.

### 5. Remarks
Encodes non-ASCII trailer values with `%u%` percent-encoding and strips invalid `-bin` metadata keys to comply with HTTP/2 header rules.

### 6. Basic Example
```csharp
using EricksonLopez.Result;
using EricksonLopez.Result.Grpc;
using Grpc.Core;

RpcException ex = Error.NotFound("Order.Missing", "Missing").ToRpcException();
Error roundTripped = ex.ToError();
```

### 7. Advanced Example
```csharp
using EricksonLopez.Result;
using EricksonLopez.Result.Grpc;

var interceptor = new ResultServerInterceptor(includeExceptionDetails: false, includeMetadata: true);
StatusCode code = ErrorType.Conflict.ToStatusCode();
```

### 8. Best Practices
- Register `ResultServerInterceptor()` with parameterless defaults (`includeExceptionDetails: false, includeMetadata: false`) on public gRPC servers.

### 9. Performance Profile
- **Time Complexity**: $O(1)$ status switch + $O(m)$ over metadata entries when opted in.

### 10. Common Errors
- Enabling `includeMetadata: true` on untrusted external endpoints without redacting sensitive metadata keys.

### 11. When to Use
- gRPC service boundaries and gRPC client `AsyncUnaryCall<T>.ToResultAsync()` integrations.

### 12. When NOT to Use
- HTTP REST endpoints; use `EricksonLopez.Result.AspNetCore`.

---

## `EricksonLopez.Result.DomainErrors.Generators.DomainErrorsGenerator.Initialize`

### 1. Signature
```csharp
public void Initialize(IncrementalGeneratorInitializationContext context);
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `context` | `IncrementalGeneratorInitializationContext` | Roslyn incremental generator host context. | Supplied by the Roslyn compiler host during incremental initialization. | Required |

### 3. Returns
`void` (registers incremental pipeline transforming `*.errors.json` / `*.domainerrors.json` `AdditionalFiles` into static `Error` factory classes).

### 4. Exceptions & Failure Contracts
- **Guard Exceptions**: None; reports `RESULT_DOM_001`..`RESULT_DOM_004` warnings on invalid identifiers, duplicate methods, malformed JSON, or unrecognized enum strings.

### 5. Remarks
Zero-dependency RFC 8259 JSON parser with XML doc escaping and 100% Native AOT compatibility.

### 6. Basic Example
```xml
<ItemGroup>
  <AdditionalFiles Include="order.errors.json" />
  <ProjectReference Include="..\..\src\EricksonLopez.Result.DomainErrors.Generators\EricksonLopez.Result.DomainErrors.Generators.csproj"
                    OutputItemType="Analyzer"
                    ReferenceOutputAssembly="false" />
</ItemGroup>
```

### 7. Advanced Example
```csharp
// Consuming generated static factory from order.errors.json:
// Error notFound = OrderErrors.NotFound("ORD-98765");
```

### 8. Best Practices
- Include explicit `parameters` entries matching `{0}`, `{1}` format placeholders in `description`.

### 9. Performance Profile
- **Time Complexity**: Incremental compile-time generation only; 0 runtime reflection or JSON parsing.

### 10. Common Errors
- Missing `<AdditionalFiles Include="*.errors.json" />` in `.csproj` or misspelled `type` / `severity` / `retryability` values (`RESULT_DOM_004`).

### 11. When to Use
- Centralizing domain error catalogs in JSON with compile-time strongly-typed factory methods.

### 12. When NOT to Use
- One-off inline validation rules inside a single handler; use `Error.Validation(...)` or `Error.Sentinel(...)`.
