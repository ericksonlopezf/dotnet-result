// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace EricksonLopez.Result.Tests.Audit;

public sealed class CoreNullAndGuardContractTests
{
    [Fact]
    public void Result_AllMethods_EnforceNullParameterNamesAndUninitializedGuards()
    {
        var err = Error.Failure("Core.Guard", "Guard failure");
        Result ok = Result.Success();
        Result fail = Result.Failure(err);
        Result uninit = default;

        Assert.Throws<ArgumentNullException>("error", () => Result.Failure(null!));
        Assert.Throws<ArgumentNullException>("error", () => Result.Failure<int>(null!));

        Assert.Throws<ArgumentNullException>("onSuccess", () => ok.Match<int>(null!, _ => 1));
        Assert.Throws<ArgumentNullException>("onFailure", () => ok.Match(() => 1, null!));
        Assert.Throws<InvalidOperationException>(() => uninit.Match(() => 1, _ => 2));

        Assert.Throws<ArgumentNullException>("onSuccess", () => ok.Match<int, int>(1, null!, (_, _) => 1));
        Assert.Throws<ArgumentNullException>("onFailure", () => ok.Match(1, _ => 1, null!));
        Assert.Throws<InvalidOperationException>(() => uninit.Match(1, _ => 1, (_, _) => 2));

        Assert.Throws<ArgumentNullException>("onSuccess", () => ok.Execute(null!, _ => { }));
        Assert.Throws<ArgumentNullException>("onFailure", () => ok.Execute(() => { }, null!));
        Assert.Throws<InvalidOperationException>(() => uninit.Execute(() => { }, _ => { }));

        Assert.Throws<ArgumentNullException>("onSuccess", () => ok.Execute(1, null!, (_, _) => { }));
        Assert.Throws<ArgumentNullException>("onFailure", () => ok.Execute(1, _ => { }, null!));
        Assert.Throws<InvalidOperationException>(() => uninit.Execute(1, _ => { }, (_, _) => { }));

        Assert.Throws<ArgumentNullException>("onFailure", () => ok.MapFailure(null!, 1));
        Assert.Throws<InvalidOperationException>(() => uninit.MapFailure(_ => 1, 2));

        Assert.Throws<ArgumentNullException>("onFailure", () => ok.MapFailure(1, null!, 1));
        Assert.Throws<InvalidOperationException>(() => uninit.MapFailure(1, (_, _) => 1, 2));

        Assert.Throws<ArgumentNullException>("mapper", () => ok.Map<int>(null!));
        Assert.Throws<InvalidOperationException>(() => uninit.Map(() => 1));

        Assert.Throws<ArgumentNullException>("mapper", () => ok.Map<int, int>(1, null!));
        Assert.Throws<InvalidOperationException>(() => uninit.Map(1, _ => 1));

        Assert.Throws<ArgumentNullException>("bind", () => ok.Bind((Func<Result>)null!));
        Assert.Throws<InvalidOperationException>(() => uninit.Bind(() => Result.Success()));
        Assert.Throws<InvalidOperationException>(() => ok.Bind(() => default(Result)));

        Assert.Throws<ArgumentNullException>("bind", () => ok.Bind(1, (Func<int, Result>)null!));
        Assert.Throws<InvalidOperationException>(() => uninit.Bind(1, _ => Result.Success()));
        Assert.Throws<InvalidOperationException>(() => ok.Bind(1, _ => default(Result)));

        Assert.Throws<ArgumentNullException>("bind", () => ok.Bind((Func<Result<int>>)null!));
        Assert.Throws<InvalidOperationException>(() => uninit.Bind(() => Result.Success(1)));
        Assert.Throws<InvalidOperationException>(() => ok.Bind(() => default(Result<int>)));

        Assert.Throws<ArgumentNullException>("bind", () => ok.Bind(1, (Func<int, Result<int>>)null!));
        Assert.Throws<InvalidOperationException>(() => uninit.Bind(1, _ => Result.Success(1)));
        Assert.Throws<InvalidOperationException>(() => ok.Bind(1, _ => default(Result<int>)));

        Assert.Throws<ArgumentNullException>("onSuccess", () => ok.TapOnSuccess(null!));
        Assert.Throws<InvalidOperationException>(() => uninit.TapOnSuccess(() => { }));

        Assert.Throws<ArgumentNullException>("onSuccess", () => ok.TapOnSuccess(1, null!));
        Assert.Throws<InvalidOperationException>(() => uninit.TapOnSuccess(1, _ => { }));

        Assert.Throws<ArgumentNullException>("onSuccess", () => ok.Tap(null!));
        Assert.Throws<ArgumentNullException>("onSuccess", () => ok.Tap(1, null!));

        Assert.Throws<ArgumentNullException>("onFailure", () => fail.TapOnFailure(null!));
        Assert.Throws<InvalidOperationException>(() => uninit.TapOnFailure(_ => { }));

        Assert.Throws<ArgumentNullException>("onFailure", () => fail.TapOnFailure(1, null!));
        Assert.Throws<InvalidOperationException>(() => uninit.TapOnFailure(1, (_, _) => { }));

        Assert.Throws<ArgumentNullException>("predicate", () => ok.Ensure(null!, err));
        Assert.Throws<ArgumentNullException>("error", () => ok.Ensure(() => true, (Error)null!));
        Assert.Throws<InvalidOperationException>(() => uninit.Ensure(() => true, err));

        Assert.Throws<ArgumentNullException>("predicate", () => ok.Ensure(1, null!, err));
        Assert.Throws<ArgumentNullException>("error", () => ok.Ensure(1, _ => true, (Error)null!));
        Assert.Throws<InvalidOperationException>(() => uninit.Ensure(1, _ => true, err));

        Assert.Throws<ArgumentNullException>("predicate", () => ok.Ensure((Func<bool>)null!, () => err));
        Assert.Throws<ArgumentNullException>("errorFactory", () => ok.Ensure(() => true, (Func<Error>)null!));
        Assert.Throws<InvalidOperationException>(() => uninit.Ensure(() => true, () => err));

        Assert.Throws<ArgumentNullException>("predicate", () => ok.Ensure(1, (Func<int, bool>)null!, () => err));
        Assert.Throws<ArgumentNullException>("errorFactory", () => ok.Ensure(1, _ => true, (Func<Error>)null!));
        Assert.Throws<InvalidOperationException>(() => uninit.Ensure(1, _ => true, () => err));

        Assert.Throws<ArgumentNullException>("predicate", () => ok.Ensure(1, (Func<int, bool>)null!, _ => err));
        Assert.Throws<ArgumentNullException>("errorFactory", () => ok.Ensure(1, _ => true, (Func<int, Error>)null!));
        Assert.Throws<InvalidOperationException>(() => uninit.Ensure(1, _ => true, _ => err));

        Assert.Throws<ArgumentNullException>("action", () => ok.Inspect(null!));
        Assert.Throws<InvalidOperationException>(() => uninit.Inspect(_ => { }));

        Assert.Throws<ArgumentNullException>("action", () => ok.Inspect(1, null!));
        Assert.Throws<InvalidOperationException>(() => uninit.Inspect(1, (_, _) => { }));

        Assert.Throws<ArgumentNullException>("recovery", () => fail.Recover(null!));
        Assert.Throws<InvalidOperationException>(() => uninit.Recover(_ => Result.Success()));
        Assert.Throws<InvalidOperationException>(() => fail.Recover(_ => default(Result)));

        Assert.Throws<ArgumentNullException>("recovery", () => fail.Recover(1, null!));
        Assert.Throws<InvalidOperationException>(() => uninit.Recover(1, (_, _) => Result.Success()));
        Assert.Throws<InvalidOperationException>(() => fail.Recover(1, (_, _) => default(Result)));

        Assert.Throws<ArgumentNullException>("action", () => Result.Try((Action)null!, _ => err));
        Assert.Throws<ArgumentNullException>("errorHandler", () => Result.Try(() => { }, null!));
        Assert.Throws<ArgumentNullException>("action", () => Result.Try(1, (Action)null!, (_, _) => err));
        Assert.Throws<ArgumentNullException>("errorHandler", () => Result.Try(1, () => { }, null!));
        Assert.Throws<ArgumentNullException>("action", () => Result.Try(1, (Action<int>)null!, (_, _) => err));
        Assert.Throws<ArgumentNullException>("errorHandler", () => Result.Try(1, (int _) => { }, null!));
    }

