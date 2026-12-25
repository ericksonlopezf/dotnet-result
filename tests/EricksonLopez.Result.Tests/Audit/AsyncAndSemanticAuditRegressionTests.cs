// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using Xunit;

namespace EricksonLopez.Result.Tests.Audit;

public sealed class AsyncAndSemanticAuditRegressionTests
{
    private static readonly Error SampleError = Error.Failure("Audit.Error", "Sample failure");

    private static async Task<Result> PendingDefaultResultAsync()
    {
        await Task.Yield();
        return default;
    }

    private static async Task<Result<int>> PendingDefaultResultOfTAsync()
    {
        await Task.Yield();
        return default;
    }

    private static async ValueTask<Result> PendingDefaultValueTaskResultAsync()
    {
        await Task.Yield();
        return default;
    }

    private static async ValueTask<Result<int>> PendingDefaultValueTaskResultOfTAsync()
    {
        await Task.Yield();
        return default;
    }

    // RESULT-AUDIT-ASYNC-001: Uninitialized default(Result) / default(Result<T>)

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task TaskOfResult_WhenUninitialized_ThrowsInvalidOperationExceptionOnAllExtensions(bool completedFastPath)
    {
        int calls = 0;
        Func<Task<Result>> getTask = completedFastPath
            ? () => Task.FromResult<Result>(default)
            : PendingDefaultResultAsync;

        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Bind(() => { calls++; return Result.Success(); }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Bind(1, _ => { calls++; return Result.Success(); }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Bind(() => { calls++; return Task.FromResult(Result.Success()); }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Bind(_ => { calls++; return Task.FromResult(Result.Success()); }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Bind(() => { calls++; return Result.Success(42); }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Bind(1, s => { calls++; return Result.Success(s); }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Bind(() => { calls++; return Task.FromResult(Result.Success(42)); }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Bind(_ => { calls++; return Task.FromResult(Result.Success(42)); }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Map(() => { calls++; return 42; }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Map(1, s => { calls++; return s; }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Map(_ => { calls++; return Task.FromResult(42); }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Match(() => { calls++; return 1; }, _ => { calls++; return 0; }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Match(1, s => { calls++; return s; }, (_, _) => { calls++; return 0; }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Execute(() => calls++, _ => calls++));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Execute(1, _ => calls++, (_, _) => calls++));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().TapOnSuccess(() => calls++));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().TapOnSuccess(1, _ => calls++));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().TapOnSuccess(() => { calls++; return Task.CompletedTask; }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().TapOnFailure(_ => calls++));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().TapOnFailure(1, (_, _) => calls++));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().TapOnFailure(_ => { calls++; return Task.CompletedTask; }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Ensure(() => { calls++; return true; }, SampleError));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Ensure(1, _ => { calls++; return true; }, SampleError));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().MapError(e => { calls++; return e; }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().MapError(1, (_, e) => { calls++; return e; }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Inspect(_ => calls++));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Inspect(1, (_, _) => calls++));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Recover(_ => { calls++; return Result.Success(); }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Recover(1, (_, _) => { calls++; return Result.Success(); }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Recover(_ => { calls++; return Task.FromResult(Result.Success()); }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().MapFailure(_ => { calls++; return -1; }, 0));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().MapFailure(1, (_, _) => { calls++; return -1; }, 0));

        calls.Should().Be(0);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task TaskOfResultOfT_WhenUninitialized_ThrowsInvalidOperationExceptionOnAllExtensions(bool completedFastPath)
    {
        int calls = 0;
        Func<Task<Result<int>>> getTask = completedFastPath
            ? () => Task.FromResult<Result<int>>(default)
            : PendingDefaultResultOfTAsync;

        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Map(v => { calls++; return v + 1; }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Map(1, (s, v) => { calls++; return s + v; }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Map(v => { calls++; return Task.FromResult(v + 1); }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Map(1, (s, v) => { calls++; return Task.FromResult(s + v); }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Bind(v => { calls++; return Result.Success(v + 1); }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Bind(1, (s, v) => { calls++; return Result.Success(s + v); }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Bind(v => { calls++; return Task.FromResult(Result.Success(v + 1)); }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Bind(_ => { calls++; return Task.FromResult(Result.Success()); }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Bind(_ => { calls++; return Result.Success(); }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Bind(1, (_, _) => { calls++; return Result.Success(); }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Match(v => { calls++; return v; }, _ => { calls++; return -1; }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Match(1, (s, v) => { calls++; return s + v; }, (_, _) => { calls++; return -1; }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Execute(_ => calls++, _ => calls++));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Execute(1, (_, _) => calls++, (_, _) => calls++));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().TapOnSuccess(_ => calls++));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().TapOnSuccess(1, (_, _) => calls++));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().TapOnSuccess(_ => { calls++; return Task.CompletedTask; }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().TapOnFailure(_ => calls++));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().TapOnFailure(1, (_, _) => calls++));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().TapOnFailure(_ => { calls++; return Task.CompletedTask; }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Ensure(v => { calls++; return v > 0; }, SampleError));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Ensure(1, (s, v) => { calls++; return v > s; }, SampleError));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Ensure(v => { calls++; return Task.FromResult(v > 0); }, SampleError));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Ensure(1, (s, v) => { calls++; return Task.FromResult(v > s); }, SampleError));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Recover(_ => { calls++; return Result.Success(0); }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Recover(1, (s, _) => { calls++; return Result.Success(s); }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Recover(_ => { calls++; return Task.FromResult(Result.Success(0)); }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Recover(1, (s, _) => { calls++; return Task.FromResult(Result.Success(s)); }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().MapError(e => { calls++; return e; }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().MapError(1, (_, e) => { calls++; return e; }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Inspect(_ => calls++));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Inspect(1, (_, _) => calls++));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().MapFailure(_ => { calls++; return -1; }, 0));
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().MapFailure(1, (_, _) => { calls++; return -1; }, 0));

        calls.Should().Be(0);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ValueTaskOfResult_WhenUninitialized_ThrowsInvalidOperationExceptionOnAllExtensions(bool completedFastPath)
    {
        int calls = 0;
        Func<ValueTask<Result>> getTask = completedFastPath
            ? () => new ValueTask<Result>(default(Result))
            : PendingDefaultValueTaskResultAsync;

        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Bind(() => { calls++; return Result.Success(); }).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Bind(1, _ => { calls++; return Result.Success(); }).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Bind(() => { calls++; return new ValueTask<Result>(Result.Success()); }).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Bind(_ => { calls++; return new ValueTask<Result>(Result.Success()); }).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Bind(() => { calls++; return Result.Success(42); }).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Bind(1, s => { calls++; return Result.Success(s); }).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Bind(() => { calls++; return new ValueTask<Result<int>>(Result.Success(42)); }).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Bind(_ => { calls++; return new ValueTask<Result<int>>(Result.Success(42)); }).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Map(() => { calls++; return 42; }).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Map(1, s => { calls++; return s; }).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Map(_ => { calls++; return new ValueTask<int>(42); }).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Match(() => { calls++; return 1; }, _ => { calls++; return 0; }).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Match(1, s => { calls++; return s; }, (_, _) => { calls++; return 0; }).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Execute(() => calls++, _ => calls++).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Execute(1, _ => calls++, (_, _) => calls++).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().TapOnSuccess(() => calls++).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().TapOnSuccess(1, _ => calls++).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().TapOnSuccess(() => { calls++; return ValueTask.CompletedTask; }).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().TapOnFailure(_ => calls++).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().TapOnFailure(1, (_, _) => calls++).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().TapOnFailure(_ => { calls++; return ValueTask.CompletedTask; }).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Ensure(() => { calls++; return true; }, SampleError).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Ensure(1, _ => { calls++; return true; }, SampleError).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().MapError(e => { calls++; return e; }).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().MapError(1, (_, e) => { calls++; return e; }).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Inspect(_ => calls++).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Inspect(1, (_, _) => calls++).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Recover(_ => { calls++; return Result.Success(); }).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Recover(1, (_, _) => { calls++; return Result.Success(); }).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Recover(_ => { calls++; return new ValueTask<Result>(Result.Success()); }).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().MapFailure(_ => { calls++; return -1; }, 0).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().MapFailure(1, (_, _) => { calls++; return -1; }, 0).AsTask());

        calls.Should().Be(0);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ValueTaskOfResultOfT_WhenUninitialized_ThrowsInvalidOperationExceptionOnAllExtensions(bool completedFastPath)
    {
        int calls = 0;
        Func<ValueTask<Result<int>>> getTask = completedFastPath
            ? () => new ValueTask<Result<int>>(default(Result<int>))
            : PendingDefaultValueTaskResultOfTAsync;

        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Map(v => { calls++; return v + 1; }).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Map(1, (s, v) => { calls++; return s + v; }).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Map(v => { calls++; return new ValueTask<int>(v + 1); }).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Map(1, (s, v) => { calls++; return new ValueTask<int>(s + v); }).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Bind(v => { calls++; return Result.Success(v + 1); }).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Bind(1, (s, v) => { calls++; return Result.Success(s + v); }).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Bind(v => { calls++; return new ValueTask<Result<int>>(Result.Success(v + 1)); }).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Bind(_ => { calls++; return new ValueTask<Result>(Result.Success()); }).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Bind(_ => { calls++; return Result.Success(); }).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Bind(1, (_, _) => { calls++; return Result.Success(); }).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Match(v => { calls++; return v; }, _ => { calls++; return -1; }).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Match(1, (s, v) => { calls++; return s + v; }, (_, _) => { calls++; return -1; }).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Execute(_ => calls++, _ => calls++).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Execute(1, (_, _) => calls++, (_, _) => calls++).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().TapOnSuccess(_ => calls++).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().TapOnSuccess(1, (_, _) => calls++).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().TapOnSuccess(_ => { calls++; return ValueTask.CompletedTask; }).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().TapOnFailure(_ => calls++).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().TapOnFailure(1, (_, _) => calls++).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().TapOnFailure(_ => { calls++; return ValueTask.CompletedTask; }).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Ensure(v => { calls++; return v > 0; }, SampleError).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Ensure(1, (s, v) => { calls++; return v > s; }, SampleError).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Ensure(v => { calls++; return new ValueTask<bool>(v > 0); }, SampleError).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Ensure(1, (s, v) => { calls++; return new ValueTask<bool>(v > s); }, SampleError).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Recover(_ => { calls++; return Result.Success(0); }).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Recover(1, (s, _) => { calls++; return Result.Success(s); }).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Recover(_ => { calls++; return new ValueTask<Result<int>>(Result.Success(0)); }).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Recover(1, (s, _) => { calls++; return new ValueTask<Result<int>>(Result.Success(s)); }).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().MapError(e => { calls++; return e; }).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().MapError(1, (_, e) => { calls++; return e; }).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Inspect(_ => calls++).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().Inspect(1, (_, _) => calls++).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().MapFailure(_ => { calls++; return -1; }, 0).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => getTask().MapFailure(1, (_, _) => { calls++; return -1; }, 0).AsTask());

        calls.Should().Be(0);
    }

    // RESULT-AUDIT-ASYNC-002: Pre-canceled & mid-flight CancellationToken

    private static async Task AssertTaskResultCanceledAsync(
        Result result,
        Func<Task<Result>, CancellationToken, Task> invoke)
    {
        var preCanceled = new CancellationToken(canceled: true);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => invoke(Task.FromResult(result), preCanceled));

        var pendingPreCanceledTcs = new TaskCompletionSource<Result>();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => invoke(pendingPreCanceledTcs.Task, preCanceled));

        using var cts = new CancellationTokenSource();
        var midFlightTcs = new TaskCompletionSource<Result>();
        var pipelineTask = invoke(midFlightTcs.Task, cts.Token);
        cts.Cancel();
        midFlightTcs.SetResult(result);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pipelineTask);
    }

    private static async Task AssertTaskResultOfTCanceledAsync(
        Result<int> result,
        Func<Task<Result<int>>, CancellationToken, Task> invoke)
    {
        var preCanceled = new CancellationToken(canceled: true);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => invoke(Task.FromResult(result), preCanceled));

        var pendingPreCanceledTcs = new TaskCompletionSource<Result<int>>();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => invoke(pendingPreCanceledTcs.Task, preCanceled));

        using var cts = new CancellationTokenSource();
        var midFlightTcs = new TaskCompletionSource<Result<int>>();
        var pipelineTask = invoke(midFlightTcs.Task, cts.Token);
        cts.Cancel();
        midFlightTcs.SetResult(result);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pipelineTask);
    }

    private static async Task AssertValueTaskResultCanceledAsync(
        Result result,
        Func<ValueTask<Result>, CancellationToken, Task> invoke)
    {
        var preCanceled = new CancellationToken(canceled: true);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => invoke(new ValueTask<Result>(result), preCanceled));

        var pendingPreCanceledTcs = new TaskCompletionSource<Result>();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => invoke(new ValueTask<Result>(pendingPreCanceledTcs.Task), preCanceled));

        using var cts = new CancellationTokenSource();
        var midFlightTcs = new TaskCompletionSource<Result>();
        var pipelineTask = invoke(new ValueTask<Result>(midFlightTcs.Task), cts.Token);
        cts.Cancel();
        midFlightTcs.SetResult(result);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pipelineTask);
    }

    private static async Task AssertValueTaskResultOfTCanceledAsync(
        Result<int> result,
        Func<ValueTask<Result<int>>, CancellationToken, Task> invoke)
    {
        var preCanceled = new CancellationToken(canceled: true);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => invoke(new ValueTask<Result<int>>(result), preCanceled));

        var pendingPreCanceledTcs = new TaskCompletionSource<Result<int>>();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => invoke(new ValueTask<Result<int>>(pendingPreCanceledTcs.Task), preCanceled));

        using var cts = new CancellationTokenSource();
        var midFlightTcs = new TaskCompletionSource<Result<int>>();
        var pipelineTask = invoke(new ValueTask<Result<int>>(midFlightTcs.Task), cts.Token);
        cts.Cancel();
        midFlightTcs.SetResult(result);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pipelineTask);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task TaskOfResult_WhenCancellationTokenIsCanceled_ThrowsOperationCanceledExceptionWithoutInvokingDelegate(bool isSuccess)
    {
        int calls = 0;
        var result = isSuccess ? Result.Success() : Result.Failure(SampleError);

        await AssertTaskResultCanceledAsync(result, (t, ct) => t.Bind(() => { calls++; return Result.Success(); }, ct));
        await AssertTaskResultCanceledAsync(result, (t, ct) => t.Bind(1, _ => { calls++; return Result.Success(); }, ct));
        await AssertTaskResultCanceledAsync(result, (t, ct) => t.Bind(() => { calls++; return Task.FromResult(Result.Success()); }, ct));
        await AssertTaskResultCanceledAsync(result, (t, ct) => t.Bind(_ => { calls++; return Task.FromResult(Result.Success()); }, ct));
        await AssertTaskResultCanceledAsync(result, (t, ct) => t.Bind(() => { calls++; return Result.Success(1); }, ct));
        await AssertTaskResultCanceledAsync(result, (t, ct) => t.Bind(1, s => { calls++; return Result.Success(s); }, ct));
        await AssertTaskResultCanceledAsync(result, (t, ct) => t.Bind(() => { calls++; return Task.FromResult(Result.Success(1)); }, ct));
        await AssertTaskResultCanceledAsync(result, (t, ct) => t.Bind(_ => { calls++; return Task.FromResult(Result.Success(1)); }, ct));
        await AssertTaskResultCanceledAsync(result, (t, ct) => t.Map(() => { calls++; return 1; }, ct));
        await AssertTaskResultCanceledAsync(result, (t, ct) => t.Map(1, s => { calls++; return s; }, ct));
        await AssertTaskResultCanceledAsync(result, (t, ct) => t.Map(_ => { calls++; return Task.FromResult(1); }, ct));
        await AssertTaskResultCanceledAsync(result, (t, ct) => t.Match(() => { calls++; return 1; }, _ => { calls++; return 0; }, ct));
        await AssertTaskResultCanceledAsync(result, (t, ct) => t.Match(1, s => { calls++; return s; }, (_, _) => { calls++; return 0; }, ct));
        await AssertTaskResultCanceledAsync(result, (t, ct) => t.Execute(() => calls++, _ => calls++, ct));
        await AssertTaskResultCanceledAsync(result, (t, ct) => t.Execute(1, _ => calls++, (_, _) => calls++, ct));
        await AssertTaskResultCanceledAsync(result, (t, ct) => t.TapOnSuccess(() => calls++, ct));
        await AssertTaskResultCanceledAsync(result, (t, ct) => t.TapOnSuccess(1, _ => calls++, ct));
        await AssertTaskResultCanceledAsync(result, (t, ct) => t.TapOnSuccess(() => { calls++; return Task.CompletedTask; }, ct));
        await AssertTaskResultCanceledAsync(result, (t, ct) => t.TapOnFailure(_ => calls++, ct));
        await AssertTaskResultCanceledAsync(result, (t, ct) => t.TapOnFailure(1, (_, _) => calls++, ct));
        await AssertTaskResultCanceledAsync(result, (t, ct) => t.TapOnFailure(_ => { calls++; return Task.CompletedTask; }, ct));
        await AssertTaskResultCanceledAsync(result, (t, ct) => t.Ensure(() => { calls++; return true; }, SampleError, ct));
        await AssertTaskResultCanceledAsync(result, (t, ct) => t.Ensure(1, _ => { calls++; return true; }, SampleError, ct));
        await AssertTaskResultCanceledAsync(result, (t, ct) => t.MapError(e => { calls++; return e; }, ct));
        await AssertTaskResultCanceledAsync(result, (t, ct) => t.MapError(1, (_, e) => { calls++; return e; }, ct));
        await AssertTaskResultCanceledAsync(result, (t, ct) => t.Inspect(_ => calls++, ct));
        await AssertTaskResultCanceledAsync(result, (t, ct) => t.Inspect(1, (_, _) => calls++, ct));
        await AssertTaskResultCanceledAsync(result, (t, ct) => t.Recover(_ => { calls++; return Result.Success(); }, ct));
        await AssertTaskResultCanceledAsync(result, (t, ct) => t.Recover(1, (_, _) => { calls++; return Result.Success(); }, ct));
        await AssertTaskResultCanceledAsync(result, (t, ct) => t.Recover(_ => { calls++; return Task.FromResult(Result.Success()); }, ct));
        await AssertTaskResultCanceledAsync(result, (t, ct) => t.MapFailure(_ => { calls++; return -1; }, 0, ct));
        await AssertTaskResultCanceledAsync(result, (t, ct) => t.MapFailure(1, (_, _) => { calls++; return -1; }, 0, ct));

        calls.Should().Be(0);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task TaskOfResultOfT_WhenCancellationTokenIsCanceled_ThrowsOperationCanceledExceptionWithoutInvokingDelegate(bool isSuccess)
    {
        int calls = 0;
        var result = isSuccess ? Result.Success(42) : Result.Failure<int>(SampleError);

        await AssertTaskResultOfTCanceledAsync(result, (t, ct) => t.Map(v => { calls++; return v + 1; }, ct));
        await AssertTaskResultOfTCanceledAsync(result, (t, ct) => t.Map(1, (s, v) => { calls++; return s + v; }, ct));
        await AssertTaskResultOfTCanceledAsync(result, (t, ct) => t.Map(v => { calls++; return Task.FromResult(v + 1); }, ct));
        await AssertTaskResultOfTCanceledAsync(result, (t, ct) => t.Map(1, (s, v) => { calls++; return Task.FromResult(s + v); }, ct));
        await AssertTaskResultOfTCanceledAsync(result, (t, ct) => t.Bind(v => { calls++; return Result.Success(v + 1); }, ct));
        await AssertTaskResultOfTCanceledAsync(result, (t, ct) => t.Bind(1, (s, v) => { calls++; return Result.Success(s + v); }, ct));
        await AssertTaskResultOfTCanceledAsync(result, (t, ct) => t.Bind(v => { calls++; return Task.FromResult(Result.Success(v + 1)); }, ct));
        await AssertTaskResultOfTCanceledAsync(result, (t, ct) => t.Bind(_ => { calls++; return Task.FromResult(Result.Success()); }, ct));
        await AssertTaskResultOfTCanceledAsync(result, (t, ct) => t.Bind(_ => { calls++; return Result.Success(); }, ct));
        await AssertTaskResultOfTCanceledAsync(result, (t, ct) => t.Bind(1, (_, _) => { calls++; return Result.Success(); }, ct));
        await AssertTaskResultOfTCanceledAsync(result, (t, ct) => t.Match(v => { calls++; return v; }, _ => { calls++; return -1; }, ct));
        await AssertTaskResultOfTCanceledAsync(result, (t, ct) => t.Match(1, (s, v) => { calls++; return s + v; }, (_, _) => { calls++; return -1; }, ct));
        await AssertTaskResultOfTCanceledAsync(result, (t, ct) => t.Execute(_ => calls++, _ => calls++, ct));
        await AssertTaskResultOfTCanceledAsync(result, (t, ct) => t.Execute(1, (_, _) => calls++, (_, _) => calls++, ct));
        await AssertTaskResultOfTCanceledAsync(result, (t, ct) => t.TapOnSuccess(_ => calls++, ct));
        await AssertTaskResultOfTCanceledAsync(result, (t, ct) => t.TapOnSuccess(1, (_, _) => calls++, ct));
        await AssertTaskResultOfTCanceledAsync(result, (t, ct) => t.TapOnSuccess(_ => { calls++; return Task.CompletedTask; }, ct));
        await AssertTaskResultOfTCanceledAsync(result, (t, ct) => t.TapOnFailure(_ => calls++, ct));
        await AssertTaskResultOfTCanceledAsync(result, (t, ct) => t.TapOnFailure(1, (_, _) => calls++, ct));
        await AssertTaskResultOfTCanceledAsync(result, (t, ct) => t.TapOnFailure(_ => { calls++; return Task.CompletedTask; }, ct));
        await AssertTaskResultOfTCanceledAsync(result, (t, ct) => t.Ensure(v => { calls++; return v > 0; }, SampleError, ct));
        await AssertTaskResultOfTCanceledAsync(result, (t, ct) => t.Ensure(1, (s, v) => { calls++; return v > s; }, SampleError, ct));
        await AssertTaskResultOfTCanceledAsync(result, (t, ct) => t.Ensure(v => { calls++; return Task.FromResult(v > 0); }, SampleError, ct));
        await AssertTaskResultOfTCanceledAsync(result, (t, ct) => t.Ensure(1, (s, v) => { calls++; return Task.FromResult(v > s); }, SampleError, ct));
        await AssertTaskResultOfTCanceledAsync(result, (t, ct) => t.Recover(_ => { calls++; return Result.Success(0); }, ct));
        await AssertTaskResultOfTCanceledAsync(result, (t, ct) => t.Recover(1, (s, _) => { calls++; return Result.Success(s); }, ct));
        await AssertTaskResultOfTCanceledAsync(result, (t, ct) => t.Recover(_ => { calls++; return Task.FromResult(Result.Success(0)); }, ct));
        await AssertTaskResultOfTCanceledAsync(result, (t, ct) => t.Recover(1, (s, _) => { calls++; return Task.FromResult(Result.Success(s)); }, ct));
        await AssertTaskResultOfTCanceledAsync(result, (t, ct) => t.MapError(e => { calls++; return e; }, ct));
        await AssertTaskResultOfTCanceledAsync(result, (t, ct) => t.MapError(1, (_, e) => { calls++; return e; }, ct));
        await AssertTaskResultOfTCanceledAsync(result, (t, ct) => t.Inspect(_ => calls++, ct));
        await AssertTaskResultOfTCanceledAsync(result, (t, ct) => t.Inspect(1, (_, _) => calls++, ct));
        await AssertTaskResultOfTCanceledAsync(result, (t, ct) => t.MapFailure(_ => { calls++; return -1; }, 0, ct));
        await AssertTaskResultOfTCanceledAsync(result, (t, ct) => t.MapFailure(1, (_, _) => { calls++; return -1; }, 0, ct));

        calls.Should().Be(0);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ValueTaskOfResult_WhenCancellationTokenIsCanceled_ThrowsOperationCanceledExceptionWithoutInvokingDelegate(bool isSuccess)
    {
        int calls = 0;
        var result = isSuccess ? Result.Success() : Result.Failure(SampleError);

        await AssertValueTaskResultCanceledAsync(result, (t, ct) => t.Bind(() => { calls++; return Result.Success(); }, ct).AsTask());
        await AssertValueTaskResultCanceledAsync(result, (t, ct) => t.Bind(1, _ => { calls++; return Result.Success(); }, ct).AsTask());
        await AssertValueTaskResultCanceledAsync(result, (t, ct) => t.Bind(() => { calls++; return new ValueTask<Result>(Result.Success()); }, ct).AsTask());
        await AssertValueTaskResultCanceledAsync(result, (t, ct) => t.Bind(_ => { calls++; return new ValueTask<Result>(Result.Success()); }, ct).AsTask());
        await AssertValueTaskResultCanceledAsync(result, (t, ct) => t.Bind(() => { calls++; return Result.Success(1); }, ct).AsTask());
        await AssertValueTaskResultCanceledAsync(result, (t, ct) => t.Bind(1, s => { calls++; return Result.Success(s); }, ct).AsTask());
        await AssertValueTaskResultCanceledAsync(result, (t, ct) => t.Bind(() => { calls++; return new ValueTask<Result<int>>(Result.Success(1)); }, ct).AsTask());
        await AssertValueTaskResultCanceledAsync(result, (t, ct) => t.Bind(_ => { calls++; return new ValueTask<Result<int>>(Result.Success(1)); }, ct).AsTask());
        await AssertValueTaskResultCanceledAsync(result, (t, ct) => t.Map(() => { calls++; return 1; }, ct).AsTask());
        await AssertValueTaskResultCanceledAsync(result, (t, ct) => t.Map(1, s => { calls++; return s; }, ct).AsTask());
        await AssertValueTaskResultCanceledAsync(result, (t, ct) => t.Map(_ => { calls++; return new ValueTask<int>(1); }, ct).AsTask());
        await AssertValueTaskResultCanceledAsync(result, (t, ct) => t.Match(() => { calls++; return 1; }, _ => { calls++; return 0; }, ct).AsTask());
        await AssertValueTaskResultCanceledAsync(result, (t, ct) => t.Match(1, s => { calls++; return s; }, (_, _) => { calls++; return 0; }, ct).AsTask());
        await AssertValueTaskResultCanceledAsync(result, (t, ct) => t.Execute(() => calls++, _ => calls++, ct).AsTask());
        await AssertValueTaskResultCanceledAsync(result, (t, ct) => t.Execute(1, _ => calls++, (_, _) => calls++, ct).AsTask());
        await AssertValueTaskResultCanceledAsync(result, (t, ct) => t.TapOnSuccess(() => calls++, ct).AsTask());
        await AssertValueTaskResultCanceledAsync(result, (t, ct) => t.TapOnSuccess(1, _ => calls++, ct).AsTask());
        await AssertValueTaskResultCanceledAsync(result, (t, ct) => t.TapOnSuccess(() => { calls++; return ValueTask.CompletedTask; }, ct).AsTask());
        await AssertValueTaskResultCanceledAsync(result, (t, ct) => t.TapOnFailure(_ => calls++, ct).AsTask());
        await AssertValueTaskResultCanceledAsync(result, (t, ct) => t.TapOnFailure(1, (_, _) => calls++, ct).AsTask());
        await AssertValueTaskResultCanceledAsync(result, (t, ct) => t.TapOnFailure(_ => { calls++; return ValueTask.CompletedTask; }, ct).AsTask());
        await AssertValueTaskResultCanceledAsync(result, (t, ct) => t.Ensure(() => { calls++; return true; }, SampleError, ct).AsTask());
        await AssertValueTaskResultCanceledAsync(result, (t, ct) => t.Ensure(1, _ => { calls++; return true; }, SampleError, ct).AsTask());
        await AssertValueTaskResultCanceledAsync(result, (t, ct) => t.MapError(e => { calls++; return e; }, ct).AsTask());
        await AssertValueTaskResultCanceledAsync(result, (t, ct) => t.MapError(1, (_, e) => { calls++; return e; }, ct).AsTask());
        await AssertValueTaskResultCanceledAsync(result, (t, ct) => t.Inspect(_ => calls++, ct).AsTask());
        await AssertValueTaskResultCanceledAsync(result, (t, ct) => t.Inspect(1, (_, _) => calls++, ct).AsTask());
        await AssertValueTaskResultCanceledAsync(result, (t, ct) => t.Recover(_ => { calls++; return Result.Success(); }, ct).AsTask());
        await AssertValueTaskResultCanceledAsync(result, (t, ct) => t.Recover(1, (_, _) => { calls++; return Result.Success(); }, ct).AsTask());
        await AssertValueTaskResultCanceledAsync(result, (t, ct) => t.Recover(_ => { calls++; return new ValueTask<Result>(Result.Success()); }, ct).AsTask());
        await AssertValueTaskResultCanceledAsync(result, (t, ct) => t.MapFailure(_ => { calls++; return -1; }, 0, ct).AsTask());
        await AssertValueTaskResultCanceledAsync(result, (t, ct) => t.MapFailure(1, (_, _) => { calls++; return -1; }, 0, ct).AsTask());

        calls.Should().Be(0);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ValueTaskOfResultOfT_WhenCancellationTokenIsCanceled_ThrowsOperationCanceledExceptionWithoutInvokingDelegate(bool isSuccess)
    {
        int calls = 0;
        var result = isSuccess ? Result.Success(42) : Result.Failure<int>(SampleError);

        await AssertValueTaskResultOfTCanceledAsync(result, (t, ct) => t.Map(v => { calls++; return v + 1; }, ct).AsTask());
        await AssertValueTaskResultOfTCanceledAsync(result, (t, ct) => t.Map(1, (s, v) => { calls++; return s + v; }, ct).AsTask());
        await AssertValueTaskResultOfTCanceledAsync(result, (t, ct) => t.Map(v => { calls++; return new ValueTask<int>(v + 1); }, ct).AsTask());
        await AssertValueTaskResultOfTCanceledAsync(result, (t, ct) => t.Map(1, (s, v) => { calls++; return new ValueTask<int>(s + v); }, ct).AsTask());
        await AssertValueTaskResultOfTCanceledAsync(result, (t, ct) => t.Bind(v => { calls++; return Result.Success(v + 1); }, ct).AsTask());
        await AssertValueTaskResultOfTCanceledAsync(result, (t, ct) => t.Bind(1, (s, v) => { calls++; return Result.Success(s + v); }, ct).AsTask());
        await AssertValueTaskResultOfTCanceledAsync(result, (t, ct) => t.Bind(v => { calls++; return new ValueTask<Result<int>>(Result.Success(v + 1)); }, ct).AsTask());
        await AssertValueTaskResultOfTCanceledAsync(result, (t, ct) => t.Bind(_ => { calls++; return new ValueTask<Result>(Result.Success()); }, ct).AsTask());
        await AssertValueTaskResultOfTCanceledAsync(result, (t, ct) => t.Bind(_ => { calls++; return Result.Success(); }, ct).AsTask());
        await AssertValueTaskResultOfTCanceledAsync(result, (t, ct) => t.Bind(1, (_, _) => { calls++; return Result.Success(); }, ct).AsTask());
        await AssertValueTaskResultOfTCanceledAsync(result, (t, ct) => t.Match(v => { calls++; return v; }, _ => { calls++; return -1; }, ct).AsTask());
        await AssertValueTaskResultOfTCanceledAsync(result, (t, ct) => t.Match(1, (s, v) => { calls++; return s + v; }, (_, _) => { calls++; return -1; }, ct).AsTask());
        await AssertValueTaskResultOfTCanceledAsync(result, (t, ct) => t.Execute(_ => calls++, _ => calls++, ct).AsTask());
        await AssertValueTaskResultOfTCanceledAsync(result, (t, ct) => t.Execute(1, (_, _) => calls++, (_, _) => calls++, ct).AsTask());
        await AssertValueTaskResultOfTCanceledAsync(result, (t, ct) => t.TapOnSuccess(_ => calls++, ct).AsTask());
        await AssertValueTaskResultOfTCanceledAsync(result, (t, ct) => t.TapOnSuccess(1, (_, _) => calls++, ct).AsTask());
        await AssertValueTaskResultOfTCanceledAsync(result, (t, ct) => t.TapOnSuccess(_ => { calls++; return ValueTask.CompletedTask; }, ct).AsTask());
        await AssertValueTaskResultOfTCanceledAsync(result, (t, ct) => t.TapOnFailure(_ => calls++, ct).AsTask());
        await AssertValueTaskResultOfTCanceledAsync(result, (t, ct) => t.TapOnFailure(1, (_, _) => calls++, ct).AsTask());
        await AssertValueTaskResultOfTCanceledAsync(result, (t, ct) => t.TapOnFailure(_ => { calls++; return ValueTask.CompletedTask; }, ct).AsTask());
        await AssertValueTaskResultOfTCanceledAsync(result, (t, ct) => t.Ensure(v => { calls++; return v > 0; }, SampleError, ct).AsTask());
        await AssertValueTaskResultOfTCanceledAsync(result, (t, ct) => t.Ensure(1, (s, v) => { calls++; return v > s; }, SampleError, ct).AsTask());
        await AssertValueTaskResultOfTCanceledAsync(result, (t, ct) => t.Ensure(v => { calls++; return new ValueTask<bool>(v > 0); }, SampleError, ct).AsTask());
        await AssertValueTaskResultOfTCanceledAsync(result, (t, ct) => t.Ensure(1, (s, v) => { calls++; return new ValueTask<bool>(v > s); }, SampleError, ct).AsTask());
        await AssertValueTaskResultOfTCanceledAsync(result, (t, ct) => t.Recover(_ => { calls++; return Result.Success(0); }, ct).AsTask());
        await AssertValueTaskResultOfTCanceledAsync(result, (t, ct) => t.Recover(1, (s, _) => { calls++; return Result.Success(s); }, ct).AsTask());
        await AssertValueTaskResultOfTCanceledAsync(result, (t, ct) => t.Recover(_ => { calls++; return new ValueTask<Result<int>>(Result.Success(0)); }, ct).AsTask());
        await AssertValueTaskResultOfTCanceledAsync(result, (t, ct) => t.Recover(1, (s, _) => { calls++; return new ValueTask<Result<int>>(Result.Success(s)); }, ct).AsTask());
        await AssertValueTaskResultOfTCanceledAsync(result, (t, ct) => t.MapError(e => { calls++; return e; }, ct).AsTask());
        await AssertValueTaskResultOfTCanceledAsync(result, (t, ct) => t.MapError(1, (_, e) => { calls++; return e; }, ct).AsTask());
        await AssertValueTaskResultOfTCanceledAsync(result, (t, ct) => t.Inspect(_ => calls++, ct).AsTask());
        await AssertValueTaskResultOfTCanceledAsync(result, (t, ct) => t.Inspect(1, (_, _) => calls++, ct).AsTask());
        await AssertValueTaskResultOfTCanceledAsync(result, (t, ct) => t.MapFailure(_ => { calls++; return -1; }, 0, ct).AsTask());
        await AssertValueTaskResultOfTCanceledAsync(result, (t, ct) => t.MapFailure(1, (_, _) => { calls++; return -1; }, 0, ct).AsTask());

        calls.Should().Be(0);
    }

    [Fact]
    public async Task MidFlightCancellation_WhenTaskCompletesAfterCancel_ThrowsOperationCanceledExceptionAndSkipsDelegate()
    {
        using var cts = new CancellationTokenSource();
        var tcs = new TaskCompletionSource<Result<int>>();
        int calls = 0;

        var pipelineTask = tcs.Task.Map(v => { calls++; return v + 1; }, cts.Token);
        await cts.CancelAsync();
        tcs.SetResult(Result.Success(10));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pipelineTask);
        calls.Should().Be(0);
    }

    // RESULT-AUDIT-SEMANTIC-001: default(ErrorBuilder) guard

    [Fact]
    public void DefaultErrorBuilder_WhenAccessed_ThrowsInvalidOperationException()
    {
        ErrorBuilder uninitialized = default;

        var ex = Assert.Throws<InvalidOperationException>(() => uninitialized.Build());
        ex.Message.Should().Be("Cannot operate on an uninitialized default ErrorBuilder. Always construct ErrorBuilder via Error.Create(code, description) or error.ToBuilder().");
        Assert.Throws<InvalidOperationException>(() => uninitialized.WithType(ErrorType.Validation));
        Assert.Throws<InvalidOperationException>(() => uninitialized.WithSeverity(ErrorSeverity.Warning));
        Assert.Throws<InvalidOperationException>(() => uninitialized.WithRetryability(ErrorRetryability.Transient));
        Assert.Throws<InvalidOperationException>(() => uninitialized.WithDescriptionKey("key"));
        Assert.Throws<InvalidOperationException>(() => uninitialized.WithTraceId("trace-123"));
        Assert.Throws<InvalidOperationException>(() => uninitialized.WithTraceId(ActivityTraceId.CreateRandom()));
        Assert.Throws<InvalidOperationException>(() => uninitialized.WithCorrelationId("corr-123"));
        Assert.Throws<InvalidOperationException>(() => uninitialized.WithInnerError(SampleError));
        Assert.Throws<InvalidOperationException>(() => uninitialized.WithInnerErrors(new[] { SampleError }));
        Assert.Throws<InvalidOperationException>(() => uninitialized.WithMetadata("k", "v"));
        Assert.Throws<InvalidOperationException>(() => uninitialized.WithMetadata(new Dictionary<string, object> { ["k"] = "v" }));
    }

    // RESULT-AUDIT-SEMANTIC-002: Error.ToBuilder().Build() StrictEquals parity

    [Fact]
    public void ErrorToBuilderBuild_UnderActiveActivity_PreservesStrictEqualsAndHashCode()
    {
        using var activity = new Activity("TestOperation");
        activity.SetIdFormat(ActivityIdFormat.W3C);
        activity.Start();

        var original = Error.Validation("Val.Code", "Validation failed")
            .WithMetadata("field", "email");
        var rebuilt = original.ToBuilder().Build();

        original.TraceId.Should().NotBeNullOrEmpty();
        rebuilt.TraceId.Should().Be(original.TraceId);
        original.StrictEquals(rebuilt).Should().BeTrue();
        rebuilt.StrictEquals(original).Should().BeTrue();
        ErrorEqualityComparer.Strict.Equals(original, rebuilt).Should().BeTrue();
        ErrorEqualityComparer.Strict.GetHashCode(original).Should().Be(ErrorEqualityComparer.Strict.GetHashCode(rebuilt));
    }

    // RESULT-AUDIT-SEMANTIC-003: Sentinel errors do not capture ambient TraceId

    [Fact]
    public void SentinelErrors_DoNotCaptureAmbientTraceId()
    {
        using var activity = new Activity("AmbientTest");
        activity.SetIdFormat(ActivityIdFormat.W3C);
        activity.Start();

        Error.None.TraceId.Should().BeNull();
        Error.NullValue.TraceId.Should().BeNull();
        WellKnownErrors.UninitializedError.TraceId.Should().BeNull();

        var filtered = from x in Result.Success(5)
                       where x > 10
                       select x;
        filtered.IsFailure.Should().BeTrue();
        filtered.Error.TraceId.Should().BeNull();
    }

    [Fact]
    public void SynchronousCoreMethods_KillUnmaskedMutants()
    {
        Result uninit = default;
        Result<int> uninitT = default;

        Assert.Throws<InvalidOperationException>(() => uninit.MapFailure(1, (s, _) => s, 0));
        Assert.Throws<InvalidOperationException>(() => uninit.TapOnFailure(_ => { }));
        Assert.Throws<InvalidOperationException>(() => uninit.TapOnFailure(1, (_, _) => { }));
        Assert.Throws<InvalidOperationException>(() => uninitT.MapFailure(_ => -1, 0));
        Assert.Throws<InvalidOperationException>(() => uninitT.MapFailure(1, (s, _) => s, 0));

        int calls = 0;
        Result.Success().TapOnFailure(_ => calls++);
        Result.Success().TapOnFailure(1, (_, _) => calls++);
        calls.Should().Be(0);

        Result.Failure(SampleError).TapOnFailure(_ => calls++);
        Result.Failure(SampleError).TapOnFailure(10, (s, _) => calls += s);
        calls.Should().Be(11);

        ((IResultOutcome)Result.Success()).Error.Should().BeNull();
        ((IResultOutcome)Result.Failure(SampleError)).Error.Should().BeSameAs(SampleError);
        ((IResultOutcome)Result.Success(42)).Error.Should().BeNull();
        ((IResultOutcome)Result.Failure<int>(SampleError)).Error.Should().BeSameAs(SampleError);

        uninitT.TryGetValue(out int v0, out bool u0).Should().BeFalse();
        v0.Should().Be(0);
        u0.Should().BeTrue();

        Result.Success(99).TryGetValue(out int v1, out bool u1).Should().BeTrue();
        v1.Should().Be(99);
        u1.Should().BeFalse();

        Result.Failure<int>(SampleError).TryGetValue(out int v2, out bool u2).Should().BeFalse();
        v2.Should().Be(0);
        u2.Should().BeFalse();
    }

    [Fact]
    public void ErrorConstructor_WhenInnerErrorsContainsNull_ThrowsArgumentException()
    {
        var arrWithNull = new Error[] { SampleError, null! };
        var ex1 = Assert.Throws<ArgumentException>("innerErrors", () => _ = new Error("E", "D", innerErrors: arrWithNull));
        ex1.Message.Should().Contain("Inner errors collection cannot contain null elements.");

        var immWithNull = System.Collections.Immutable.ImmutableArray.Create((Error)null!);
        var ex2 = Assert.Throws<ArgumentException>("innerErrors", () => _ = new Error("E", "D", innerErrors: immWithNull));
        ex2.Message.Should().Contain("Inner errors collection cannot contain null elements.");
    }

    [Fact]
    public void CompositeErrorGetHashCode_Default_DifferentiatesAllInnerFieldsAndCapsAtMaxDepth()
    {
        var sameCodeA = Result.Combine(
            Result.Failure(Error.Validation("VAL", "Email invalid")),
            Result.Failure(Error.Validation("VAL", "Age invalid"))).Error;
        var sameCodeB = Result.Combine(
            Result.Failure(Error.Validation("VAL", "Phone invalid")),
            Result.Failure(Error.Validation("VAL", "Zip invalid"))).Error;

        sameCodeA.GetHashCode().Should().NotBe(sameCodeB.GetHashCode());
        ErrorEqualityComparer.Default.GetHashCode(sameCodeA).Should().NotBe(ErrorEqualityComparer.Default.GetHashCode(sameCodeB));

        var sevA = Error.Create("P", "Parent").WithInnerError(Error.Create("C", "Child").WithSeverity(ErrorSeverity.Warning).Build()).Build();
        var sevB = Error.Create("P", "Parent").WithInnerError(Error.Create("C", "Child").WithSeverity(ErrorSeverity.Critical).Build()).Build();
        sevA.GetHashCode().Should().NotBe(sevB.GetHashCode());

        var retA = Error.Create("P", "Parent").WithInnerError(Error.Create("C", "Child").WithRetryability(ErrorRetryability.Transient).Build()).Build();
        var retB = Error.Create("P", "Parent").WithInnerError(Error.Create("C", "Child").WithRetryability(ErrorRetryability.Permanent).Build()).Build();
        retA.GetHashCode().Should().NotBe(retB.GetHashCode());

        var nestedA = Result.Combine(Result.Failure(sameCodeA), Result.Failure(SampleError)).Error;
        var nestedB = Result.Combine(Result.Failure(sameCodeB), Result.Failure(SampleError)).Error;
        nestedA.GetHashCode().Should().NotBe(nestedB.GetHashCode());

        // Depth == 32 still differentiates leaf, while depth > 32 caps cleanly without throwing or overflowing
        var boundaryA = Error.Failure("LeafA", "LeafA");
        var boundaryB = Error.Failure("LeafB", "LeafB");
        for (int i = 1; i <= 32; i++)
        {
            boundaryA = Error.Failure($"N{i}", $"Node_{i}", boundaryA);
            boundaryB = Error.Failure($"N{i}", $"Node_{i}", boundaryB);
        }
        boundaryA.GetHashCode().Should().NotBe(boundaryB.GetHashCode());

        var deepA = Error.Failure("N33", "Node_33", boundaryA);
        var deepB = Error.Failure("N33", "Node_33", boundaryB);
        deepA.GetHashCode().Should().Be(deepB.GetHashCode());
    }

    [Fact]
    public void TryGetRawValue_HandlesCovariantNullSuccessAndDefaultInterfaceImplementation()
    {
        IResultOutcome nullStringSuccess = Result.Success<string?>(null);
        nullStringSuccess.TryGetRawValue<string?>(out var s).Should().BeTrue();
        s.Should().BeNull();
        nullStringSuccess.TryGetRawValue<object?>(out var obj).Should().BeTrue();
        obj.Should().BeNull();
        nullStringSuccess.TryGetRawValue<System.Collections.Generic.IEnumerable<char>?>(out var chars).Should().BeTrue();
        chars.Should().BeNull();
        nullStringSuccess.TryGetRawValue<int>(out int intVal).Should().BeFalse();
        intVal.Should().Be(0);
        nullStringSuccess.TryGetRawValue<System.Uri?>(out var uriVal).Should().BeFalse();
        uriVal.Should().BeNull();

        IResultOutcome nullNullableInt = Result.Success<int?>(null);
        nullNullableInt.TryGetRawValue<int?>(out var ni).Should().BeTrue();
        ni.Should().BeNull();
        nullNullableInt.TryGetRawValue<object?>(out var nObj).Should().BeTrue();
        nObj.Should().BeNull();
        nullNullableInt.TryGetRawValue<int>(out _).Should().BeFalse();

        IResultOutcome customSuccess = new CustomOutcome(true, 77);
        customSuccess.TryGetRawValue<int>(out int extracted).Should().BeTrue();
        extracted.Should().Be(77);
        customSuccess.TryGetRawValue<string>(out _).Should().BeFalse();

        IResultOutcome customFailure = new CustomOutcome(false, 77);
        customFailure.TryGetRawValue<int>(out _).Should().BeFalse();
    }

    private sealed class CustomOutcome(bool isSuccess, object? rawValue) : IResultOutcome
    {
        public bool IsSuccess => isSuccess;
        public bool IsFailure => !isSuccess;
        public bool IsUninitialized => false;
        public Error? Error => isSuccess ? null : SampleError;
        public object? RawValue => rawValue;
    }
}

