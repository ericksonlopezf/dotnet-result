// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace EricksonLopez.Result.Tests.Audit;

public sealed class CoreAndValueTaskBranchCoverageTests
{
    [Fact]
    public void Error_Result_And_ResultOfT_CoverFormattingFactoriesConversionsAndTryStateBranches()
    {
        var meta = new Dictionary<string, object> { ["field"] = "email", ["apiKey"] = "secret123" };
        var vErr = Error.Validation("Val.Meta", "Invalid", meta);
        var cErr = Error.Conflict("Con.Meta", "Conflict", meta);
        var nfId = Error.NotFound("Order", 42);
        var nfKey = Error.NotFound("Order", (object)"ORD-1");
        var unauth = Error.Unauthorized("Missing token");
        var biz = Error.Business("Biz.Rule", "Violated");

        Assert.Equal(ErrorType.Validation, vErr.Type);
        Assert.Equal(ErrorType.Conflict, cErr.Type);
        Assert.Equal("Order.NotFound", nfId.Code);
        Assert.Equal("Order.NotFound", nfKey.Code);
        Assert.Equal("Error.Unauthorized", unauth.Code);
        Assert.Equal(ErrorType.Domain, biz.Type);

        string implicitNullCode = (Error)null!;
        Assert.Equal(string.Empty, implicitNullCode);
        string implicitValidCode = biz;
        Assert.Equal("Biz.Rule", implicitValidCode);

        // Deep inner-error tree (depth >= 4 truncation) + ambient TraceId + CorrelationId + Metadata in ToString / ToDetailedString
        using var listener = new ActivityListener
        {
            ShouldListenTo = static _ => true,
            Sample = static (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData
        };
        ActivitySource.AddActivityListener(listener);
        using var src = new ActivitySource("Audit.BranchTest");
        using var act = src.StartActivity("Op");

        Error leaf = Error.Failure("E.5", "Line1\r\nLine2");
        Error d4 = Error.Custom("E.4", "D4", ErrorType.Failure, innerErrors: new[] { leaf });
        Error d3 = Error.Custom("E.3", "D3", ErrorType.Failure, innerErrors: new[] { d4 });
        Error d2 = Error.Custom("E.2", "D2", ErrorType.Failure, innerErrors: new[] { d3 });
        Error d1 = Error.Custom("E.1", "D1", ErrorType.Failure, innerErrors: new[] { d2, biz });
        Error root = Error.Custom("E.0", "Root", ErrorType.Failure, metadata: meta, innerErrors: new[] { d1 })
            .WithCorrelationId("corr-123");

        string rendered = root.ToString();
        Assert.Contains("TraceId=", rendered, StringComparison.Ordinal);
        Assert.Contains("CorrelationId=corr-123", rendered, StringComparison.Ordinal);
        Assert.Contains("[REDACTED]", rendered, StringComparison.Ordinal);
        Assert.Contains("1 nested]", rendered, StringComparison.Ordinal);
        Assert.DoesNotContain("Metadata=", root.ToDetailedString(includeMetadata: false), StringComparison.Ordinal);

        // Result & Result<T> ToString, implicit conversion, IResultOutcome.TryGetRawValue, Ensure<TState>, Try<TState>
        Result rOk = Result.Success();
        Result rFail = Result.Failure(biz);
        Result rUninit = default;

        Assert.Equal("Success", rOk.ToString());
        Assert.Contains("Failure(", rFail.ToString(), StringComparison.Ordinal);
        Assert.Equal("Uninitialized", rUninit.ToString());

        Assert.False(((IResultOutcome)rOk).TryGetRawValue<int>(out _));
        Assert.True(rFail.Ensure(10, static s => s > 0, static _ => Error.Failure("X", "Y")).IsFailure);

        var tryOk = Result.Try(5, static s => { if (s < 0) throw new InvalidOperationException(); }, static (_, _) => Error.Failure("E", "D"));
        var tryFail = Result.Try(-1, static s => { if (s < 0) throw new InvalidOperationException("boom"); }, static (s, _) => Error.Failure($"E.{s}", "D"));
        Assert.True(tryOk.IsSuccess);
        Assert.Equal("E.-1", tryFail.Error.Code);

        var tryTOk = Result.Try(5, static s => s * 2, static (_, _) => Error.Failure("E", "D"));
        var tryTFail = Result.Try(-1, static s => s < 0 ? throw new InvalidOperationException() : s, static (s, _) => Error.Failure($"ET.{s}", "D"));
        Assert.Equal(10, tryTOk.Value);
        Assert.Equal("ET.-1", tryTFail.Error.Code);

        Result<string> rtOk = Result.Success("hello");
        Result<string> rtFail = Result.Failure<string>(biz);
        Result<string> rtUninit = default;

        Assert.Equal("Success(hello)", rtOk.ToString());
        Assert.Contains("Failure(", rtFail.ToString(), StringComparison.Ordinal);
        Assert.Equal("Uninitialized", rtUninit.ToString());

        Result convOk = rtOk;
        Result convFail = rtFail;
        Result convUninit = rtUninit;
        Assert.True(convOk.IsSuccess);
        Assert.True(convFail.IsFailure);
        Assert.True(convUninit.IsUninitialized);

        // Polymorphic TryGetRawValue<object> on Result<string> hits `_value is T typed` branch
        Assert.True(((IResultOutcome)rtOk).TryGetRawValue<object>(out var boxedObj));
        Assert.Equal("hello", boxedObj);

        // Combine IEnumerable<Result> non-ICollection branch with failures
        static IEnumerable<Result> YieldResults()
        {
            yield return Result.Success();
            yield return Result.Failure(Error.Validation("V.1", "Bad 1"));
            yield return Result.Failure(Error.Validation("V.2", "Bad 2"));
        }

        var combined = Result.Combine(YieldResults());
        Assert.True(combined.IsFailure);
        Assert.Equal(2, combined.Error.InnerErrors.Length);

        // Combine array fast-paths + IEnumerable<Result<int>> paths + ErrorBuilder.WithInnerErrors(ImmutableArray)
        IEnumerable<Result> arrAsEnum = new[] { Result.Success(), Result.Success() };
        Assert.True(Result.Combine(arrAsEnum).IsSuccess);

        IEnumerable<Result<int>> arrTypedEnum = new[] { Result.Success(1), Result.Success(2) };
        Assert.Equal(2, Result.Combine(arrTypedEnum).Value.Count);

        static IEnumerable<Result<int>> YieldTypedResults()
        {
            yield return Result.Success(10);
            yield return Result.Success(20);
        }
        Assert.Equal(2, Result.Combine(YieldTypedResults()).Value.Count);

        var eb = Error.Create("EB.Imm", "Builder")
            .WithInnerErrors(System.Collections.Immutable.ImmutableArray<Error>.Empty)
            .WithInnerErrors(System.Collections.Immutable.ImmutableArray.Create(Error.Validation("C.1", "D1")))
            .WithInnerErrors(System.Collections.Immutable.ImmutableArray.Create(Error.Validation("C.2", "D2")))
            .Build();
        Assert.Equal(2, eb.InnerErrors.Length);
    }

    [Fact]
    public async Task ValueTaskExtensions_CoverAsyncSlowPaths_And_CanceledObservationBranches()
    {
        var err = Error.Validation("VT.Err", "Failed");

        static ValueTask<Result> PendingResult(Result r, out TaskCompletionSource<Result> tcs)
        {
            tcs = new TaskCompletionSource<Result>(TaskCreationOptions.RunContinuationsAsynchronously);
            var vt = new ValueTask<Result>(tcs.Task);
            return vt;
        }

        static ValueTask<Result<int>> PendingResultT(out TaskCompletionSource<Result<int>> tcs)
        {
            tcs = new TaskCompletionSource<Result<int>>(TaskCreationOptions.RunContinuationsAsynchronously);
            return new ValueTask<Result<int>>(tcs.Task);
        }

        // Genuinely incomplete ValueTask slow-paths for Bind/Map/MapFailure
        var p1 = PendingResult(Result.Success(), out var tcs1).Bind(static _ => new ValueTask<Result>(Result.Success()));
        tcs1.SetResult(Result.Success());
        Assert.True((await p1).IsSuccess);

        var p2 = PendingResult(Result.Success(), out var tcs2).Bind(static _ => new ValueTask<Result<int>>(Result.Success(7)));
        tcs2.SetResult(Result.Success());
        Assert.Equal(7, (await p2).Value);

        var p2f = PendingResult(Result.Failure(err), out var tcs2f).Bind(static _ => new ValueTask<Result<int>>(Result.Success(7)));
        tcs2f.SetResult(Result.Failure(err));
        Assert.True((await p2f).IsFailure);

        var p3 = PendingResult(Result.Success(), out var tcs3).Map(static _ => new ValueTask<int>(9));
        tcs3.SetResult(Result.Success());
        Assert.Equal(9, (await p3).Value);

        var p3f = PendingResult(Result.Failure(err), out var tcs3f).Map(static _ => new ValueTask<int>(9));
        tcs3f.SetResult(Result.Failure(err));
        Assert.True((await p3f).IsFailure);

        var mf1 = PendingResult(Result.Failure(err), out var tmf1).MapFailure(static e => e.Code, "ok");
        tmf1.SetResult(Result.Failure(err));
        Assert.Equal("VT.Err", await mf1);

        var mf2 = PendingResult(Result.Failure(err), out var tmf2).MapFailure("p", static (s, e) => $"{s}:{e.Code}", "ok");
        tmf2.SetResult(Result.Failure(err));
        Assert.Equal("p:VT.Err", await mf2);

        var mf3 = PendingResultT(out var tmf3).MapFailure(static e => e.Code, "ok");
        tmf3.SetResult(Result.Failure<int>(err));
        Assert.Equal("VT.Err", await mf3);

        var mf4 = PendingResultT(out var tmf4).MapFailure("p", static (s, e) => $"{s}:{e.Code}", "ok");
        tmf4.SetResult(Result.Failure<int>(err));
        Assert.Equal("p:VT.Err", await mf4);

        // Canceled token observation on non-generic ValueTask (via TapOnSuccess async Action->ValueTask) & ValueTask<T>
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        var faultedVt = new ValueTask<Result>(Task.FromException<Result>(new InvalidOperationException("vt fault")));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
            await faultedVt.MapFailure(static e => e.Code, "ok", cts.Token));

        var pendingTcs = new TaskCompletionSource<Result<int>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var pendingVtT = new ValueTask<Result<int>>(pendingTcs.Task);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
            await pendingVtT.MapFailure(static e => e.Code, "ok", cts.Token));
        pendingTcs.SetException(new InvalidOperationException("late vt fault"));

        // Exercise non-generic ThrowIfCancellationRequestedObserving(in ValueTask) when TapOnSuccess delegate returns faulted/completed/pending ValueTask
        using var tapCts1 = new CancellationTokenSource();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
            await new ValueTask<Result>(Result.Success()).TapOnSuccess(() =>
            {
                tapCts1.Cancel();
                return ValueTask.FromException(new InvalidOperationException("tap fault"));
            }, tapCts1.Token));

        using var tapCts2 = new CancellationTokenSource();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
            await new ValueTask<Result>(Result.Success()).TapOnSuccess(() =>
            {
                tapCts2.Cancel();
                return ValueTask.CompletedTask;
            }, tapCts2.Token));

        using var tapCts3 = new CancellationTokenSource();
        var pendingNonGen = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
            await new ValueTask<Result>(Result.Success()).TapOnSuccess(() =>
            {
                tapCts3.Cancel();
                return new ValueTask(pendingNonGen.Task);
            }, tapCts3.Token));
        pendingNonGen.SetException(new InvalidOperationException("late non-generic fault"));
    }
}