    [Fact]
    public void ResultOfT_AllMethods_EnforceNullParameterNamesAndUninitializedGuards()
    {
        var err = Error.Failure("Core.GuardT", "Guard failure");
        Result<int> ok = Result.Success(42);
        Result<int> fail = Result.Failure<int>(err);
        Result<int> uninit = default;

        Assert.Throws<ArgumentNullException>("mapper", () => ok.Map<int>(null!));
        Assert.Throws<InvalidOperationException>(() => uninit.Map(x => x));

        Assert.Throws<ArgumentNullException>("mapper", () => ok.Map<int, int>(1, null!));
        Assert.Throws<InvalidOperationException>(() => uninit.Map(1, (_, x) => x));

        Assert.Throws<ArgumentNullException>("bind", () => ok.Bind((Func<int, Result<int>>)null!));
        Assert.Throws<InvalidOperationException>(() => uninit.Bind(x => Result.Success(x)));
        Assert.Throws<InvalidOperationException>(() => ok.Bind(_ => default(Result<int>)));

        Assert.Throws<ArgumentNullException>("bind", () => ok.Bind(1, (Func<int, int, Result<int>>)null!));
        Assert.Throws<InvalidOperationException>(() => uninit.Bind(1, (_, x) => Result.Success(x)));
        Assert.Throws<InvalidOperationException>(() => ok.Bind(1, (_, _) => default(Result<int>)));

        Assert.Throws<ArgumentNullException>("bind", () => ok.Bind((Func<int, Result>)null!));
        Assert.Throws<InvalidOperationException>(() => uninit.Bind(_ => Result.Success()));
        Assert.Throws<InvalidOperationException>(() => ok.Bind(_ => default(Result)));

        Assert.Throws<ArgumentNullException>("bind", () => ok.Bind(1, (Func<int, int, Result>)null!));
        Assert.Throws<InvalidOperationException>(() => uninit.Bind(1, (_, _) => Result.Success()));
        Assert.Throws<InvalidOperationException>(() => ok.Bind(1, (_, _) => default(Result)));

        Assert.Throws<ArgumentNullException>("onSuccess", () => ok.Match<int>(null!, _ => 0));
        Assert.Throws<ArgumentNullException>("onFailure", () => ok.Match(x => x, null!));
        Assert.Throws<InvalidOperationException>(() => uninit.Match(x => x, _ => 0));

        Assert.Throws<ArgumentNullException>("onSuccess", () => ok.Match<int, int>(1, null!, (_, _) => 0));
        Assert.Throws<ArgumentNullException>("onFailure", () => ok.Match(1, (_, x) => x, null!));
        Assert.Throws<InvalidOperationException>(() => uninit.Match(1, (_, x) => x, (_, _) => 0));

        Assert.Throws<ArgumentNullException>("onSuccess", () => ok.Execute(null!, _ => { }));
        Assert.Throws<ArgumentNullException>("onFailure", () => ok.Execute(_ => { }, null!));
        Assert.Throws<InvalidOperationException>(() => uninit.Execute(_ => { }, _ => { }));

        Assert.Throws<ArgumentNullException>("onSuccess", () => ok.Execute(1, null!, (_, _) => { }));
        Assert.Throws<ArgumentNullException>("onFailure", () => ok.Execute(1, (_, _) => { }, null!));
        Assert.Throws<InvalidOperationException>(() => uninit.Execute(1, (_, _) => { }, (_, _) => { }));

        Assert.Throws<ArgumentNullException>("onFailure", () => ok.MapFailure(null!, 1));
        Assert.Throws<InvalidOperationException>(() => uninit.MapFailure(_ => 1, 0));

        Assert.Throws<ArgumentNullException>("onFailure", () => ok.MapFailure(1, null!, 1));
        Assert.Throws<InvalidOperationException>(() => uninit.MapFailure(1, (_, _) => 1, 0));

        Assert.Throws<ArgumentNullException>("action", () => ok.TapOnSuccess(null!));
        Assert.Throws<InvalidOperationException>(() => uninit.TapOnSuccess(_ => { }));

        Assert.Throws<ArgumentNullException>("action", () => ok.TapOnSuccess(1, null!));
        Assert.Throws<InvalidOperationException>(() => uninit.TapOnSuccess(1, (_, _) => { }));

        Assert.Throws<ArgumentNullException>("action", () => fail.TapOnFailure(null!));
        Assert.Throws<InvalidOperationException>(() => uninit.TapOnFailure(_ => { }));

        Assert.Throws<ArgumentNullException>("action", () => fail.TapOnFailure(1, null!));
        Assert.Throws<InvalidOperationException>(() => uninit.TapOnFailure(1, (_, _) => { }));

        Assert.Throws<ArgumentNullException>("predicate", () => ok.Ensure((Func<int, bool>)null!, err));
        Assert.Throws<ArgumentNullException>("error", () => ok.Ensure(_ => true, (Error)null!));
        Assert.Throws<InvalidOperationException>(() => uninit.Ensure(_ => true, err));

        Assert.Throws<ArgumentNullException>("predicate", () => ok.Ensure(1, (Func<int, int, bool>)null!, err));
        Assert.Throws<ArgumentNullException>("error", () => ok.Ensure(1, (_, _) => true, (Error)null!));
        Assert.Throws<InvalidOperationException>(() => uninit.Ensure(1, (_, _) => true, err));

        Assert.Throws<ArgumentNullException>("predicate", () => ok.Ensure((Func<int, bool>)null!, () => err));
        Assert.Throws<ArgumentNullException>("errorFactory", () => ok.Ensure(_ => true, (Func<Error>)null!));
        Assert.Throws<InvalidOperationException>(() => uninit.Ensure(_ => true, () => err));

        Assert.Throws<ArgumentNullException>("predicate", () => ok.Ensure(1, (Func<int, int, bool>)null!, () => err));
        Assert.Throws<ArgumentNullException>("errorFactory", () => ok.Ensure(1, (_, _) => true, (Func<Error>)null!));
        Assert.Throws<InvalidOperationException>(() => uninit.Ensure(1, (_, _) => true, () => err));

        Assert.Throws<ArgumentNullException>("predicate", () => ok.Ensure((Func<int, bool>)null!, _ => err));
        Assert.Throws<ArgumentNullException>("errorFactory", () => ok.Ensure(_ => true, (Func<int, Error>)null!));
        Assert.Throws<InvalidOperationException>(() => uninit.Ensure(_ => true, _ => err));

        Assert.Throws<ArgumentNullException>("predicate", () => ok.Ensure(1, (Func<int, int, bool>)null!, (_, _) => err));
        Assert.Throws<ArgumentNullException>("errorFactory", () => ok.Ensure(1, (_, _) => true, (Func<int, int, Error>)null!));
        Assert.Throws<InvalidOperationException>(() => uninit.Ensure(1, (_, _) => true, (_, _) => err));

        Assert.Throws<ArgumentNullException>("recovery", () => fail.Recover(null!));
        Assert.Throws<InvalidOperationException>(() => uninit.Recover(_ => Result.Success(1)));
        Assert.Throws<InvalidOperationException>(() => fail.Recover(_ => default(Result<int>)));

        Assert.Throws<ArgumentNullException>("recovery", () => fail.Recover(1, null!));
        Assert.Throws<InvalidOperationException>(() => uninit.Recover(1, (_, _) => Result.Success(1)));
        Assert.Throws<InvalidOperationException>(() => fail.Recover(1, (_, _) => default(Result<int>)));

        Assert.Throws<ArgumentNullException>("action", () => ok.Inspect(null!));
        Assert.Throws<InvalidOperationException>(() => uninit.Inspect(_ => { }));

        Assert.Throws<ArgumentNullException>("action", () => ok.Inspect(1, null!));
        Assert.Throws<InvalidOperationException>(() => uninit.Inspect(1, (_, _) => { }));

        Assert.Throws<ArgumentNullException>("fallback", () => fail.GetValueOrFallback((Func<Error, int>)null!));
        Assert.Throws<InvalidOperationException>(() => uninit.GetValueOrFallback(_ => 0));

        Assert.Throws<ArgumentNullException>("fallback", () => fail.GetValueOrFallback(1, null!));
        Assert.Throws<InvalidOperationException>(() => uninit.GetValueOrFallback(1, (_, _) => 0));

        Assert.Throws<ArgumentNullException>("mapper", () => fail.MapError(null!));
        Assert.Throws<InvalidOperationException>(() => uninit.MapError(e => e));

        Assert.Throws<ArgumentNullException>("mapper", () => fail.MapError(1, null!));
        Assert.Throws<InvalidOperationException>(() => uninit.MapError(1, (_, e) => e));

        Assert.Throws<InvalidOperationException>(() => uninit.DiscardValue());
    }

