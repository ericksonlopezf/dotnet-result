// Copyright © Erickson Lopez. MIT License.
using System;
using System.Threading;
using System.Threading.Tasks;
using Polly;
using Xunit;

namespace EricksonLopez.Result.Polly.Tests;

public sealed class PollyBranchCoverageTests
{
    [Fact]
    public async Task AllTypedAndUntypedPipelineOverloads_And_NullGuards_AreCovered()
    {
        var raw = new ResiliencePipelineBuilder().Build();
        var typedT = new ResiliencePipelineBuilder<Result<int>>().Build();
        var typedR = new ResiliencePipelineBuilder<Result>().Build();

        Assert.Equal(9, (await raw.ExecuteResultAsync(4, static (s, _) => ValueTask.FromResult(Result<int>.Success(s + 5)))).Value);
        Assert.True((await raw.ExecuteResultAsync(4, static (s, _) => ValueTask.FromResult(s == 4 ? Result.Success() : Result.Failure(Error.Failure("E", "D"))))).IsSuccess);

        Assert.Equal(7, typedT.ExecuteResult(static () => Result<int>.Success(7)).Value);
        Assert.Equal(7, typedR.ExecuteResult(static () => Result.Success()).IsSuccess ? 7 : 0);
        Assert.True((await typedR.ExecuteResultAsync(static _ => ValueTask.FromResult(Result.Success()))).IsSuccess);

        ResiliencePipeline nullRaw = null!;
        ResiliencePipeline<Result<int>> nullTypedT = null!;
        ResiliencePipeline<Result> nullTypedR = null!;
        ResiliencePipelineBuilder<Result<int>> nullBuilderT = null!;
        ResiliencePipelineBuilder<Result> nullBuilderR = null!;

        Assert.Throws<ArgumentNullException>(() => nullTypedT.ExecuteResult(static () => Result<int>.Success(1)));
        Assert.Throws<ArgumentNullException>(() => typedT.ExecuteResult((Func<Result<int>>)null!));
        Assert.Throws<ArgumentNullException>(() => nullTypedT.ExecuteResult(1, static s => Result<int>.Success(s)));
        Assert.Throws<ArgumentNullException>(() => typedT.ExecuteResult(1, (Func<int, Result<int>>)null!));

        Assert.Throws<ArgumentNullException>(() => nullTypedR.ExecuteResult(static () => Result.Success()));
        Assert.Throws<ArgumentNullException>(() => typedR.ExecuteResult((Func<Result>)null!));
        Assert.Throws<ArgumentNullException>(() => nullTypedR.ExecuteResult(1, static _ => Result.Success()));
        Assert.Throws<ArgumentNullException>(() => typedR.ExecuteResult(1, (Func<int, Result>)null!));

        await Assert.ThrowsAsync<ArgumentNullException>(async () => await nullRaw.ExecuteResultAsync(1, static (s, _) => ValueTask.FromResult(Result<int>.Success(s))));
        await Assert.ThrowsAsync<ArgumentNullException>(async () => await raw.ExecuteResultAsync(1, (Func<int, CancellationToken, ValueTask<Result<int>>>)null!));
        await Assert.ThrowsAsync<ArgumentNullException>(async () => await nullRaw.ExecuteResultAsync(1, static (_, _) => ValueTask.FromResult(Result.Success())));
        await Assert.ThrowsAsync<ArgumentNullException>(async () => await raw.ExecuteResultAsync(1, (Func<int, CancellationToken, ValueTask<Result>>)null!));

        await Assert.ThrowsAsync<ArgumentNullException>(async () => await nullTypedT.ExecuteResultAsync(1, static (s, _) => ValueTask.FromResult(Result<int>.Success(s))));
        await Assert.ThrowsAsync<ArgumentNullException>(async () => await typedT.ExecuteResultAsync(1, (Func<int, CancellationToken, ValueTask<Result<int>>>)null!));
        await Assert.ThrowsAsync<ArgumentNullException>(async () => await nullTypedR.ExecuteResultAsync(static _ => ValueTask.FromResult(Result.Success())));
        await Assert.ThrowsAsync<ArgumentNullException>(async () => await typedR.ExecuteResultAsync((Func<CancellationToken, ValueTask<Result>>)null!));
        await Assert.ThrowsAsync<ArgumentNullException>(async () => await nullTypedR.ExecuteResultAsync(1, static (_, _) => ValueTask.FromResult(Result.Success())));
        await Assert.ThrowsAsync<ArgumentNullException>(async () => await typedR.ExecuteResultAsync(1, (Func<int, CancellationToken, ValueTask<Result>>)null!));

        var exCbT = Assert.Throws<ArgumentNullException>("builder", () => nullBuilderT.AddResultCircuitBreaker());
        Assert.DoesNotContain("AddCircuitBreaker", exCbT.StackTrace);
        var exCbR = Assert.Throws<ArgumentNullException>("builder", () => nullBuilderR.AddResultCircuitBreaker());
        Assert.DoesNotContain("AddCircuitBreaker", exCbR.StackTrace);
        var exRtT = Assert.Throws<ArgumentNullException>("builder", () => nullBuilderT.AddResultRetry());
        Assert.DoesNotContain("AddRetry", exRtT.StackTrace);
        var exRtR = Assert.Throws<ArgumentNullException>("builder", () => nullBuilderR.AddResultRetry());
        Assert.DoesNotContain("AddRetry", exRtR.StackTrace);

        // Cover default null retry delay and transient retry execution
        int retryCallsT = 0;
        var retryT = new ResiliencePipelineBuilder<Result<int>>().AddResultRetry(maxRetryAttempts: 1, delay: null).Build();
        var retryOutT = retryT.ExecuteResult(() =>
        {
            retryCallsT++;
            return retryCallsT == 1
                ? Result<int>.Failure(Error.Unavailable("T", "Transient").WithRetryability(ErrorRetryability.Transient))
                : Result<int>.Success(42);
        });
        Assert.Equal(2, retryCallsT);
        Assert.Equal(42, retryOutT.Value);

        int retryCallsR = 0;
        var retryR = new ResiliencePipelineBuilder<Result>().AddResultRetry(maxRetryAttempts: 1, delay: null).Build();
        var retryOutR = retryR.ExecuteResult(() =>
        {
            retryCallsR++;
            return retryCallsR == 1
                ? Result.Failure(Error.Unavailable("T", "Transient").WithRetryability(ErrorRetryability.Transient))
                : Result.Success();
        });
        Assert.Equal(2, retryCallsR);
        Assert.True(retryOutR.IsSuccess);

        // Cover default null samplingDuration/breakDuration and fatal/canceled predicate branches
        var cbT = new ResiliencePipelineBuilder<Result<int>>().AddResultCircuitBreaker(failureRatio: 0.5, minimumThroughput: 2).Build();
        var cbR = new ResiliencePipelineBuilder<Result>().AddResultCircuitBreaker(failureRatio: 0.5, minimumThroughput: 2).Build();
        var transient = Error.Unavailable("CB.Fail", "Transient").WithRetryability(ErrorRetryability.Transient);
        cbT.ExecuteResult(() => Result<int>.Failure(transient));
        cbT.ExecuteResult(() => Result<int>.Failure(transient));
        Assert.Throws<global::Polly.CircuitBreaker.BrokenCircuitException>(() => cbT.ExecuteResult(static () => Result<int>.Success(3)));

        cbR.ExecuteResult(() => Result.Failure(transient));
        cbR.ExecuteResult(() => Result.Failure(transient));
        Assert.Throws<global::Polly.CircuitBreaker.BrokenCircuitException>(() => cbR.ExecuteResult(static () => Result.Success()));

        var cbCleanT = new ResiliencePipelineBuilder<Result<int>>().AddResultCircuitBreaker().Build();
        var cbCleanR = new ResiliencePipelineBuilder<Result>().AddResultCircuitBreaker().Build();
        Assert.Equal(3, cbCleanT.ExecuteResult(static () => Result<int>.Success(3)).Value);
        Assert.True(cbCleanR.ExecuteResult(static () => Result.Success()).IsSuccess);
        Assert.Throws<OperationCanceledException>(() => cbCleanR.ExecuteResult(static () => { throw new OperationCanceledException(); }));
#pragma warning disable CA2201 // Intentional instantiation of reserved runtime exception types to verify fatal-exception pass-through
        Assert.Throws<OutOfMemoryException>(() => cbCleanR.ExecuteResult(static () => { throw new OutOfMemoryException(); }));
        Assert.Throws<AccessViolationException>(() => cbCleanR.ExecuteResult(static () => { throw new AccessViolationException(); }));
        Assert.Throws<StackOverflowException>(() => cbCleanR.ExecuteResult(static () => { throw new StackOverflowException(); }));
        Assert.Throws<BadImageFormatException>(() => cbCleanR.ExecuteResult(static () => { throw new BadImageFormatException(); }));
        Assert.Throws<InvalidProgramException>(() => cbCleanR.ExecuteResult(static () => { throw new InvalidProgramException(); }));
        Assert.Throws<OperationCanceledException>(() => cbCleanT.ExecuteResult(static () => { throw new OperationCanceledException(); }));
        Assert.Throws<OutOfMemoryException>(() => cbCleanT.ExecuteResult(static () => { throw new OutOfMemoryException(); }));
        Assert.Throws<AccessViolationException>(() => cbCleanT.ExecuteResult(static () => { throw new AccessViolationException(); }));
        Assert.Throws<StackOverflowException>(() => cbCleanT.ExecuteResult(static () => { throw new StackOverflowException(); }));
#pragma warning restore CA2201
        Assert.Throws<BadImageFormatException>(() => cbCleanT.ExecuteResult(static () => { throw new BadImageFormatException(); }));
        Assert.Throws<InvalidProgramException>(() => cbCleanT.ExecuteResult(static () => { throw new InvalidProgramException(); }));
    }

