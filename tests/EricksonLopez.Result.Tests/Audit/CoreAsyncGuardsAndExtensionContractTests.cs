// Copyright © Erickson Lopez. MIT License.
using System;
using System.Threading;
using System.Threading.Tasks;
using System.Threading.Tasks.Sources;
using Xunit;

namespace EricksonLopez.Result.Tests.Audit;

public sealed class CoreAsyncGuardsAndExtensionContractTests
{
    [Fact]
    public void ResultExtensions_PendingTaskAndValueTask_EnforceNullParameterNamesEagerly()
    {
        var err = Error.Failure("Core.Pending", "Pending guard");
        var pendingTcsT = new TaskCompletionSource<Result<int>>();
        var pendingTcs = new TaskCompletionSource<Result>();
        Task<Result<int>> pendingT = pendingTcsT.Task;
        Task<Result> pending = pendingTcs.Task;

        // Task<Result<T>> pending null-arg guards (must throw synchronously before awaiting)
        Assert.Throws<ArgumentNullException>("mapper", () => { _ = pendingT.Map((Func<int, int>)null!); });
        Assert.Throws<ArgumentNullException>("mapper", () => { _ = pendingT.Map(1, (Func<int, int, int>)null!); });
        Assert.Throws<ArgumentNullException>("mapper", () => { _ = pendingT.Map((Func<int, Task<int>>)null!); });
        Assert.Throws<ArgumentNullException>("mapper", () => { _ = pendingT.Map(1, (Func<int, int, Task<int>>)null!); });

        Assert.Throws<ArgumentNullException>("bind", () => { _ = pendingT.Bind((Func<int, Result<int>>)null!); });
        Assert.Throws<ArgumentNullException>("bind", () => { _ = pendingT.Bind(1, (Func<int, int, Result<int>>)null!); });
        Assert.Throws<ArgumentNullException>("bind", () => { _ = pendingT.Bind((Func<int, Task<Result<int>>>)null!); });
        Assert.Throws<ArgumentNullException>("bind", () => { _ = pendingT.Bind((Func<int, Task<Result>>)null!); });
        Assert.Throws<ArgumentNullException>("bind", () => { _ = pendingT.Bind((Func<int, Result>)null!); });
        Assert.Throws<ArgumentNullException>("bind", () => { _ = pendingT.Bind(1, (Func<int, int, Result>)null!); });

        Assert.Throws<ArgumentNullException>("onSuccess", () => { _ = pendingT.Match((Func<int, int>)null!, _ => 0); });
        Assert.Throws<ArgumentNullException>("onFailure", () => { _ = pendingT.Match(x => x, (Func<Error, int>)null!); });
        Assert.Throws<ArgumentNullException>("onSuccess", () => { _ = pendingT.Match(1, (Func<int, int, int>)null!, (_, _) => 0); });
        Assert.Throws<ArgumentNullException>("onFailure", () => { _ = pendingT.Match(1, (_, x) => x, (Func<int, Error, int>)null!); });

        Assert.Throws<ArgumentNullException>("onSuccess", () => { _ = pendingT.Execute((Action<int>)null!, _ => { }); });
        Assert.Throws<ArgumentNullException>("onFailure", () => { _ = pendingT.Execute(_ => { }, (Action<Error>)null!); });
        Assert.Throws<ArgumentNullException>("onSuccess", () => { _ = pendingT.Execute(1, (Action<int, int>)null!, (_, _) => { }); });
        Assert.Throws<ArgumentNullException>("onFailure", () => { _ = pendingT.Execute(1, (_, _) => { }, (Action<int, Error>)null!); });

        Assert.Throws<ArgumentNullException>("action", () => { _ = pendingT.TapOnSuccess((Action<int>)null!); });
        Assert.Throws<ArgumentNullException>("action", () => { _ = pendingT.TapOnSuccess(1, (Action<int, int>)null!); });
        Assert.Throws<ArgumentNullException>("action", () => { _ = pendingT.TapOnSuccess((Func<int, Task>)null!); });

        Assert.Throws<ArgumentNullException>("action", () => { _ = pendingT.TapOnFailure((Action<Error>)null!); });
        Assert.Throws<ArgumentNullException>("action", () => { _ = pendingT.TapOnFailure(1, (Action<int, Error>)null!); });
        Assert.Throws<ArgumentNullException>("action", () => { _ = pendingT.TapOnFailure((Func<Error, Task>)null!); });

        Assert.Throws<ArgumentNullException>("predicate", () => { _ = pendingT.Ensure((Func<int, bool>)null!, err); });
        Assert.Throws<ArgumentNullException>("predicate", () => { _ = pendingT.Ensure(1, (Func<int, int, bool>)null!, err); });
        Assert.Throws<ArgumentNullException>("predicate", () => { _ = pendingT.Ensure((Func<int, Task<bool>>)null!, err); });
        Assert.Throws<ArgumentNullException>("predicate", () => { _ = pendingT.Ensure(1, (Func<int, int, Task<bool>>)null!, err); });

        Assert.Throws<ArgumentNullException>("recovery", () => { _ = pendingT.Recover((Func<Error, Result<int>>)null!); });
        Assert.Throws<ArgumentNullException>("recovery", () => { _ = pendingT.Recover(1, (Func<int, Error, Result<int>>)null!); });
        Assert.Throws<ArgumentNullException>("recovery", () => { _ = pendingT.Recover((Func<Error, Task<Result<int>>>)null!); });
        Assert.Throws<ArgumentNullException>("recovery", () => { _ = pendingT.Recover(1, (Func<int, Error, Task<Result<int>>>)null!); });

        Assert.Throws<ArgumentNullException>("mapper", () => { _ = pendingT.MapError((Func<Error, Error>)null!); });
        Assert.Throws<ArgumentNullException>("mapper", () => { _ = pendingT.MapError(1, (Func<int, Error, Error>)null!); });
        Assert.Throws<ArgumentNullException>("action", () => { _ = pendingT.Inspect((Action<Result<int>>)null!); });
        Assert.Throws<ArgumentNullException>("action", () => { _ = pendingT.Inspect(1, (Action<int, Result<int>>)null!); });
        Assert.Throws<ArgumentNullException>("onFailure", () => { _ = pendingT.MapFailure((Func<Error, int>)null!, 0); });
        Assert.Throws<ArgumentNullException>("onFailure", () => { _ = pendingT.MapFailure(1, (Func<int, Error, int>)null!, 0); });

        // Task<Result> pending null-arg guards
        Assert.Throws<ArgumentNullException>("bind", () => { _ = pending.Bind((Func<Result>)null!); });
        Assert.Throws<ArgumentNullException>("bind", () => { _ = pending.Bind(1, (Func<int, Result>)null!); });
        Assert.Throws<ArgumentNullException>("bind", () => { _ = pending.Bind((Func<Task<Result>>)null!); });
        Assert.Throws<ArgumentNullException>("bind", () => { _ = pending.Bind((Func<Result<int>>)null!); });
        Assert.Throws<ArgumentNullException>("bind", () => { _ = pending.Bind(1, (Func<int, Result<int>>)null!); });
        Assert.Throws<ArgumentNullException>("bind", () => { _ = pending.Bind((Func<Task<Result<int>>>)null!); });
        Assert.Throws<ArgumentNullException>("bind", () => { _ = pending.Bind((Func<CancellationToken, Task<Result>>)null!); });
        Assert.Throws<ArgumentNullException>("bind", () => { _ = pending.Bind((Func<CancellationToken, Task<Result<int>>>)null!); });
        Assert.Throws<ArgumentNullException>("mapper", () => { _ = pending.Map((Func<CancellationToken, Task<int>>)null!); });
        Assert.Throws<ArgumentNullException>("onSuccess", () => { _ = pending.Match((Func<int>)null!, _ => 0); });
        Assert.Throws<ArgumentNullException>("onFailure", () => { _ = pending.Match(() => 1, (Func<Error, int>)null!); });
        Assert.Throws<ArgumentNullException>("onSuccess", () => { _ = pending.Match(1, (Func<int, int>)null!, (_, _) => 0); });
        Assert.Throws<ArgumentNullException>("onFailure", () => { _ = pending.Match(1, _ => 1, (Func<int, Error, int>)null!); });
        Assert.Throws<ArgumentNullException>("onSuccess", () => { _ = pending.Execute((Action)null!, _ => { }); });
        Assert.Throws<ArgumentNullException>("onFailure", () => { _ = pending.Execute(() => { }, (Action<Error>)null!); });
        Assert.Throws<ArgumentNullException>("onSuccess", () => { _ = pending.Execute(1, (Action<int>)null!, (_, _) => { }); });
        Assert.Throws<ArgumentNullException>("onFailure", () => { _ = pending.Execute(1, _ => { }, (Action<int, Error>)null!); });
        Assert.Throws<ArgumentNullException>("onSuccess", () => { _ = pending.TapOnSuccess((Action)null!); });
        Assert.Throws<ArgumentNullException>("onSuccess", () => { _ = pending.TapOnSuccess(1, (Action<int>)null!); });
        Assert.Throws<ArgumentNullException>("onSuccess", () => { _ = pending.TapOnSuccess((Func<Task>)null!); });
        Assert.Throws<ArgumentNullException>("onFailure", () => { _ = pending.TapOnFailure((Action<Error>)null!); });
        Assert.Throws<ArgumentNullException>("onFailure", () => { _ = pending.TapOnFailure(1, (Action<int, Error>)null!); });
        Assert.Throws<ArgumentNullException>("onFailure", () => { _ = pending.TapOnFailure((Func<Error, Task>)null!); });
        Assert.Throws<ArgumentNullException>("predicate", () => { _ = pending.Ensure((Func<bool>)null!, err); });
        Assert.Throws<ArgumentNullException>("predicate", () => { _ = pending.Ensure(1, (Func<int, bool>)null!, err); });
        Assert.Throws<ArgumentNullException>("mapper", () => { _ = pending.MapError((Func<Error, Error>)null!); });
        Assert.Throws<ArgumentNullException>("mapper", () => { _ = pending.MapError(1, (Func<int, Error, Error>)null!); });
        Assert.Throws<ArgumentNullException>("action", () => { _ = pending.Inspect((Action<Result>)null!); });
        Assert.Throws<ArgumentNullException>("action", () => { _ = pending.Inspect(1, (Action<int, Result>)null!); });
        Assert.Throws<ArgumentNullException>("mapper", () => { _ = pending.Map((Func<int>)null!); });
        Assert.Throws<ArgumentNullException>("mapper", () => { _ = pending.Map(1, (Func<int, int>)null!); });
        Assert.Throws<ArgumentNullException>("recovery", () => { _ = pending.Recover((Func<Error, Result>)null!); });
        Assert.Throws<ArgumentNullException>("recovery", () => { _ = pending.Recover(1, (Func<int, Error, Result>)null!); });
        Assert.Throws<ArgumentNullException>("recovery", () => { _ = pending.Recover((Func<Error, Task<Result>>)null!); });
        Assert.Throws<ArgumentNullException>("onFailure", () => { _ = pending.MapFailure((Func<Error, int>)null!, 0); });
        Assert.Throws<ArgumentNullException>("onFailure", () => { _ = pending.MapFailure(1, (Func<int, Error, int>)null!, 0); });

        // ValueTask<Result<T>> pending null-arg guards
        Assert.Throws<ArgumentNullException>("mapper", () => { _ = new ValueTask<Result<int>>(pendingT).Map((Func<int, int>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("mapper", () => { _ = new ValueTask<Result<int>>(pendingT).Map(1, (Func<int, int, int>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("mapper", () => { _ = new ValueTask<Result<int>>(pendingT).Map((Func<int, ValueTask<int>>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("mapper", () => { _ = new ValueTask<Result<int>>(pendingT).Map(1, (Func<int, int, ValueTask<int>>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("bind", () => { _ = new ValueTask<Result<int>>(pendingT).Bind((Func<int, Result<int>>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("bind", () => { _ = new ValueTask<Result<int>>(pendingT).Bind(1, (Func<int, int, Result<int>>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("bind", () => { _ = new ValueTask<Result<int>>(pendingT).Bind((Func<int, ValueTask<Result<int>>>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("bind", () => { _ = new ValueTask<Result<int>>(pendingT).Bind((Func<int, ValueTask<Result>>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("bind", () => { _ = new ValueTask<Result<int>>(pendingT).Bind((Func<int, Result>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("bind", () => { _ = new ValueTask<Result<int>>(pendingT).Bind(1, (Func<int, int, Result>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("onSuccess", () => { _ = new ValueTask<Result<int>>(pendingT).Match((Func<int, int>)null!, _ => 0).AsTask(); });
        Assert.Throws<ArgumentNullException>("onFailure", () => { _ = new ValueTask<Result<int>>(pendingT).Match(x => x, (Func<Error, int>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("onSuccess", () => { _ = new ValueTask<Result<int>>(pendingT).Match(1, (Func<int, int, int>)null!, (_, _) => 0).AsTask(); });
        Assert.Throws<ArgumentNullException>("onFailure", () => { _ = new ValueTask<Result<int>>(pendingT).Match(1, (_, x) => x, (Func<int, Error, int>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("onSuccess", () => { _ = new ValueTask<Result<int>>(pendingT).Execute((Action<int>)null!, _ => { }).AsTask(); });
        Assert.Throws<ArgumentNullException>("onFailure", () => { _ = new ValueTask<Result<int>>(pendingT).Execute(_ => { }, (Action<Error>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("onSuccess", () => { _ = new ValueTask<Result<int>>(pendingT).Execute(1, (Action<int, int>)null!, (_, _) => { }).AsTask(); });
        Assert.Throws<ArgumentNullException>("onFailure", () => { _ = new ValueTask<Result<int>>(pendingT).Execute(1, (_, _) => { }, (Action<int, Error>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("action", () => { _ = new ValueTask<Result<int>>(pendingT).TapOnSuccess((Action<int>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("action", () => { _ = new ValueTask<Result<int>>(pendingT).TapOnSuccess(1, (Action<int, int>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("action", () => { _ = new ValueTask<Result<int>>(pendingT).TapOnSuccess((Func<int, ValueTask>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("action", () => { _ = new ValueTask<Result<int>>(pendingT).TapOnFailure((Action<Error>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("action", () => { _ = new ValueTask<Result<int>>(pendingT).TapOnFailure(1, (Action<int, Error>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("action", () => { _ = new ValueTask<Result<int>>(pendingT).TapOnFailure((Func<Error, ValueTask>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("predicate", () => { _ = new ValueTask<Result<int>>(pendingT).Ensure((Func<int, bool>)null!, err).AsTask(); });
        Assert.Throws<ArgumentNullException>("predicate", () => { _ = new ValueTask<Result<int>>(pendingT).Ensure(1, (Func<int, int, bool>)null!, err).AsTask(); });
        Assert.Throws<ArgumentNullException>("predicate", () => { _ = new ValueTask<Result<int>>(pendingT).Ensure((Func<int, ValueTask<bool>>)null!, err).AsTask(); });
        Assert.Throws<ArgumentNullException>("predicate", () => { _ = new ValueTask<Result<int>>(pendingT).Ensure(1, (Func<int, int, ValueTask<bool>>)null!, err).AsTask(); });
        Assert.Throws<ArgumentNullException>("recovery", () => { _ = new ValueTask<Result<int>>(pendingT).Recover((Func<Error, Result<int>>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("recovery", () => { _ = new ValueTask<Result<int>>(pendingT).Recover(1, (Func<int, Error, Result<int>>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("recovery", () => { _ = new ValueTask<Result<int>>(pendingT).Recover((Func<Error, ValueTask<Result<int>>>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("recovery", () => { _ = new ValueTask<Result<int>>(pendingT).Recover(1, (Func<int, Error, ValueTask<Result<int>>>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("mapper", () => { _ = new ValueTask<Result<int>>(pendingT).MapError((Func<Error, Error>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("mapper", () => { _ = new ValueTask<Result<int>>(pendingT).MapError(1, (Func<int, Error, Error>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("action", () => { _ = new ValueTask<Result<int>>(pendingT).Inspect((Action<Result<int>>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("action", () => { _ = new ValueTask<Result<int>>(pendingT).Inspect(1, (Action<int, Result<int>>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("onFailure", () => { _ = new ValueTask<Result<int>>(pendingT).MapFailure((Func<Error, string>)null!, "ok").AsTask(); });
        Assert.Throws<ArgumentNullException>("onFailure", () => { _ = new ValueTask<Result<int>>(pendingT).MapFailure(1, (Func<int, Error, string>)null!, "ok").AsTask(); });

        // ValueTask<Result> pending null-arg guards
        Assert.Throws<ArgumentNullException>("bind", () => { _ = new ValueTask<Result>(pending).Bind((Func<Result>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("bind", () => { _ = new ValueTask<Result>(pending).Bind(1, (Func<int, Result>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("bind", () => { _ = new ValueTask<Result>(pending).Bind((Func<ValueTask<Result>>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("bind", () => { _ = new ValueTask<Result>(pending).Bind((Func<Result<int>>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("bind", () => { _ = new ValueTask<Result>(pending).Bind(1, (Func<int, Result<int>>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("bind", () => { _ = new ValueTask<Result>(pending).Bind((Func<ValueTask<Result<int>>>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("bind", () => { _ = new ValueTask<Result>(pending).Bind((Func<CancellationToken, ValueTask<Result>>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("bind", () => { _ = new ValueTask<Result>(pending).Bind((Func<CancellationToken, ValueTask<Result<int>>>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("mapper", () => { _ = new ValueTask<Result>(pending).Map((Func<CancellationToken, ValueTask<int>>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("onSuccess", () => { _ = new ValueTask<Result>(pending).Match((Func<int>)null!, _ => 0).AsTask(); });
        Assert.Throws<ArgumentNullException>("onFailure", () => { _ = new ValueTask<Result>(pending).Match(() => 1, (Func<Error, int>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("onSuccess", () => { _ = new ValueTask<Result>(pending).Match(1, (Func<int, int>)null!, (_, _) => 0).AsTask(); });
        Assert.Throws<ArgumentNullException>("onFailure", () => { _ = new ValueTask<Result>(pending).Match(1, x => x, (Func<int, Error, int>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("onSuccess", () => { _ = new ValueTask<Result>(pending).Execute((Action)null!, _ => { }).AsTask(); });
        Assert.Throws<ArgumentNullException>("onFailure", () => { _ = new ValueTask<Result>(pending).Execute(() => { }, (Action<Error>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("onSuccess", () => { _ = new ValueTask<Result>(pending).Execute(1, (Action<int>)null!, (_, _) => { }).AsTask(); });
        Assert.Throws<ArgumentNullException>("onFailure", () => { _ = new ValueTask<Result>(pending).Execute(1, _ => { }, (Action<int, Error>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("onSuccess", () => { _ = new ValueTask<Result>(pending).TapOnSuccess((Action)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("onSuccess", () => { _ = new ValueTask<Result>(pending).TapOnSuccess(1, (Action<int>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("onSuccess", () => { _ = new ValueTask<Result>(pending).TapOnSuccess((Func<ValueTask>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("onFailure", () => { _ = new ValueTask<Result>(pending).TapOnFailure((Action<Error>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("onFailure", () => { _ = new ValueTask<Result>(pending).TapOnFailure(1, (Action<int, Error>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("onFailure", () => { _ = new ValueTask<Result>(pending).TapOnFailure((Func<Error, ValueTask>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("predicate", () => { _ = new ValueTask<Result>(pending).Ensure((Func<bool>)null!, err).AsTask(); });
        Assert.Throws<ArgumentNullException>("predicate", () => { _ = new ValueTask<Result>(pending).Ensure(1, (Func<int, bool>)null!, err).AsTask(); });
        Assert.Throws<ArgumentNullException>("mapper", () => { _ = new ValueTask<Result>(pending).MapError((Func<Error, Error>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("mapper", () => { _ = new ValueTask<Result>(pending).MapError(1, (Func<int, Error, Error>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("action", () => { _ = new ValueTask<Result>(pending).Inspect((Action<Result>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("action", () => { _ = new ValueTask<Result>(pending).Inspect(1, (Action<int, Result>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("mapper", () => { _ = new ValueTask<Result>(pending).Map((Func<int>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("mapper", () => { _ = new ValueTask<Result>(pending).Map(1, (Func<int, int>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("recovery", () => { _ = new ValueTask<Result>(pending).Recover((Func<Error, Result>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("recovery", () => { _ = new ValueTask<Result>(pending).Recover(1, (Func<int, Error, Result>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("recovery", () => { _ = new ValueTask<Result>(pending).Recover((Func<Error, ValueTask<Result>>)null!).AsTask(); });
        Assert.Throws<ArgumentNullException>("onFailure", () => { _ = new ValueTask<Result>(pending).MapFailure((Func<Error, int>)null!, 1).AsTask(); });
        Assert.Throws<ArgumentNullException>("onFailure", () => { _ = new ValueTask<Result>(pending).MapFailure(1, (Func<int, Error, int>)null!, 1).AsTask(); });

        pendingTcsT.TrySetResult(Result.Success(1));
        pendingTcs.TrySetResult(Result.Success());
    }

    private static async Task AssertUninitMessageAsync(Func<Task> act)
    {
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(act);
        Assert.Contains("Cannot operate on an uninitialized", ex.Message);
    }

    private static async Task AssertSlowUninitAsync<TResult>(
        TResult valueToSet,
        Func<Task<TResult>, Task> act)
    {
        var tcs = new TaskCompletionSource<TResult>();
        var pendingTask = act(tcs.Task);
        tcs.SetResult(valueToSet);
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => pendingTask);
        Assert.Contains("Cannot operate on an uninitialized", ex.Message);
    }

    private static async Task AssertSlowVtUninitAsync<TResult>(
        TResult valueToSet,
        Func<ValueTask<TResult>, ValueTask> act)
    {
        var tcs = new TaskCompletionSource<TResult>();
        var pendingVt = act(new ValueTask<TResult>(tcs.Task));
        tcs.SetResult(valueToSet);
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => pendingVt.AsTask());
        Assert.Contains("Cannot operate on an uninitialized", ex.Message);
    }

    private static async Task AssertSlowVtUninitAsync<TResult, TOut>(
        TResult valueToSet,
        Func<ValueTask<TResult>, ValueTask<TOut>> act)
    {
        var tcs = new TaskCompletionSource<TResult>();
        var pendingVt = act(new ValueTask<TResult>(tcs.Task));
        tcs.SetResult(valueToSet);
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => pendingVt.AsTask());
        Assert.Contains("Cannot operate on an uninitialized", ex.Message);
    }

    [Fact]
    public async Task ResultExtensions_UninitializedInputsAndUninitializedCallbackReturns_ThrowInvalidOperationException()
    {
        var err = Error.Failure("Core.Uninit", "Uninitialized");
        Task<Result<int>> uninitT = Task.FromResult(default(Result<int>));
        Task<Result> uninit = Task.FromResult(default(Result));
        Task<Result<int>> okT = Task.FromResult(Result.Success(1));
        Task<Result> ok = Task.FromResult(Result.Success());
        Task<Result<int>> failT = Task.FromResult(Result.Failure<int>(err));
        Task<Result> fail = Task.FromResult(Result.Failure(err));

        // Task<Result<T>> fast-path AND deterministic slow-path uninitialized checks (assert exact ThrowUninitialized message!)
        await AssertUninitMessageAsync(() => uninitT.Map(x => Task.FromResult(x + 1)));
        await AssertSlowUninitAsync(default(Result<int>), t => t.Map(x => Task.FromResult(x + 1)));
        await AssertUninitMessageAsync(() => uninitT.Map(1, (_, x) => Task.FromResult(x + 1)));
        await AssertSlowUninitAsync(default(Result<int>), t => t.Map(1, (_, x) => Task.FromResult(x + 1)));
        await AssertUninitMessageAsync(() => uninitT.Bind(x => Task.FromResult(Result.Success(x))));
        await AssertSlowUninitAsync(default(Result<int>), t => t.Bind(x => Task.FromResult(Result.Success(x))));
        await AssertUninitMessageAsync(() => uninitT.Bind(_ => Task.FromResult(Result.Success())));
        await AssertSlowUninitAsync(default(Result<int>), t => t.Bind(_ => Task.FromResult(Result.Success())));
        await AssertUninitMessageAsync(() => uninitT.TapOnSuccess(_ => Task.CompletedTask));
        await AssertSlowUninitAsync(default(Result<int>), t => t.TapOnSuccess(_ => Task.CompletedTask));
        await AssertUninitMessageAsync(() => uninitT.TapOnFailure(_ => Task.CompletedTask));
        await AssertSlowUninitAsync(default(Result<int>), t => t.TapOnFailure(_ => Task.CompletedTask));
        await AssertUninitMessageAsync(() => uninitT.Ensure(_ => Task.FromResult(true), err));
        await AssertSlowUninitAsync(default(Result<int>), t => t.Ensure(_ => Task.FromResult(true), err));
        await AssertUninitMessageAsync(() => uninitT.Ensure(1, (_, _) => Task.FromResult(true), err));
        await AssertSlowUninitAsync(default(Result<int>), t => t.Ensure(1, (_, _) => Task.FromResult(true), err));
        await AssertUninitMessageAsync(() => uninitT.Recover(_ => Task.FromResult(Result.Success(1))));
        await AssertSlowUninitAsync(default(Result<int>), t => t.Recover(_ => Task.FromResult(Result.Success(1))));
        await AssertUninitMessageAsync(() => uninitT.Recover(1, (_, _) => Task.FromResult(Result.Success(1))));
        await AssertSlowUninitAsync(default(Result<int>), t => t.Recover(1, (_, _) => Task.FromResult(Result.Success(1))));

        // Task<Result> fast-path AND deterministic slow-path uninitialized checks
        await AssertUninitMessageAsync(() => uninit.Bind(() => Task.FromResult(Result.Success())));
        await AssertSlowUninitAsync(default(Result), t => t.Bind(() => Task.FromResult(Result.Success())));
        await AssertUninitMessageAsync(() => uninit.Bind(() => Task.FromResult(Result.Success(1))));
        await AssertSlowUninitAsync(default(Result), t => t.Bind(() => Task.FromResult(Result.Success(1))));
        await AssertUninitMessageAsync(() => uninit.Bind(_ => Task.FromResult(Result.Success())));
        await AssertSlowUninitAsync(default(Result), t => t.Bind(_ => Task.FromResult(Result.Success())));
        await AssertUninitMessageAsync(() => uninit.Bind(_ => Task.FromResult(Result.Success(1))));
        await AssertSlowUninitAsync(default(Result), t => t.Bind(_ => Task.FromResult(Result.Success(1))));
        await AssertUninitMessageAsync(() => uninit.Map(_ => Task.FromResult(1)));
        await AssertSlowUninitAsync(default(Result), t => t.Map(_ => Task.FromResult(1)));
        await AssertUninitMessageAsync(() => uninit.TapOnSuccess(() => Task.CompletedTask));
        await AssertSlowUninitAsync(default(Result), t => t.TapOnSuccess(() => Task.CompletedTask));
        await AssertUninitMessageAsync(() => uninit.TapOnFailure(_ => Task.CompletedTask));
        await AssertSlowUninitAsync(default(Result), t => t.TapOnFailure(_ => Task.CompletedTask));
        await AssertUninitMessageAsync(() => uninit.Recover(_ => Task.FromResult(Result.Success())));
        await AssertSlowUninitAsync(default(Result), t => t.Recover(_ => Task.FromResult(Result.Success())));

        // Sync Bind + Sync Recover callbacks returning default(Result) / default(Result<int>)
        await Assert.ThrowsAsync<InvalidOperationException>(() => okT.Bind(_ => default(Result<int>)));
        await Assert.ThrowsAsync<InvalidOperationException>(() => okT.Bind(_ => default(Result)));
        await Assert.ThrowsAsync<InvalidOperationException>(() => failT.Recover(_ => default(Result<int>)));
        await AssertSlowUninitAsync(Result.Failure<int>(err), t => t.Recover(_ => default(Result<int>)));
        await Assert.ThrowsAsync<InvalidOperationException>(() => failT.Recover(1, (_, _) => default(Result<int>)));
        await AssertSlowUninitAsync(Result.Failure<int>(err), t => t.Recover(1, (_, _) => default(Result<int>)));
        await Assert.ThrowsAsync<InvalidOperationException>(() => ok.Bind(() => default(Result)));
        await Assert.ThrowsAsync<InvalidOperationException>(() => ok.Bind(() => default(Result<int>)));
        await Assert.ThrowsAsync<InvalidOperationException>(() => ok.Bind(1, _ => default(Result)));
        await Assert.ThrowsAsync<InvalidOperationException>(() => ok.Bind(1, _ => default(Result<int>)));
        await Assert.ThrowsAsync<InvalidOperationException>(() => fail.Recover(_ => default(Result)));
        await AssertSlowUninitAsync(Result.Failure(err), t => t.Recover(_ => default(Result)));

        // ValueTask<Result<T>> fast-path AND deterministic slow-path uninitialized checks
        await AssertUninitMessageAsync(() => new ValueTask<Result<int>>(default(Result<int>)).Map(x => ValueTask.FromResult(x)).AsTask());
        await AssertSlowVtUninitAsync(default(Result<int>), t => t.Map(x => ValueTask.FromResult(x)));
        await AssertUninitMessageAsync(() => new ValueTask<Result<int>>(default(Result<int>)).Map(1, (_, x) => ValueTask.FromResult(x)).AsTask());
        await AssertSlowVtUninitAsync(default(Result<int>), t => t.Map(1, (_, x) => ValueTask.FromResult(x)));
        await AssertUninitMessageAsync(() => new ValueTask<Result<int>>(default(Result<int>)).Bind(x => ValueTask.FromResult(Result.Success(x))).AsTask());
        await AssertSlowVtUninitAsync(default(Result<int>), t => t.Bind(x => ValueTask.FromResult(Result.Success(x))));
        await AssertUninitMessageAsync(() => new ValueTask<Result<int>>(default(Result<int>)).Bind(_ => ValueTask.FromResult(Result.Success())).AsTask());
        await AssertSlowVtUninitAsync(default(Result<int>), t => t.Bind(_ => ValueTask.FromResult(Result.Success())));
        await AssertUninitMessageAsync(() => new ValueTask<Result<int>>(default(Result<int>)).TapOnSuccess(_ => ValueTask.CompletedTask).AsTask());
        await AssertSlowVtUninitAsync(default(Result<int>), t => t.TapOnSuccess(_ => ValueTask.CompletedTask));
        await AssertUninitMessageAsync(() => new ValueTask<Result<int>>(default(Result<int>)).TapOnFailure(_ => ValueTask.CompletedTask).AsTask());
        await AssertSlowVtUninitAsync(default(Result<int>), t => t.TapOnFailure(_ => ValueTask.CompletedTask));
        await AssertUninitMessageAsync(() => new ValueTask<Result<int>>(default(Result<int>)).Ensure(_ => ValueTask.FromResult(true), err).AsTask());
        await AssertSlowVtUninitAsync(default(Result<int>), t => t.Ensure(_ => ValueTask.FromResult(true), err));
        await AssertUninitMessageAsync(() => new ValueTask<Result<int>>(default(Result<int>)).Ensure(1, (_, _) => ValueTask.FromResult(true), err).AsTask());
        await AssertSlowVtUninitAsync(default(Result<int>), t => t.Ensure(1, (_, _) => ValueTask.FromResult(true), err));
        await AssertUninitMessageAsync(() => new ValueTask<Result<int>>(default(Result<int>)).Recover(_ => Result.Success(1)).AsTask());
        await AssertSlowVtUninitAsync(default(Result<int>), t => t.Recover(_ => Result.Success(1)));
        await AssertUninitMessageAsync(() => new ValueTask<Result<int>>(default(Result<int>)).Recover(1, (_, _) => Result.Success(1)).AsTask());
        await AssertSlowVtUninitAsync(default(Result<int>), t => t.Recover(1, (_, _) => Result.Success(1)));
        await AssertUninitMessageAsync(() => new ValueTask<Result<int>>(default(Result<int>)).Recover(_ => ValueTask.FromResult(Result.Success(1))).AsTask());
        await AssertSlowVtUninitAsync(default(Result<int>), t => t.Recover(_ => ValueTask.FromResult(Result.Success(1))));
        await AssertUninitMessageAsync(() => new ValueTask<Result<int>>(default(Result<int>)).Recover(1, (_, _) => ValueTask.FromResult(Result.Success(1))).AsTask());
        await AssertSlowVtUninitAsync(default(Result<int>), t => t.Recover(1, (_, _) => ValueTask.FromResult(Result.Success(1))));

        // ValueTask<Result> fast-path AND deterministic slow-path uninitialized checks
        await AssertUninitMessageAsync(() => new ValueTask<Result>(default(Result)).Bind(() => ValueTask.FromResult(Result.Success())).AsTask());
        await AssertSlowVtUninitAsync(default(Result), t => t.Bind(() => ValueTask.FromResult(Result.Success())));
        await AssertUninitMessageAsync(() => new ValueTask<Result>(default(Result)).Bind(() => ValueTask.FromResult(Result.Success(1))).AsTask());
        await AssertSlowVtUninitAsync(default(Result), t => t.Bind(() => ValueTask.FromResult(Result.Success(1))));
        await AssertUninitMessageAsync(() => new ValueTask<Result>(default(Result)).Bind(_ => ValueTask.FromResult(Result.Success())).AsTask());
        await AssertSlowVtUninitAsync(default(Result), t => t.Bind(_ => ValueTask.FromResult(Result.Success())));
        await AssertUninitMessageAsync(() => new ValueTask<Result>(default(Result)).Bind(_ => ValueTask.FromResult(Result.Success(1))).AsTask());
        await AssertSlowVtUninitAsync(default(Result), t => t.Bind(_ => ValueTask.FromResult(Result.Success(1))));
        await AssertUninitMessageAsync(() => new ValueTask<Result>(default(Result)).Map(_ => ValueTask.FromResult(1)).AsTask());
        await AssertSlowVtUninitAsync(default(Result), t => t.Map(_ => ValueTask.FromResult(1)));
        await AssertUninitMessageAsync(() => new ValueTask<Result>(default(Result)).TapOnSuccess(() => ValueTask.CompletedTask).AsTask());
        await AssertSlowVtUninitAsync(default(Result), t => t.TapOnSuccess(() => ValueTask.CompletedTask));
        await AssertUninitMessageAsync(() => new ValueTask<Result>(default(Result)).TapOnFailure(_ => ValueTask.CompletedTask).AsTask());
        await AssertSlowVtUninitAsync(default(Result), t => t.TapOnFailure(_ => ValueTask.CompletedTask));
        await AssertUninitMessageAsync(() => new ValueTask<Result>(default(Result)).Recover(_ => Result.Success()).AsTask());
        await AssertSlowVtUninitAsync(default(Result), t => t.Recover(_ => Result.Success()));
        await AssertUninitMessageAsync(() => new ValueTask<Result>(default(Result)).Recover(1, (_, _) => Result.Success()).AsTask());
        await AssertSlowVtUninitAsync(default(Result), t => t.Recover(1, (_, _) => Result.Success()));
        await AssertUninitMessageAsync(() => new ValueTask<Result>(default(Result)).Recover(_ => ValueTask.FromResult(Result.Success())).AsTask());
        await AssertSlowVtUninitAsync(default(Result), t => t.Recover(_ => ValueTask.FromResult(Result.Success())));

        // ValueTask callbacks returning default(Result) / default(Result<int>)
        await Assert.ThrowsAsync<InvalidOperationException>(() => new ValueTask<Result<int>>(Result.Success(1)).Bind(_ => default(Result<int>)).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => new ValueTask<Result<int>>(Result.Success(1)).Bind(_ => default(Result)).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => new ValueTask<Result<int>>(Result.Failure<int>(err)).Recover(_ => default(Result<int>)).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => new ValueTask<Result<int>>(Result.Failure<int>(err)).Recover(1, (_, _) => default(Result<int>)).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => new ValueTask<Result>(Result.Success()).Bind(() => default(Result)).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => new ValueTask<Result>(Result.Success()).Bind(() => default(Result<int>)).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => new ValueTask<Result>(Result.Success()).Bind(1, _ => default(Result)).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => new ValueTask<Result>(Result.Success()).Bind(1, _ => default(Result<int>)).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => new ValueTask<Result>(Result.Failure(err)).Recover(_ => default(Result)).AsTask());

        // ValueTask Map(CancellationToken, ...) fast-path success (L3537)
        var vtCtOk = await new ValueTask<Result>(Result.Success()).Map(_ => ValueTask.FromResult(42));
        Assert.Equal(42, vtCtOk.Value);

        // Async slow-path failure short-circuit on ValueTask Bind(CancellationToken => ValueTask<Result>) (L3476)
        bool called = false;
        var bindTcs = new TaskCompletionSource<Result>();
        var bindVt = new ValueTask<Result>(bindTcs.Task).Bind((CancellationToken _) => { called = true; return ValueTask.FromResult(Result.Success()); });
        bindTcs.SetResult(Result.Failure(err));
        var bindFailRes = await bindVt;
        Assert.True(bindFailRes.IsFailure);
        Assert.False(called);

        // LINQ sync SelectMany uninitialized collection result (ResultLinqExtensions.cs:84)
        Assert.Throws<InvalidOperationException>(() => { _ = Result.Success(1).SelectMany(_ => default(Result<int>), (a, b) => a + b); });
    }

    [Fact]
    public async Task ResultExtensions_CanceledWithPendingAndFaultedTasks_ObservesExceptionsWithoutUnobservedLeak()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        // Faulted Task<Result<T>> / Task<Result> with pre-canceled token
        Task<Result<int>> faultedT = Task.FromException<Result<int>>(new InvalidOperationException("boomT"));
        Task<Result> faulted = Task.FromException<Result>(new InvalidOperationException("boom"));
        await Assert.ThrowsAsync<OperationCanceledException>(() => faultedT.Map(x => x + 1, cts.Token));
        await Assert.ThrowsAsync<OperationCanceledException>(() => faulted.Map(() => 1, cts.Token));

        // Faulted ValueTask<Result<T>> / ValueTask (via ValueTask<Result>) with pre-canceled token (hits IsFaulted branch!)
        var faultedVtT = ValueTask.FromException<Result<int>>(new InvalidOperationException("vtBoomT"));
        var faultedVt = ValueTask.FromException<Result>(new InvalidOperationException("vtBoom"));
        await Assert.ThrowsAsync<OperationCanceledException>(() => faultedVtT.Map(x => x + 1, cts.Token).AsTask());
        await Assert.ThrowsAsync<OperationCanceledException>(() => faultedVt.Map(() => 1, cts.Token).AsTask());

        // Pending (uncompleted) ValueTask<Result<T>> / ValueTask<Result> wrapped in async continuation + faulted after cancel
        var pendingTcsT = new TaskCompletionSource<Result<int>>();
        var pendingTcs = new TaskCompletionSource<Result>();
        var vtPendingT = new ValueTask<Result<int>>(pendingTcsT.Task);
        var vtPending = new ValueTask<Result>(pendingTcs.Task);
        await Assert.ThrowsAsync<OperationCanceledException>(() => vtPendingT.Map(x => ValueTask.FromResult(x + 1), cts.Token).AsTask());
        await Assert.ThrowsAsync<OperationCanceledException>(() => vtPending.Bind(_ => ValueTask.FromResult(Result.Success()), cts.Token).AsTask());

        // Completing TCS with exception after cancellation must be observed by ObserveFaultedTask continuation
        pendingTcsT.SetException(new InvalidOperationException("lateT"));
        pendingTcs.SetException(new InvalidOperationException("late"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => pendingTcsT.Task);
        await Assert.ThrowsAsync<InvalidOperationException>(() => pendingTcs.Task);

        // Uncompleted continuation on ObserveFaultedTask
        var tcsObs = new TaskCompletionSource<Result<int>>();
        ResultExtensions.ObserveFaultedTask(tcsObs.Task);
        tcsObs.SetException(new InvalidOperationException("obs"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => tcsObs.Task);

        // Custom IValueTaskSource stubs verifying GetResult() is called on canceled completed ValueTask / ValueTask<T>
        var voidSource = new CompletedValueTaskSource();
        using var ctsVoid = new CancellationTokenSource();
        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            new ValueTask<Result>(Result.Success())
                .TapOnSuccess(() =>
                {
                    ctsVoid.Cancel();
                    return new ValueTask(voidSource, voidSource.Version);
                }, ctsVoid.Token)
                .AsTask());
        Assert.True(voidSource.WasConsumed);

        var voidSourceT = new CompletedValueTaskSource();
        using var ctsVoidT = new CancellationTokenSource();
        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            new ValueTask<Result<int>>(Result.Success(1))
                .TapOnSuccess(_ =>
                {
                    ctsVoidT.Cancel();
                    return new ValueTask(voidSourceT, voidSourceT.Version);
                }, ctsVoidT.Token)
                .AsTask());
        Assert.True(voidSourceT.WasConsumed);

        var typedSource = new CompletedOnSecondCheckValueTaskSource<Result<int>>(Result.Success(7));
        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            new ValueTask<Result<int>>(typedSource, typedSource.Version)
                .Map(x => x + 1, cts.Token)
                .AsTask());
        Assert.True(typedSource.WasConsumed);
    }

    private sealed class CompletedValueTaskSource : IValueTaskSource
    {
        private ManualResetValueTaskSourceCore<bool> _core;
        public CompletedValueTaskSource() => _core.SetResult(true);
        public short Version => _core.Version;
        public bool WasConsumed { get; private set; }
        public void GetResult(short token)
        {
            WasConsumed = true;
            _core.GetResult(token);
        }
        public ValueTaskSourceStatus GetStatus(short token) => _core.GetStatus(token);
        public void OnCompleted(Action<object?> continuation, object? state, short token, ValueTaskSourceOnCompletedFlags flags)
            => _core.OnCompleted(continuation, state, token, flags);
    }

    private sealed class CompletedOnSecondCheckValueTaskSource<T> : IValueTaskSource<T>
    {
        private readonly T _value;
        private int _statusChecks;
        public CompletedOnSecondCheckValueTaskSource(T value) => _value = value;
        public short Version { get; } = 1;
        public bool WasConsumed { get; private set; }
        public T GetResult(short token)
        {
            WasConsumed = true;
            return _value;
        }
        public ValueTaskSourceStatus GetStatus(short token)
            => Interlocked.Increment(ref _statusChecks) == 1
                ? ValueTaskSourceStatus.Pending
                : ValueTaskSourceStatus.Succeeded;
        public void OnCompleted(Action<object?> continuation, object? state, short token, ValueTaskSourceOnCompletedFlags flags)
            => continuation(state);
    }
}