    [Fact]
    public void ErrorBuilder_UninitializedAndArgumentGuards_ThrowExpectedExceptions()
    {
        ErrorBuilder uninit = default;
        var sampleErr = Error.Validation("B.1", "Bad");

        Assert.Throws<InvalidOperationException>(() => uninit.WithType(ErrorType.Domain));
        Assert.Throws<InvalidOperationException>(() => uninit.WithSeverity(ErrorSeverity.Critical));
        Assert.Throws<InvalidOperationException>(() => uninit.WithRetryability(ErrorRetryability.Transient));
        Assert.Throws<InvalidOperationException>(() => uninit.WithTraceId("t"));
        Assert.Throws<InvalidOperationException>(() => uninit.WithTraceId(ActivityTraceId.CreateRandom()));
        Assert.Throws<InvalidOperationException>(() => uninit.WithCorrelationId("c"));
        Assert.Throws<InvalidOperationException>(() => uninit.WithDescriptionKey("k"));
        Assert.Throws<InvalidOperationException>(() => uninit.WithMetadata("k", 1));
        Assert.Throws<InvalidOperationException>(() => uninit.WithMetadata(new Dictionary<string, object> { ["k"] = 1 }));
        Assert.Throws<InvalidOperationException>(() => uninit.WithInnerError(sampleErr));
        Assert.Throws<InvalidOperationException>(() => uninit.WithInnerErrors(ImmutableArray.Create(sampleErr)));
        Assert.Throws<InvalidOperationException>(() => uninit.WithInnerErrors(new[] { sampleErr }));
        Assert.Throws<InvalidOperationException>(() => uninit.Build());

        var builder = Error.Create("B.Valid", "Valid description");
        Assert.Throws<ArgumentException>("key", () => builder.WithMetadata("   ", 1));
        Assert.Throws<ArgumentNullException>("entries", () => builder.WithMetadata((IEnumerable<KeyValuePair<string, object>>)null!));
        Assert.Throws<ArgumentNullException>("innerError", () => builder.WithInnerError(null!));
        Assert.Throws<ArgumentException>("innerErrors", () => builder.WithInnerErrors(ImmutableArray.Create<Error>(new Error[] { null! })));
        Assert.Throws<ArgumentNullException>("innerErrors", () => builder.WithInnerErrors((IEnumerable<Error>)null!));
        Assert.Throws<ArgumentException>("innerErrors", () => builder.WithInnerErrors(new Error[] { null! }));
    }