    private sealed class ManualTimeProvider : TimeProvider
    {
        private DateTimeOffset _utcNow = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        public System.Collections.Generic.List<TimeSpan> RecordedDelays { get; } = [];
        public override DateTimeOffset GetUtcNow() => _utcNow;
        public override long GetTimestamp() => _utcNow.UtcTicks;
        public void Advance(TimeSpan delta) => _utcNow = _utcNow.Add(delta);
        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            RecordedDelays.Add(dueTime);
            callback(state);
            return new NoOpTimer();
        }
        private sealed class NoOpTimer : ITimer
        {
            public bool Change(TimeSpan dueTime, TimeSpan period) => true;
            public void Dispose() { }
            public ValueTask DisposeAsync() => ValueTask.CompletedTask;
        }
    }

    [Fact]
    public void RetryAndCircuitBreaker_ExplicitDurationsAndThresholds_OverridePollyDefaultsDeterministically()
    {
        var time = new ManualTimeProvider();
        int attemptsT = 0;
        var transient = Error.Unavailable("CB.Fail", "Transient").WithRetryability(ErrorRetryability.Transient);

        var retryT = new ResiliencePipelineBuilder<Result<int>> { TimeProvider = time }
            .AddResultRetry(maxRetryAttempts: 1, delay: TimeSpan.FromSeconds(7))
            .Build();
        retryT.ExecuteResult(() => ++attemptsT == 1 ? Result<int>.Failure(transient) : Result<int>.Success(1));
        Assert.Contains(TimeSpan.FromSeconds(7), time.RecordedDelays);

        int attemptsR = 0;
        var retryR = new ResiliencePipelineBuilder<Result> { TimeProvider = time }
            .AddResultRetry(maxRetryAttempts: 1, delay: TimeSpan.FromSeconds(8))
            .Build();
        retryR.ExecuteResult(() => ++attemptsR == 1 ? Result.Failure(transient) : Result.Success());
        Assert.Contains(TimeSpan.FromSeconds(8), time.RecordedDelays);

        // SamplingDuration = 12s (vs 30s default), BreakDuration = 9s (vs 30s default), failureRatio = 0.9, minimumThroughput = 2
        var cbTimeT = new ManualTimeProvider();
        var cbT = new ResiliencePipelineBuilder<Result<int>> { TimeProvider = cbTimeT }
            .AddResultCircuitBreaker(failureRatio: 0.9, minimumThroughput: 2, samplingDuration: TimeSpan.FromSeconds(12), breakDuration: TimeSpan.FromSeconds(9))
            .Build();
        cbT.ExecuteResult(() => Result<int>.Failure(transient));
        cbTimeT.Advance(TimeSpan.FromSeconds(15)); // outside 12s window, inside 30s
        cbT.ExecuteResult(() => Result<int>.Failure(transient)); // must NOT open if samplingDuration == 12s (throughput 1 < 2)
        cbTimeT.Advance(TimeSpan.FromSeconds(15)); // clean 12s window
        cbT.ExecuteResult(() => Result<int>.Failure(transient));
        cbT.ExecuteResult(() => Result<int>.Failure(transient)); // 2/2 = 100% >= 0.9 -> opens now
        Assert.Throws<global::Polly.CircuitBreaker.BrokenCircuitException>(() => cbT.ExecuteResult(static () => Result<int>.Success(5)));
        cbTimeT.Advance(TimeSpan.FromSeconds(10)); // past 9s breakDuration, before 30s default
        Assert.Equal(6, cbT.ExecuteResult(static () => Result<int>.Success(6)).Value);

        // Same deterministic window checks for non-generic Result
        var cbTimeR = new ManualTimeProvider();
        var cbR = new ResiliencePipelineBuilder<Result> { TimeProvider = cbTimeR }
            .AddResultCircuitBreaker(failureRatio: 0.9, minimumThroughput: 2, samplingDuration: TimeSpan.FromSeconds(12), breakDuration: TimeSpan.FromSeconds(9))
            .Build();
        cbR.ExecuteResult(() => Result.Failure(transient));
        cbTimeR.Advance(TimeSpan.FromSeconds(15));
        cbR.ExecuteResult(() => Result.Failure(transient));
        cbTimeR.Advance(TimeSpan.FromSeconds(15));
        cbR.ExecuteResult(() => Result.Failure(transient));
        cbR.ExecuteResult(() => Result.Failure(transient));
        Assert.Throws<global::Polly.CircuitBreaker.BrokenCircuitException>(() => cbR.ExecuteResult(static () => Result.Success()));
        cbTimeR.Advance(TimeSpan.FromSeconds(10));
        Assert.True(cbR.ExecuteResult(static () => Result.Success()).IsSuccess);

        // Verify Retry non-fatal vs OperationCanceledException and fatal exceptions invoke callback exactly once (no retries)
        int oceCalls = 0;
        Assert.Throws<OperationCanceledException>(() => retryT.ExecuteResult(() => { oceCalls++; throw new OperationCanceledException(); }));
        Assert.Equal(1, oceCalls);

#pragma warning disable CA2201 // Intentional instantiation of reserved runtime exception types to verify fatal-exception pass-through without retry
        int oomCalls = 0;
        Assert.Throws<OutOfMemoryException>(() => retryT.ExecuteResult(() => { oomCalls++; throw new OutOfMemoryException(); }));
        Assert.Equal(1, oomCalls);

        int avCalls = 0;
        Assert.Throws<AccessViolationException>(() => retryT.ExecuteResult(() => { avCalls++; throw new AccessViolationException(); }));
        Assert.Equal(1, avCalls);

        int soCalls = 0;
        Assert.Throws<StackOverflowException>(() => retryT.ExecuteResult(() => { soCalls++; throw new StackOverflowException(); }));
        Assert.Equal(1, soCalls);
#pragma warning restore CA2201

        int bifCalls = 0;
        Assert.Throws<BadImageFormatException>(() => retryT.ExecuteResult(() => { bifCalls++; throw new BadImageFormatException(); }));
        Assert.Equal(1, bifCalls);
    }
}

