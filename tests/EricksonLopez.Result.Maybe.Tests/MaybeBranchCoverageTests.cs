// Copyright © Erickson Lopez. MIT License.
using System;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using Xunit;

namespace EricksonLopez.Result.Maybe.Tests;

public sealed class MaybeBranchCoverageTests
{
    [Fact]
    public void Maybe_From_And_Some_HandleNullAndPresentPayloads()
    {
        var fromNull = Maybe<string?>.From(null);
        fromNull.HasValue.Should().BeFalse();
        fromNull.HasNoValue.Should().BeTrue();
        fromNull.GetHashCode().Should().Be(0);
        fromNull.ToString().Should().Be("None");

        var someNull = Maybe<string?>.Some(null);
        someNull.HasValue.Should().BeTrue();
        someNull.Value.Should().BeNull();
        someNull.GetHashCode().Should().NotBe(0);
        someNull.Equals(Maybe<string?>.Some(null)).Should().BeTrue();
        someNull.Equals((object)Maybe<string?>.Some(null)).Should().BeTrue();
        someNull.Equals((object)"not-maybe").Should().BeFalse();
        (someNull == fromNull).Should().BeFalse();
        (someNull != fromNull).Should().BeTrue();
    }

    [Fact]
    public void Maybe_StateOverloads_And_MapOptional_CoverPresentAndNoneBranches()
    {
        var some = Maybe<int>.Some(10);
        var none = Maybe<int>.None;

        some.GetValueOrFallback(5, static s => s * 3).Should().Be(10);
        none.GetValueOrFallback(5, static s => s * 3).Should().Be(15);

        some.Map(3, static (s, v) => s + v).Value.Should().Be(13);
        none.Map(3, static (s, v) => s + v).HasNoValue.Should().BeTrue();

        some.MapOptional(static v => v > 5 ? "ok" : null).Value.Should().Be("ok");
        some.MapOptional(static v => v > 50 ? "ok" : (string?)null).HasNoValue.Should().BeTrue();
        none.MapOptional(static _ => "ok").HasNoValue.Should().BeTrue();

        some.MapOptional(5, static (s, v) => v > s ? "ok" : null).Value.Should().Be("ok");
        some.MapOptional(50, static (s, v) => v > s ? "ok" : (string?)null).HasNoValue.Should().BeTrue();
        none.MapOptional(5, static (_, _) => "ok").HasNoValue.Should().BeTrue();

        some.Bind(2, static (s, v) => Maybe<int>.Some(s * v)).Value.Should().Be(20);
        none.Bind(2, static (s, v) => Maybe<int>.Some(s * v)).HasNoValue.Should().BeTrue();

        some.Match(7, static (s, v) => s + v, static s => -s).Should().Be(17);
        none.Match(7, static (s, v) => s + v, static s => -s).Should().Be(-7);

        some.Ensure(5, static (s, v) => v > s).HasValue.Should().BeTrue();
        some.Ensure(20, static (s, v) => v > s).HasNoValue.Should().BeTrue();
        none.Ensure(5, static (s, v) => v > s).HasNoValue.Should().BeTrue();

        some.ToResult("Missing.Item", static code => Error.NotFound(code, "Missing")).IsSuccess.Should().BeTrue();
        none.ToResult("Missing.Item", static code => Error.NotFound(code, "Missing")).Error.Code.Should().Be("Missing.Item");
    }

    [Fact]
    public async Task MaybeExtensions_UninitializedResult_And_AsyncCancellationBranches()
    {
        Result<int> uninit = default;
        var act = () => uninit.ToMaybe();
        act.Should().Throw<InvalidOperationException>();

        Result.Success<string?>(null).ToMaybe().HasValue.Should().BeTrue();
        Result.Failure<string?>(Error.Validation("E", "D")).ToMaybe().HasNoValue.Should().BeTrue();

        var mappedState = await Task.FromResult(Maybe<int>.Some(4)).Map(6, static (s, v) => s + v);
        mappedState.Value.Should().Be(10);

        using var canceledCts = new CancellationTokenSource();
        await canceledCts.CancelAsync();

        var faultedTask = Task.FromException<Maybe<int>>(new InvalidOperationException("faulted"));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            faultedTask.Map(static x => x + 1, canceledCts.Token));