    [Fact]
    public void ResultSyncExtensions_And_LinqExtensions_EnforceNullAndUninitializedGuards()
    {
        var err = Error.Failure("Core.Sync", "Sync guard");
        Result<int> ok = Result.Success(10);
        Result<int> fail = Result.Failure<int>(err);
        Result<int> uninit = default;

        Assert.Throws<ArgumentNullException>("mapper", () => ResultSyncExtensions.Map<int, int>(in ok, null!));
        Assert.Throws<InvalidOperationException>(() => ResultSyncExtensions.Map(in uninit, x => x));

        Assert.Throws<ArgumentNullException>("mapper", () => ResultSyncExtensions.Map<int, int, int>(in ok, 1, null!));
        Assert.Throws<InvalidOperationException>(() => ResultSyncExtensions.Map(in uninit, 1, (_, x) => x));

        Assert.Throws<ArgumentNullException>("bind", () => ResultSyncExtensions.Bind<int, int>(in ok, null!));
        Assert.Throws<InvalidOperationException>(() => ResultSyncExtensions.Bind(in uninit, x => Result.Success(x)));
        Assert.Throws<InvalidOperationException>(() => ResultSyncExtensions.Bind(in ok, _ => default(Result<int>)));

        Assert.Throws<ArgumentNullException>("bind", () => ResultSyncExtensions.Bind<int, int, int>(in ok, 1, null!));
        Assert.Throws<InvalidOperationException>(() => ResultSyncExtensions.Bind(in uninit, 1, (_, x) => Result.Success(x)));
        Assert.Throws<InvalidOperationException>(() => ResultSyncExtensions.Bind(in ok, 1, (_, _) => default(Result<int>)));

        Assert.Throws<ArgumentNullException>("predicate", () => ResultSyncExtensions.Ensure(in ok, null!, err));
        Assert.Throws<ArgumentNullException>("error", () => ResultSyncExtensions.Ensure(in ok, _ => true, (Error)null!));
        Assert.Throws<InvalidOperationException>(() => ResultSyncExtensions.Ensure(in uninit, _ => true, err));

        Assert.Throws<ArgumentNullException>("predicate", () => ResultSyncExtensions.Ensure(in ok, null!, () => err));
        Assert.Throws<ArgumentNullException>("errorFactory", () => ResultSyncExtensions.Ensure(in ok, _ => true, (Func<Error>)null!));
        Assert.Throws<InvalidOperationException>(() => ResultSyncExtensions.Ensure(in uninit, _ => true, () => err));

        Assert.Throws<ArgumentNullException>("predicate", () => ResultSyncExtensions.Ensure(in ok, null!, _ => err));
        Assert.Throws<ArgumentNullException>("errorFactory", () => ResultSyncExtensions.Ensure(in ok, _ => true, (Func<int, Error>)null!));
        Assert.Throws<InvalidOperationException>(() => ResultSyncExtensions.Ensure(in uninit, _ => true, _ => err));

        Assert.Throws<ArgumentNullException>("predicate", () => ResultSyncExtensions.Ensure(in ok, 1, null!, err));
        Assert.Throws<ArgumentNullException>("error", () => ResultSyncExtensions.Ensure(in ok, 1, (_, _) => true, (Error)null!));
        Assert.Throws<InvalidOperationException>(() => ResultSyncExtensions.Ensure(in uninit, 1, (_, _) => true, err));

        Assert.Throws<ArgumentNullException>("predicate", () => ResultSyncExtensions.Ensure(in ok, 1, null!, (Func<int, Error>)(_ => err)));
        Assert.Throws<ArgumentNullException>("errorFactory", () => ResultSyncExtensions.Ensure(in ok, 1, (_, _) => true, (Func<int, Error>)null!));
        Assert.Throws<InvalidOperationException>(() => ResultSyncExtensions.Ensure(in uninit, 1, (_, _) => true, _ => err));

        Assert.Throws<ArgumentNullException>("predicate", () => ResultSyncExtensions.Ensure(in ok, 1, null!, (_, _) => err));
        Assert.Throws<ArgumentNullException>("errorFactory", () => ResultSyncExtensions.Ensure(in ok, 1, (_, _) => true, (Func<int, int, Error>)null!));
        Assert.Throws<InvalidOperationException>(() => ResultSyncExtensions.Ensure(in uninit, 1, (_, _) => true, (_, _) => err));

        Assert.Throws<ArgumentNullException>("onSuccess", () => ResultSyncExtensions.Match<int, int>(in ok, null!, _ => 0));
        Assert.Throws<ArgumentNullException>("onFailure", () => ResultSyncExtensions.Match(in ok, x => x, null!));
        Assert.Throws<InvalidOperationException>(() => ResultSyncExtensions.Match(in uninit, x => x, _ => 0));

        Assert.Throws<ArgumentNullException>("onSuccess", () => ResultSyncExtensions.Match<int, int, int>(in ok, 1, null!, (_, _) => 0));
        Assert.Throws<ArgumentNullException>("onFailure", () => ResultSyncExtensions.Match(in ok, 1, (_, x) => x, null!));
        Assert.Throws<InvalidOperationException>(() => ResultSyncExtensions.Match(in uninit, 1, (_, x) => x, (_, _) => 0));

        Assert.False(ResultSyncExtensions.TryGetValue(in uninit, out _));
        Assert.False(ResultSyncExtensions.TryGetValue(in fail, out _));
        Assert.Equal(-1, ResultSyncExtensions.GetValueOrDefault(in uninit, -1));
        Assert.Equal(-1, ResultSyncExtensions.GetValueOrDefault(in fail, -1));

        Assert.Throws<ArgumentNullException>("selector", () => ResultLinqExtensions.Select<int, int>(in ok, null!));
        Assert.Throws<InvalidOperationException>(() => ResultLinqExtensions.Select(in uninit, x => x));

        Assert.Throws<ArgumentNullException>("collectionSelector", () => ResultLinqExtensions.SelectMany<int, int, int>(in ok, null!, (a, b) => a + b));
        Assert.Throws<ArgumentNullException>("resultSelector", () => ResultLinqExtensions.SelectMany<int, int, int>(in ok, x => Result.Success(x), null!));
        Assert.Throws<InvalidOperationException>(() => ResultLinqExtensions.SelectMany(in uninit, x => Result.Success(x), (a, b) => a + b));
        Assert.Throws<InvalidOperationException>(() => ResultLinqExtensions.SelectMany(in ok, _ => default(Result<int>), (a, b) => a + b));

        Assert.Throws<ArgumentNullException>("predicate", () => ResultLinqExtensions.Where(in ok, null!));
        Assert.Throws<InvalidOperationException>(() => ResultLinqExtensions.Where(in uninit, _ => true));
        Assert.Equal("Result.FilteredOut", ResultLinqExtensions.Where(in ok, _ => false).Error.Code);
    }

    [Fact]
    public async Task Try_And_TryAsync_AllOverloads_EnforceNullParameterNames()
    {
        var err = Error.Failure("Core.Try", "Try guard");

        Assert.Throws<ArgumentNullException>("func", () => Result.Try((Func<int>)null!, _ => err));
        Assert.Throws<ArgumentNullException>("errorHandler", () => Result.Try(() => 1, null!));
        Assert.Throws<ArgumentNullException>("func", () => Result.Try(1, (Func<int>)null!, (_, _) => err));
        Assert.Throws<ArgumentNullException>("errorHandler", () => Result.Try(1, () => 1, null!));
        Assert.Throws<ArgumentNullException>("func", () => Result.Try(1, (Func<int, int>)null!, (_, _) => err));
        Assert.Throws<ArgumentNullException>("errorHandler", () => Result.Try(1, (int x) => x, null!));

        await Assert.ThrowsAsync<ArgumentNullException>("action", () => Result.TryAsync((Func<Task>)null!, _ => err));
        await Assert.ThrowsAsync<ArgumentNullException>("errorHandler", () => Result.TryAsync(() => Task.CompletedTask, null!));
        await Assert.ThrowsAsync<ArgumentNullException>("action", () => Result.TryAsync((Func<CancellationToken, Task>)null!, _ => err));
        await Assert.ThrowsAsync<ArgumentNullException>("errorHandler", () => Result.TryAsync(_ => Task.CompletedTask, null!));

        await Assert.ThrowsAsync<ArgumentNullException>("func", () => Result.TryAsync((Func<Task<int>>)null!, _ => err));
        await Assert.ThrowsAsync<ArgumentNullException>("errorHandler", () => Result.TryAsync(() => Task.FromResult(1), null!));
        await Assert.ThrowsAsync<ArgumentNullException>("func", () => Result.TryAsync((Func<CancellationToken, Task<int>>)null!, _ => err));
        await Assert.ThrowsAsync<ArgumentNullException>("errorHandler", () => Result.TryAsync(_ => Task.FromResult(1), null!));

        await Assert.ThrowsAsync<ArgumentNullException>("action", () => Result.TryAsyncValue((Func<ValueTask>)null!, _ => err).AsTask());
        await Assert.ThrowsAsync<ArgumentNullException>("errorHandler", () => Result.TryAsyncValue(() => ValueTask.CompletedTask, null!).AsTask());
        await Assert.ThrowsAsync<ArgumentNullException>("action", () => Result.TryAsyncValue((Func<CancellationToken, ValueTask>)null!, _ => err).AsTask());
        await Assert.ThrowsAsync<ArgumentNullException>("errorHandler", () => Result.TryAsyncValue(_ => ValueTask.CompletedTask, null!).AsTask());

        await Assert.ThrowsAsync<ArgumentNullException>("func", () => Result.TryAsyncValue((Func<ValueTask<int>>)null!, _ => err).AsTask());
        await Assert.ThrowsAsync<ArgumentNullException>("errorHandler", () => Result.TryAsyncValue(() => ValueTask.FromResult(1), null!).AsTask());
        await Assert.ThrowsAsync<ArgumentNullException>("func", () => Result.TryAsyncValue((Func<CancellationToken, ValueTask<int>>)null!, _ => err).AsTask());
        await Assert.ThrowsAsync<ArgumentNullException>("errorHandler", () => Result.TryAsyncValue(_ => ValueTask.FromResult(1), null!).AsTask());

        await Assert.ThrowsAsync<ArgumentNullException>("func", () => Result.TryAsyncValue(1, (Func<ValueTask<int>>)null!, (_, _) => err).AsTask());
        await Assert.ThrowsAsync<ArgumentNullException>("errorHandler", () => Result.TryAsyncValue(1, () => ValueTask.FromResult(1), null!).AsTask());
        await Assert.ThrowsAsync<ArgumentNullException>("func", () => Result.TryAsyncValue(1, (Func<CancellationToken, ValueTask<int>>)null!, (_, _) => err).AsTask());
        await Assert.ThrowsAsync<ArgumentNullException>("errorHandler", () => Result.TryAsyncValue(1, _ => ValueTask.FromResult(1), null!).AsTask());
    }

    [Fact]
    public async Task Combine_And_ValidateAll_EnforceNullAndUninitializedGuards()
    {
        Assert.Throws<ArgumentNullException>("results", () => Result.Combine((Result[])null!));
        Assert.Throws<ArgumentNullException>("results", () => Result.Combine((IEnumerable<Result>)null!));
        Assert.Throws<ArgumentNullException>("results", () => Result.Combine((Result<int>[])null!));
        Assert.Throws<ArgumentNullException>("results", () => Result.Combine((IEnumerable<Result<int>>)null!));

        await Assert.ThrowsAsync<ArgumentNullException>("validators", () => Result.ValidateAllAsync((IReadOnlyList<Func<CancellationToken, Task<Result>>>)null!));
        await Assert.ThrowsAsync<ArgumentNullException>("validator", () => Result.ValidateAllAsync(new Func<CancellationToken, Task<Result>>[] { null! }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => Result.ValidateAllAsync(new Func<CancellationToken, Task<Result>>[] { _ => Task.FromResult(default(Result)) }));

        await Assert.ThrowsAsync<ArgumentNullException>("validators", () => Result.ValidateAllAsync(1, (IReadOnlyList<Func<int, CancellationToken, Task<Result>>>)null!));
        await Assert.ThrowsAsync<ArgumentNullException>("validator", () => Result.ValidateAllAsync(1, new Func<int, CancellationToken, Task<Result>>[] { null! }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => Result.ValidateAllAsync(1, new Func<int, CancellationToken, Task<Result>>[] { (_, _) => Task.FromResult(default(Result)) }));

        await Assert.ThrowsAsync<ArgumentNullException>("validators", () => Result.ValidateAllAsync((IReadOnlyList<Func<CancellationToken, ValueTask<Result>>>)null!).AsTask());
        await Assert.ThrowsAsync<ArgumentNullException>("validator", () => Result.ValidateAllAsync(new Func<CancellationToken, ValueTask<Result>>[] { null! }).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => Result.ValidateAllAsync(new Func<CancellationToken, ValueTask<Result>>[] { _ => ValueTask.FromResult(default(Result)) }).AsTask());

        await Assert.ThrowsAsync<ArgumentNullException>("validators", () => Result.ValidateAllAsync(1, (IReadOnlyList<Func<int, CancellationToken, ValueTask<Result>>>)null!).AsTask());
        await Assert.ThrowsAsync<ArgumentNullException>("validator", () => Result.ValidateAllAsync(1, new Func<int, CancellationToken, ValueTask<Result>>[] { null! }).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => Result.ValidateAllAsync(1, new Func<int, CancellationToken, ValueTask<Result>>[] { (_, _) => ValueTask.FromResult(default(Result)) }).AsTask());

        await Assert.ThrowsAsync<ArgumentNullException>("validators", () => Result.ValidateAllParallelAsync((IReadOnlyList<Func<CancellationToken, Task<Result>>>)null!));
        await Assert.ThrowsAsync<ArgumentNullException>(() => Result.ValidateAllParallelAsync(new Func<CancellationToken, Task<Result>>[] { null! }));
        await Assert.ThrowsAsync<ArgumentNullException>("task", () => Result.ValidateAllParallelAsync(new Func<CancellationToken, Task<Result>>[] { _ => null! }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => Result.ValidateAllParallelAsync(new Func<CancellationToken, Task<Result>>[] { _ => Task.FromResult(default(Result)) }));

        await Assert.ThrowsAsync<ArgumentNullException>("validators", () => Result.ValidateAllParallelAsync(1, (IReadOnlyList<Func<int, CancellationToken, Task<Result>>>)null!));
        await Assert.ThrowsAsync<ArgumentNullException>(() => Result.ValidateAllParallelAsync(1, new Func<int, CancellationToken, Task<Result>>[] { null! }));
        await Assert.ThrowsAsync<ArgumentNullException>("task", () => Result.ValidateAllParallelAsync(1, new Func<int, CancellationToken, Task<Result>>[] { (_, _) => null! }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => Result.ValidateAllParallelAsync(1, new Func<int, CancellationToken, Task<Result>>[] { (_, _) => Task.FromResult(default(Result)) }));
    }

    [Fact]
    public void ResultExtensions_TaskOverloads_EnforceNullParameterNamesSynchronously()
    {
        var err = Error.Failure("Core.Task", "Task guard");
        Task<Result<int>> okT = Task.FromResult(Result.Success(1));
        Task<Result> ok = Task.FromResult(Result.Success());

        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.Map<int, int>(null!, x => x); });
        Assert.Throws<ArgumentNullException>("mapper", () => { _ = okT.Map((Func<int, int>)null!); });
        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.Map<int, int, int>(null!, 1, (_, x) => x); });
        Assert.Throws<ArgumentNullException>("mapper", () => { _ = okT.Map(1, (Func<int, int, int>)null!); });
        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.Map<int, int>(null!, x => Task.FromResult(x)); });
        Assert.Throws<ArgumentNullException>("mapper", () => { _ = okT.Map((Func<int, Task<int>>)null!); });
        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.Map<int, int, int>(null!, 1, (_, x) => Task.FromResult(x)); });
        Assert.Throws<ArgumentNullException>("mapper", () => { _ = okT.Map(1, (Func<int, int, Task<int>>)null!); });

        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.Bind<int, int>(null!, x => Result.Success(x)); });
        Assert.Throws<ArgumentNullException>("bind", () => { _ = okT.Bind((Func<int, Result<int>>)null!); });
        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.Bind<int, int, int>(null!, 1, (_, x) => Result.Success(x)); });
        Assert.Throws<ArgumentNullException>("bind", () => { _ = okT.Bind(1, (Func<int, int, Result<int>>)null!); });
        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.Bind<int, int>(null!, x => Task.FromResult(Result.Success(x))); });
        Assert.Throws<ArgumentNullException>("bind", () => { _ = okT.Bind((Func<int, Task<Result<int>>>)null!); });
        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.Bind<int>(null!, _ => Task.FromResult(Result.Success())); });
        Assert.Throws<ArgumentNullException>("bind", () => { _ = okT.Bind((Func<int, Task<Result>>)null!); });
        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.Bind<int>(null!, _ => Result.Success()); });
        Assert.Throws<ArgumentNullException>("bind", () => { _ = okT.Bind((Func<int, Result>)null!); });
        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.Bind<int, int>(null!, 1, (_, _) => Result.Success()); });
        Assert.Throws<ArgumentNullException>("bind", () => { _ = okT.Bind(1, (Func<int, int, Result>)null!); });

        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.Match<int, int>(null!, x => x, _ => 0); });
        Assert.Throws<ArgumentNullException>("onSuccess", () => { _ = okT.Match((Func<int, int>)null!, _ => 0); });
        Assert.Throws<ArgumentNullException>("onFailure", () => { _ = okT.Match(x => x, (Func<Error, int>)null!); });
        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.Match<int, int, int>(null!, 1, (_, x) => x, (_, _) => 0); });
        Assert.Throws<ArgumentNullException>("onSuccess", () => { _ = okT.Match(1, (Func<int, int, int>)null!, (_, _) => 0); });
        Assert.Throws<ArgumentNullException>("onFailure", () => { _ = okT.Match(1, (_, x) => x, (Func<int, Error, int>)null!); });

        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.Execute<int>(null!, _ => { }, _ => { }); });
        Assert.Throws<ArgumentNullException>("onSuccess", () => { _ = okT.Execute((Action<int>)null!, _ => { }); });
        Assert.Throws<ArgumentNullException>("onFailure", () => { _ = okT.Execute(_ => { }, (Action<Error>)null!); });
        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.Execute<int, int>(null!, 1, (_, _) => { }, (_, _) => { }); });
        Assert.Throws<ArgumentNullException>("onSuccess", () => { _ = okT.Execute(1, (Action<int, int>)null!, (_, _) => { }); });
        Assert.Throws<ArgumentNullException>("onFailure", () => { _ = okT.Execute(1, (_, _) => { }, (Action<int, Error>)null!); });

        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.TapOnSuccess<int>(null!, _ => { }); });
        Assert.Throws<ArgumentNullException>("action", () => { _ = okT.TapOnSuccess((Action<int>)null!); });
        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.TapOnSuccess<int, int>(null!, 1, (_, _) => { }); });
        Assert.Throws<ArgumentNullException>("action", () => { _ = okT.TapOnSuccess(1, (Action<int, int>)null!); });
        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.TapOnSuccess<int>(null!, _ => Task.CompletedTask); });
        Assert.Throws<ArgumentNullException>("action", () => { _ = okT.TapOnSuccess((Func<int, Task>)null!); });

        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.TapOnFailure<int>(null!, _ => { }); });
        Assert.Throws<ArgumentNullException>("action", () => { _ = okT.TapOnFailure((Action<Error>)null!); });
        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.TapOnFailure<int, int>(null!, 1, (_, _) => { }); });
        Assert.Throws<ArgumentNullException>("action", () => { _ = okT.TapOnFailure(1, (Action<int, Error>)null!); });
        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.TapOnFailure<int>(null!, _ => Task.CompletedTask); });
        Assert.Throws<ArgumentNullException>("action", () => { _ = okT.TapOnFailure((Func<Error, Task>)null!); });

        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.Ensure<int>(null!, _ => true, err); });
        Assert.Throws<ArgumentNullException>("predicate", () => { _ = okT.Ensure((Func<int, bool>)null!, err); });
        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.Ensure<int, int>(null!, 1, (_, _) => true, err); });
        Assert.Throws<ArgumentNullException>("predicate", () => { _ = okT.Ensure(1, (Func<int, int, bool>)null!, err); });
        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.Ensure<int>(null!, _ => Task.FromResult(true), err); });
        Assert.Throws<ArgumentNullException>("predicate", () => { _ = okT.Ensure((Func<int, Task<bool>>)null!, err); });
        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.Ensure<int, int>(null!, 1, (_, _) => Task.FromResult(true), err); });
        Assert.Throws<ArgumentNullException>("predicate", () => { _ = okT.Ensure(1, (Func<int, int, Task<bool>>)null!, err); });

        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.Recover<int>(null!, _ => Result.Success(1)); });
        Assert.Throws<ArgumentNullException>("recovery", () => { _ = okT.Recover((Func<Error, Result<int>>)null!); });
        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.Recover<int, int>(null!, 1, (_, _) => Result.Success(1)); });
        Assert.Throws<ArgumentNullException>("recovery", () => { _ = okT.Recover(1, (Func<int, Error, Result<int>>)null!); });
        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.Recover<int>(null!, _ => Task.FromResult(Result.Success(1))); });
        Assert.Throws<ArgumentNullException>("recovery", () => { _ = okT.Recover((Func<Error, Task<Result<int>>>)null!); });
        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.Recover<int, int>(null!, 1, (_, _) => Task.FromResult(Result.Success(1))); });
        Assert.Throws<ArgumentNullException>("recovery", () => { _ = okT.Recover(1, (Func<int, Error, Task<Result<int>>>)null!); });

        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.MapError<int>(null!, e => e); });
        Assert.Throws<ArgumentNullException>("mapper", () => { _ = okT.MapError((Func<Error, Error>)null!); });
        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.MapError<int, int>(null!, 1, (_, e) => e); });
        Assert.Throws<ArgumentNullException>("mapper", () => { _ = okT.MapError(1, (Func<int, Error, Error>)null!); });

        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.Inspect<int>(null!, _ => { }); });
        Assert.Throws<ArgumentNullException>("action", () => { _ = okT.Inspect((Action<Result<int>>)null!); });
        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.Inspect<int, int>(null!, 1, (_, _) => { }); });
        Assert.Throws<ArgumentNullException>("action", () => { _ = okT.Inspect(1, (Action<int, Result<int>>)null!); });

        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.Bind((Task<Result>)null!, () => Result.Success()); });
        Assert.Throws<ArgumentNullException>("bind", () => { _ = ok.Bind((Func<Result>)null!); });
        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.Bind((Task<Result>)null!, 1, _ => Result.Success()); });
        Assert.Throws<ArgumentNullException>("bind", () => { _ = ok.Bind(1, (Func<int, Result>)null!); });
        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.Bind((Task<Result>)null!, () => Task.FromResult(Result.Success())); });
        Assert.Throws<ArgumentNullException>("bind", () => { _ = ok.Bind((Func<Task<Result>>)null!); });
        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.Bind<int>((Task<Result>)null!, () => Result.Success(1)); });
        Assert.Throws<ArgumentNullException>("bind", () => { _ = ok.Bind((Func<Result<int>>)null!); });
        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.Bind<int, int>((Task<Result>)null!, 1, _ => Result.Success(1)); });
        Assert.Throws<ArgumentNullException>("bind", () => { _ = ok.Bind(1, (Func<int, Result<int>>)null!); });
        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.Bind<int>((Task<Result>)null!, () => Task.FromResult(Result.Success(1))); });
        Assert.Throws<ArgumentNullException>("bind", () => { _ = ok.Bind((Func<Task<Result<int>>>)null!); });
        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.Bind((Task<Result>)null!, _ => Task.FromResult(Result.Success())); });
        Assert.Throws<ArgumentNullException>("bind", () => { _ = ok.Bind((Func<CancellationToken, Task<Result>>)null!); });
        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.Bind<int>((Task<Result>)null!, _ => Task.FromResult(Result.Success(1))); });
        Assert.Throws<ArgumentNullException>("bind", () => { _ = ok.Bind((Func<CancellationToken, Task<Result<int>>>)null!); });
        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.Map<int>((Task<Result>)null!, _ => Task.FromResult(1)); });
        Assert.Throws<ArgumentNullException>("mapper", () => { _ = ok.Map((Func<CancellationToken, Task<int>>)null!); });

        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.Match<int>((Task<Result>)null!, () => 1, _ => 0); });
        Assert.Throws<ArgumentNullException>("onSuccess", () => { _ = ok.Match((Func<int>)null!, _ => 0); });
        Assert.Throws<ArgumentNullException>("onFailure", () => { _ = ok.Match(() => 1, (Func<Error, int>)null!); });
        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.Match<int, int>((Task<Result>)null!, 1, _ => 1, (_, _) => 0); });
        Assert.Throws<ArgumentNullException>("onSuccess", () => { _ = ok.Match(1, (Func<int, int>)null!, (_, _) => 0); });
        Assert.Throws<ArgumentNullException>("onFailure", () => { _ = ok.Match(1, _ => 1, (Func<int, Error, int>)null!); });

        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.Execute((Task<Result>)null!, () => { }, _ => { }); });
        Assert.Throws<ArgumentNullException>("onSuccess", () => { _ = ok.Execute((Action)null!, _ => { }); });
        Assert.Throws<ArgumentNullException>("onFailure", () => { _ = ok.Execute(() => { }, (Action<Error>)null!); });
        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.Execute((Task<Result>)null!, 1, _ => { }, (_, _) => { }); });
        Assert.Throws<ArgumentNullException>("onSuccess", () => { _ = ok.Execute(1, (Action<int>)null!, (_, _) => { }); });
        Assert.Throws<ArgumentNullException>("onFailure", () => { _ = ok.Execute(1, _ => { }, (Action<int, Error>)null!); });

        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.TapOnSuccess((Task<Result>)null!, () => { }); });
        Assert.Throws<ArgumentNullException>("onSuccess", () => { _ = ok.TapOnSuccess((Action)null!); });
        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.TapOnSuccess((Task<Result>)null!, 1, _ => { }); });
        Assert.Throws<ArgumentNullException>("onSuccess", () => { _ = ok.TapOnSuccess(1, (Action<int>)null!); });
        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.TapOnSuccess((Task<Result>)null!, () => Task.CompletedTask); });
        Assert.Throws<ArgumentNullException>("onSuccess", () => { _ = ok.TapOnSuccess((Func<Task>)null!); });

        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.TapOnFailure((Task<Result>)null!, _ => { }); });
        Assert.Throws<ArgumentNullException>("onFailure", () => { _ = ok.TapOnFailure((Action<Error>)null!); });
        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.TapOnFailure((Task<Result>)null!, 1, (_, _) => { }); });
        Assert.Throws<ArgumentNullException>("onFailure", () => { _ = ok.TapOnFailure(1, (Action<int, Error>)null!); });
        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.TapOnFailure((Task<Result>)null!, _ => Task.CompletedTask); });
        Assert.Throws<ArgumentNullException>("onFailure", () => { _ = ok.TapOnFailure((Func<Error, Task>)null!); });

        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.Ensure((Task<Result>)null!, () => true, err); });
        Assert.Throws<ArgumentNullException>("predicate", () => { _ = ok.Ensure((Func<bool>)null!, err); });
        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.Ensure((Task<Result>)null!, 1, _ => true, err); });
        Assert.Throws<ArgumentNullException>("predicate", () => { _ = ok.Ensure(1, (Func<int, bool>)null!, err); });

        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.MapError((Task<Result>)null!, e => e); });
        Assert.Throws<ArgumentNullException>("mapper", () => { _ = ok.MapError((Func<Error, Error>)null!); });
        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.MapError((Task<Result>)null!, 1, (_, e) => e); });
        Assert.Throws<ArgumentNullException>("mapper", () => { _ = ok.MapError(1, (Func<int, Error, Error>)null!); });

        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.Inspect((Task<Result>)null!, _ => { }); });
        Assert.Throws<ArgumentNullException>("action", () => { _ = ok.Inspect((Action<Result>)null!); });
        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.Inspect((Task<Result>)null!, 1, (_, _) => { }); });
        Assert.Throws<ArgumentNullException>("action", () => { _ = ok.Inspect(1, (Action<int, Result>)null!); });

        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.Map<int>((Task<Result>)null!, () => 1); });
        Assert.Throws<ArgumentNullException>("mapper", () => { _ = ok.Map((Func<int>)null!); });
        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.Map<int, int>((Task<Result>)null!, 1, _ => 1); });
        Assert.Throws<ArgumentNullException>("mapper", () => { _ = ok.Map(1, (Func<int, int>)null!); });

        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.Recover((Task<Result>)null!, _ => Result.Success()); });
        Assert.Throws<ArgumentNullException>("recovery", () => { _ = ok.Recover((Func<Error, Result>)null!); });
        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.Recover((Task<Result>)null!, 1, (_, _) => Result.Success()); });
        Assert.Throws<ArgumentNullException>("recovery", () => { _ = ok.Recover(1, (Func<int, Error, Result>)null!); });
        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.Recover((Task<Result>)null!, _ => Task.FromResult(Result.Success())); });
        Assert.Throws<ArgumentNullException>("recovery", () => { _ = ok.Recover((Func<Error, Task<Result>>)null!); });

        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.MapFailure((Task<Result>)null!, _ => 1, 0); });
        Assert.Throws<ArgumentNullException>("onFailure", () => { _ = ok.MapFailure((Func<Error, int>)null!, 0); });
        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.MapFailure((Task<Result>)null!, 1, (_, _) => 1, 0); });
        Assert.Throws<ArgumentNullException>("onFailure", () => { _ = ok.MapFailure(1, (Func<int, Error, int>)null!, 0); });

        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.MapFailure<int, int>((Task<Result<int>>)null!, _ => 1, 0); });
        Assert.Throws<ArgumentNullException>("onFailure", () => { _ = okT.MapFailure((Func<Error, int>)null!, 0); });
        Assert.Throws<ArgumentNullException>("resultTask", () => { _ = ResultExtensions.MapFailure<int, int, int>((Task<Result<int>>)null!, 1, (_, _) => 1, 0); });
        Assert.Throws<ArgumentNullException>("onFailure", () => { _ = okT.MapFailure(1, (Func<int, Error, int>)null!, 0); });

        ValueTask<Result<int>> vOkT = new(Result.Success(1));
        ValueTask<Result> vOk = new(Result.Success());
        Assert.Throws<ArgumentNullException>("mapper", () => { _ = vOkT.Map((Func<int, int>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("mapper", () => { _ = vOkT.Map(1, (Func<int, int, int>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("mapper", () => { _ = vOkT.Map((Func<int, ValueTask<int>>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("mapper", () => { _ = vOkT.Map(1, (Func<int, int, ValueTask<int>>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("bind", () => { _ = vOkT.Bind((Func<int, Result<int>>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("bind", () => { _ = vOkT.Bind(1, (Func<int, int, Result<int>>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("bind", () => { _ = vOkT.Bind((Func<int, ValueTask<Result<int>>>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("bind", () => { _ = vOkT.Bind((Func<int, ValueTask<Result>>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("bind", () => { _ = vOkT.Bind((Func<int, Result>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("bind", () => { _ = vOkT.Bind(1, (Func<int, int, Result>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("onSuccess", () => { _ = vOkT.Match((Func<int, int>)null!, _ => 0).AsTask(); });
        Assert.Throws<ArgumentNullException>("onFailure", () => { _ = vOkT.Match(x => x, (Func<Error, int>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("onSuccess", () => { _ = vOkT.Match(1, (Func<int, int, int>)null!, (_, _) => 0).AsTask(); });
        Assert.Throws<ArgumentNullException>("onFailure", () => { _ = vOkT.Match(1, (_, x) => x, (Func<int, Error, int>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("onSuccess", () => { _ = vOkT.Execute((Action<int>)null!, _ => { }).AsTask(); });
        Assert.Throws<ArgumentNullException>("onFailure", () => { _ = vOkT.Execute(_ => { }, (Action<Error>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("onSuccess", () => { _ = vOkT.Execute(1, (Action<int, int>)null!, (_, _) => { }).AsTask(); });
        Assert.Throws<ArgumentNullException>("onFailure", () => { _ = vOkT.Execute(1, (_, _) => { }, (Action<int, Error>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("action", () => { _ = vOkT.TapOnSuccess((Action<int>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("action", () => { _ = vOkT.TapOnSuccess(1, (Action<int, int>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("action", () => { _ = vOkT.TapOnSuccess((Func<int, ValueTask>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("predicate", () => { _ = vOkT.Ensure((Func<int, bool>)null!, err).AsTask(); });
        Assert.Throws<ArgumentNullException>("predicate", () => { _ = vOkT.Ensure(1, (Func<int, int, bool>)null!, err).AsTask(); });
        Assert.Throws<ArgumentNullException>("predicate", () => { _ = vOkT.Ensure((Func<int, ValueTask<bool>>)null!, err).AsTask(); });
        Assert.Throws<ArgumentNullException>("recovery", () => { _ = vOkT.Recover((Func<Error, ValueTask<Result<int>>>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("recovery", () => { _ = vOkT.Recover(1, (Func<int, Error, ValueTask<Result<int>>>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("mapper", () => { _ = vOkT.MapError((Func<Error, Error>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("mapper", () => { _ = vOkT.MapError(1, (Func<int, Error, Error>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("action", () => { _ = vOkT.Inspect((Action<Result<int>>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("action", () => { _ = vOkT.Inspect(1, (Action<int, Result<int>>)null!).AsTask(); });

        Assert.Throws<ArgumentNullException>("bind", () => { _ = vOk.Bind((Func<Result>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("bind", () => { _ = vOk.Bind(1, (Func<int, Result>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("bind", () => { _ = vOk.Bind((Func<ValueTask<Result>>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("bind", () => { _ = vOk.Bind((Func<Result<int>>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("bind", () => { _ = vOk.Bind(1, (Func<int, Result<int>>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("bind", () => { _ = vOk.Bind((Func<ValueTask<Result<int>>>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("bind", () => { _ = vOk.Bind((Func<CancellationToken, ValueTask<Result>>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("bind", () => { _ = vOk.Bind((Func<CancellationToken, ValueTask<Result<int>>>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("mapper", () => { _ = vOk.Map((Func<CancellationToken, ValueTask<int>>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("onSuccess", () => { _ = vOk.Match((Func<int>)null!, _ => 0).AsTask(); });
        Assert.Throws<ArgumentNullException>("onFailure", () => { _ = vOk.Match(() => 1, (Func<Error, int>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("onSuccess", () => { _ = vOk.Match(1, (Func<int, int>)null!, (_, _) => 0).AsTask(); });
        Assert.Throws<ArgumentNullException>("onFailure", () => { _ = vOk.Match(1, x => x, (Func<int, Error, int>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("onSuccess", () => { _ = vOk.Execute((Action)null!, _ => { }).AsTask(); });
        Assert.Throws<ArgumentNullException>("onFailure", () => { _ = vOk.Execute(() => { }, (Action<Error>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("onSuccess", () => { _ = vOk.Execute(1, (Action<int>)null!, (_, _) => { }).AsTask(); });
        Assert.Throws<ArgumentNullException>("onFailure", () => { _ = vOk.Execute(1, _ => { }, (Action<int, Error>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("onSuccess", () => { _ = vOk.TapOnSuccess((Action)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("onSuccess", () => { _ = vOk.TapOnSuccess(1, (Action<int>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("onSuccess", () => { _ = vOk.TapOnSuccess((Func<ValueTask>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("onFailure", () => { _ = vOk.TapOnFailure((Action<Error>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("onFailure", () => { _ = vOk.TapOnFailure(1, (Action<int, Error>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("onFailure", () => { _ = vOk.TapOnFailure((Func<Error, ValueTask>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("predicate", () => { _ = vOk.Ensure((Func<bool>)null!, err).AsTask(); });
        Assert.Throws<ArgumentNullException>("predicate", () => { _ = vOk.Ensure(1, (Func<int, bool>)null!, err).AsTask(); });
        Assert.Throws<ArgumentNullException>("mapper", () => { _ = vOk.MapError((Func<Error, Error>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("mapper", () => { _ = vOk.MapError(1, (Func<int, Error, Error>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("action", () => { _ = vOk.Inspect((Action<Result>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("action", () => { _ = vOk.Inspect(1, (Action<int, Result>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("mapper", () => { _ = vOk.Map((Func<int>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("mapper", () => { _ = vOk.Map(1, (Func<int, int>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("recovery", () => { _ = vOk.Recover((Func<Error, Result>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("recovery", () => { _ = vOk.Recover(1, (Func<int, Error, Result>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("recovery", () => { _ = vOk.Recover((Func<Error, ValueTask<Result>>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("onFailure", () => { _ = vOk.MapFailure((Func<Error, int>)null!, 1).AsTask(); });
        Assert.Throws<ArgumentNullException>("onFailure", () => { _ = vOk.MapFailure(1, (Func<int, Error, int>)null!, 1).AsTask(); });
        Assert.Throws<ArgumentNullException>("onFailure", () => { _ = vOkT.MapFailure((Func<Error, string>)null!, "ok").AsTask(); });
        Assert.Throws<ArgumentNullException>("onFailure", () => { _ = vOkT.MapFailure(1, (Func<int, Error, string>)null!, "ok").AsTask(); });
    }
}