        var pendingTcs = new TaskCompletionSource<Maybe<int>>(TaskCreationOptions.RunContinuationsAsynchronously);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            pendingTcs.Task.ToResult(Error.NotFound("N", "D"), canceledCts.Token));
        pendingTcs.SetException(new InvalidOperationException("late fault"));

        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            Task.FromResult(Maybe<int>.Some(1)).Bind<int, int>(static _ => null!));

        // ValueTask fast-path and genuinely incomplete TaskCompletionSource slow-path
        var vtFast = await new ValueTask<Maybe<int>>(Maybe<int>.Some(3)).Map(static x => x * 2);
        vtFast.Value.Should().Be(6);

        var tcsMap = new TaskCompletionSource<Maybe<int>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var vtSlowMap = new ValueTask<Maybe<int>>(tcsMap.Task).Map(static x => x * 2);
        tcsMap.SetResult(Maybe<int>.Some(3));
        (await vtSlowMap).Value.Should().Be(6);

        var vtResFast = await new ValueTask<Maybe<int>>(Maybe<int>.None).ToResult(Error.NotFound("NF", "Missing"));
        vtResFast.IsFailure.Should().BeTrue();

        var tcsRes = new TaskCompletionSource<Maybe<int>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var vtSlowRes = new ValueTask<Maybe<int>>(tcsRes.Task).ToResult(Error.NotFound("NF", "Missing"));
        tcsRes.SetResult(Maybe<int>.Some(9));
        (await vtSlowRes).Value.Should().Be(9);
    }

    [Fact]
    public async Task Maybe_And_MaybeExtensions_NullGuards_HashCode_And_ValueTaskCancellation_ThrowExpectedExceptions()
    {
        var someStr = Maybe<string>.Some("abc");
        var otherStr = Maybe<string>.Some("xyz");
        someStr.GetHashCode().Should().NotBe(otherStr.GetHashCode());
        someStr.GetHashCode().Should().NotBe(HashCode.Combine(true, 0));

        var someInt = Maybe<int>.Some(1);
        Assert.Throws<ArgumentNullException>("fallback", () => someInt.GetValueOrFallback(1, (Func<int, int>)null!));
        Assert.Throws<ArgumentNullException>("mapper", () => someInt.MapOptional((Func<int, string?>)null!));
        Assert.Throws<ArgumentNullException>("mapper", () => someInt.MapOptional(1, (Func<int, int, string?>)null!));
        Assert.Throws<ArgumentNullException>("bind", () => someInt.Bind(1, (Func<int, int, Maybe<int>>)null!));
        Assert.Throws<ArgumentNullException>("onValue", () => someInt.Match(1, (Func<int, int, int>)null!, static s => s));
        Assert.Throws<ArgumentNullException>("onNone", () => someInt.Match(1, static (s, v) => s + v, (Func<int, int>)null!));
        Assert.Throws<ArgumentNullException>("predicate", () => someInt.Ensure(1, (Func<int, int, bool>)null!));
        Assert.Throws<ArgumentNullException>("errorFactory", () => someInt.ToResult(1, (Func<int, Error>)null!));

        var uninit = default(Result<int>);
        var exUninit = Assert.Throws<InvalidOperationException>(() => uninit.ToMaybe());
        exUninit.Message.Should().Contain("uninitialized");

        Task<Maybe<int>> nullTask = null!;
        await Assert.ThrowsAsync<ArgumentNullException>("maybeTask", () => nullTask.Map(static x => x));
        await Assert.ThrowsAsync<ArgumentNullException>("maybeTask", () => nullTask.Map(1, static (s, x) => s + x));
        await Assert.ThrowsAsync<ArgumentNullException>("maybeTask", () => nullTask.Bind(static x => Task.FromResult(Maybe<int>.Some(x))));
        await Assert.ThrowsAsync<ArgumentNullException>("maybeTask", () => nullTask.ToResult(Error.Failure("E", "D")));

        var neverCompletes = new TaskCompletionSource<Maybe<int>>(TaskCreationOptions.RunContinuationsAsynchronously).Task;
        await Assert.ThrowsAsync<ArgumentNullException>("mapper", () => neverCompletes.Map((Func<int, int>)null!));
        await Assert.ThrowsAsync<ArgumentNullException>("mapper", () => neverCompletes.Map(1, (Func<int, int, int>)null!));
        await Assert.ThrowsAsync<ArgumentNullException>("bind", () => neverCompletes.Bind((Func<int, Task<Maybe<int>>>)null!));
        await Assert.ThrowsAsync<ArgumentNullException>("notFoundError", () => neverCompletes.ToResult((Error)null!));

        await Assert.ThrowsAsync<ArgumentNullException>("mapper", async () => await new ValueTask<Maybe<int>>(neverCompletes).Map((Func<int, int>)null!));
        await Assert.ThrowsAsync<ArgumentNullException>("notFoundError", async () => await new ValueTask<Maybe<int>>(neverCompletes).ToResult((Error)null!));

        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        var faultedForState = Task.FromException<Maybe<int>>(new InvalidOperationException("faulted"));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => faultedForState.Map(1, static (s, x) => s + x, cts.Token));

        var okTask = Task.FromResult(someInt);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => okTask.Map(static x => x, cts.Token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => okTask.Map(1, static (s, x) => s + x, cts.Token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => okTask.Bind(static x => Task.FromResult(Maybe<int>.Some(x)), cts.Token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => okTask.ToResult(Error.Failure("E", "D"), cts.Token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await new ValueTask<Maybe<int>>(someInt).Map(static x => x, cts.Token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await new ValueTask<Maybe<int>>(someInt).ToResult(Error.Failure("E", "D"), cts.Token));

        // Post-await cancellation when token transitions from uncanceled to canceled while awaiting
        foreach (var op in new Func<CancellationToken, Task>[]
        {
            async ct =>
            {
                var p = new TaskCompletionSource<Maybe<int>>(TaskCreationOptions.RunContinuationsAsynchronously);
                using var c = new CancellationTokenSource();
                var t = p.Task.Map(static x => x + 1, c.Token);
                await c.CancelAsync();
                p.SetResult(someInt);
                await t;
            },
            async ct =>
            {
                var p = new TaskCompletionSource<Maybe<int>>(TaskCreationOptions.RunContinuationsAsynchronously);
                using var c = new CancellationTokenSource();
                var t = p.Task.Map(2, static (s, x) => s + x, c.Token);
                await c.CancelAsync();
                p.SetResult(someInt);
                await t;
            },
            async ct =>
            {
                var p = new TaskCompletionSource<Maybe<int>>(TaskCreationOptions.RunContinuationsAsynchronously);
                using var c = new CancellationTokenSource();
                var t = p.Task.Bind(static x => Task.FromResult(Maybe<int>.Some(x)), c.Token);
                await c.CancelAsync();
                p.SetResult(someInt);
                await t;
            },
            async ct =>
            {
                var p = new TaskCompletionSource<Maybe<int>>(TaskCreationOptions.RunContinuationsAsynchronously);
                using var c = new CancellationTokenSource();
                var t = p.Task.ToResult(Error.Failure("E", "D"), c.Token);
                await c.CancelAsync();
                p.SetResult(someInt);
                await t;
            }
        })
        {
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => op(CancellationToken.None));
        }

        var pendingBind = new TaskCompletionSource<Maybe<int>>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var bindCts = new CancellationTokenSource();
        var pendingTask = Task.FromResult(someInt).Bind(_ => pendingBind.Task, bindCts.Token);
        await bindCts.CancelAsync();
        pendingBind.SetResult(someInt);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pendingTask);

        var tcsSlowCancel1 = new TaskCompletionSource<Maybe<int>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var vtSlowCancel1 = new ValueTask<Maybe<int>>(tcsSlowCancel1.Task).Map(static x => x, cts.Token);
        tcsSlowCancel1.SetResult(someInt);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await vtSlowCancel1);

        var tcsSlowCancel2 = new TaskCompletionSource<Maybe<int>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var vtSlowCancel2 = new ValueTask<Maybe<int>>(tcsSlowCancel2.Task).ToResult(Error.Failure("E", "D"), cts.Token);
        tcsSlowCancel2.SetResult(someInt);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await vtSlowCancel2);
    }
}
