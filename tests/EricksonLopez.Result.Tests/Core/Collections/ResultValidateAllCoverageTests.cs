// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace EricksonLopez.Result.Tests.Core;

public class ResultValidateAllCoverageTests
{
    [Fact]
    public void ValidateAll_Span_WhenContainsUninitialized_ThrowsInvalidOperationException()
    {
        Result uninit = default;
        var result = Assert.Throws<InvalidOperationException>(() => Result.ValidateAll(
            () => Result.Success(),
            () => uninit
        ));

    }

    [Fact]
    public void ValidateAll_WithValue_WhenMultipleFail_ChecksInnerErrors()
    {
        var input = "";
        var result = Result.ValidateAll(input,
            v => v.Length > 0 ? Result.Success() : Error.Validation("Empty", "Empty"),
            v => v.Contains('-') ? Result.Success() : Error.Validation("NoDash", "No dash"));

        Assert.True(result.IsFailure);
        Assert.Equal(WellKnownErrors.CombinedFailuresCode, result.Error.Code);
        Assert.Equal(2, result.Error.InnerErrors.Length);
        Assert.Equal("Empty", result.Error.InnerErrors[0].Code);
        Assert.Equal("NoDash", result.Error.InnerErrors[1].Code);
    }

    [Fact]
    public void ValidateAll_WithValue_WhenContainsUninitialized_ThrowsInvalidOperationException()
    {
        Result uninit = default;
        var result = Assert.Throws<InvalidOperationException>(() => Result.ValidateAll("test",
            v => Result.Success(),
            v => uninit
        ));

    }

    [Fact]
    public async Task ValidateAllAsync_Task_WhenValidatorsNull_ThrowsArgumentNullException()
    {
        IReadOnlyList<Func<CancellationToken, Task<Result>>> validators = null!;
        await Assert.ThrowsAsync<ArgumentNullException>(async () => await Result.ValidateAllAsync(validators));
    }

    [Fact]
    public async Task ValidateAllAsync_Task_WhenCanceled_ThrowsOperationCanceledException()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        await Assert.ThrowsAsync<OperationCanceledException>(async () => await Result.ValidateAllAsync([_ => Task.FromResult(Result.Success())], cts.Token));
    }

    [Fact]
    public async Task ValidateAllAsync_Task_WhenContainsUninitialized_ThrowsInvalidOperationException()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(async () => await Result.ValidateAllAsync([
            _ => Task.FromResult(Result.Success()),
            _ => Task.FromResult(default(Result))
        ]));
    }

    [Fact]
    public async Task ValidateAllAsync_ValueTask_WhenValidatorsNull_ThrowsArgumentNullException()
    {
        IReadOnlyList<Func<CancellationToken, ValueTask<Result>>> validators = null!;
        await Assert.ThrowsAsync<ArgumentNullException>(async () => await Result.ValidateAllAsync(validators));
    }

    [Fact]
    public async Task ValidateAllAsync_ValueTask_WhenCanceled_ThrowsOperationCanceledException()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        await Assert.ThrowsAsync<OperationCanceledException>(async () => await Result.ValidateAllAsync([_ => ValueTask.FromResult(Result.Success())], cts.Token));
    }

    [Fact]
    public async Task ValidateAllAsync_ValueTask_WhenContainsUninitialized_ThrowsInvalidOperationException()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(async () => await Result.ValidateAllAsync([_ => ValueTask.FromResult(Result.Success()), _ => ValueTask.FromResult(default(Result))]));
    }

    [Fact]
    public async Task ValidateAllAsync_Value_Task_WhenValidatorsNull_ThrowsArgumentNullException()
    {
        IReadOnlyList<Func<string, CancellationToken, Task<Result>>> validators = null!;
        await Assert.ThrowsAsync<ArgumentNullException>(async () => await Result.ValidateAllAsync("val", validators));
    }

    [Fact]
    public async Task ValidateAllAsync_Value_Task_WhenCanceled_ThrowsOperationCanceledException()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        await Assert.ThrowsAsync<OperationCanceledException>(async () => await Result.ValidateAllAsync("val", [(_, _) => Task.FromResult(Result.Success())], cts.Token));
    }

    [Fact]
    public async Task ValidateAllAsync_Value_Task_WhenContainsUninitialized_ThrowsInvalidOperationException()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(async () => await Result.ValidateAllAsync("val", [
            (_, _) => Task.FromResult(Result.Success()),
            (_, _) => Task.FromResult(default(Result))
        ]));
    }

    [Fact]
    public async Task ValidateAllAsync_Value_ValueTask_WhenValidatorsNull_ThrowsArgumentNullException()
    {
        IReadOnlyList<Func<string, CancellationToken, ValueTask<Result>>> validators = null!;
        await Assert.ThrowsAsync<ArgumentNullException>(async () => await Result.ValidateAllAsync("val", validators));
    }

    [Fact]
    public async Task ValidateAllAsync_Value_ValueTask_WhenCanceled_ThrowsOperationCanceledException()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        await Assert.ThrowsAsync<OperationCanceledException>(async () => await Result.ValidateAllAsync("val", [(_, _) => ValueTask.FromResult(Result.Success())], cts.Token));
    }

    [Fact]
    public async Task ValidateAllAsync_Value_ValueTask_WhenContainsUninitialized_ThrowsInvalidOperationException()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(async () => await Result.ValidateAllAsync("val", [
            (_, _) => ValueTask.FromResult(Result.Success()),
            (_, _) => ValueTask.FromResult(default(Result))
        ]));
    }

    [Fact]
    public void ValidateAll_MultipleFailures_ReturnsAndClearsArrayPoolBuffer()
    {
        var seeded = System.Buffers.ArrayPool<Error>.Shared.Rent(4);
        System.Buffers.ArrayPool<Error>.Shared.Return(seeded, clearArray: true);

        var result = Result.ValidateAll(
            () => Result.Failure(Error.Validation("V1", "First")),
            () => Result.Failure(Error.Validation("V2", "Second")),
            () => Result.Failure(Error.Validation("V3", "Third")),
            () => Result.Failure(Error.Validation("V4", "Fourth")));

        Assert.True(result.IsFailure);
        Assert.Equal(4, result.Error.InnerErrors.Length);
        Assert.Null(seeded[0]);
        Assert.Null(seeded[1]);

        var reRented = System.Buffers.ArrayPool<Error>.Shared.Rent(4);
        try
        {
            Assert.Same(seeded, reRented);
            Assert.Null(reRented[0]);
        }
        finally
        {
            System.Buffers.ArrayPool<Error>.Shared.Return(reRented, clearArray: true);
        }
    }

    [Fact]
    public async Task ValidateAll_AllOverloads_WhenValidatorElementIsNull_ThrowArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => Result.ValidateAll(() => Result.Success(), null!));
        Assert.Throws<ArgumentNullException>(() => Result.ValidateAll("val", _ => Result.Success(), null!));

        await Assert.ThrowsAsync<ArgumentNullException>(() => Result.ValidateAllAsync(
            new Func<CancellationToken, Task<Result>>[] { _ => Task.FromResult(Result.Success()), null! }));
        await Assert.ThrowsAsync<ArgumentNullException>(() => Result.ValidateAllAsync(
            "val",
            new Func<string, CancellationToken, Task<Result>>[] { (_, _) => Task.FromResult(Result.Success()), null! }));

        await Assert.ThrowsAsync<ArgumentNullException>(async () => await Result.ValidateAllAsync(
            new Func<CancellationToken, ValueTask<Result>>[] { _ => ValueTask.FromResult(Result.Success()), null! }));
        await Assert.ThrowsAsync<ArgumentNullException>(async () => await Result.ValidateAllAsync(
            "val",
            new Func<string, CancellationToken, ValueTask<Result>>[] { (_, _) => ValueTask.FromResult(Result.Success()), null! }));

        await Assert.ThrowsAsync<ArgumentNullException>(() => Result.ValidateAllParallelAsync(
            new Func<CancellationToken, Task<Result>>[] { _ => Task.FromResult(Result.Success()), null! }));
        await Assert.ThrowsAsync<ArgumentNullException>(() => Result.ValidateAllParallelAsync(
            "val",
            new Func<string, CancellationToken, Task<Result>>[] { (_, _) => Task.FromResult(Result.Success()), null! }));

        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Result.ValidateAllParallelAsync(
            Array.Empty<Func<CancellationToken, Task<Result>>>(), cts.Token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Result.ValidateAllParallelAsync(
            "val", Array.Empty<Func<string, CancellationToken, Task<Result>>>(), cts.Token));

        await Assert.ThrowsAsync<InvalidOperationException>(() => Result.ValidateAllParallelAsync(
            "val",
            new Func<string, CancellationToken, Task<Result>>[] { (_, _) => Task.FromResult<Result>(default) }));
    }

    [Fact]
    public async Task ValidateAllParallelAsync_BothOverloads_WhenLaterValidatorThrowsOrReturnsNull_ObservesAlreadyLaunchedFaults()
    {
        var unobserved = new System.Collections.Concurrent.ConcurrentBag<Exception>();
        void Handler(object? sender, UnobservedTaskExceptionEventArgs e)
        {
            if (e.Exception.InnerException?.Message?.StartsWith("ParallelLaunchFault_", StringComparison.Ordinal) == true)
            {
                unobserved.Add(e.Exception);
                e.SetObserved();
            }
        }

        TaskScheduler.UnobservedTaskException += Handler;
        try
        {
            await TriggerAbortedParallelLaunchesAsync();

            for (int i = 0; i < 3; i++)
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
            }

            Assert.Empty(unobserved);
        }
        finally
        {
            TaskScheduler.UnobservedTaskException -= Handler;
        }

        static async Task TriggerAbortedParallelLaunchesAsync()
        {
            var tcs1 = new TaskCompletionSource<Result>();
            await Assert.ThrowsAsync<InvalidOperationException>(() => Result.ValidateAllParallelAsync(
                new Func<CancellationToken, Task<Result>>[]
                {
                    _ => tcs1.Task,
                    _ => Task.FromException<Result>(new InvalidOperationException("ParallelLaunchFault_Sync1")),
                    _ => throw new InvalidOperationException("SyncValidatorThrow1")
                }));
            tcs1.SetException(new InvalidOperationException("ParallelLaunchFault_Late1"));

            var tcs2 = new TaskCompletionSource<Result>();
            await Assert.ThrowsAsync<ArgumentNullException>(() => Result.ValidateAllParallelAsync(
                new Func<CancellationToken, Task<Result>>[]
                {
                    _ => tcs2.Task,
                    _ => null!
                }));
            tcs2.SetException(new InvalidOperationException("ParallelLaunchFault_Late2"));

            var tcs3 = new TaskCompletionSource<Result>();
            await Assert.ThrowsAsync<InvalidOperationException>(() => Result.ValidateAllParallelAsync(
                "payload",
                new Func<string, CancellationToken, Task<Result>>[]
                {
                    (_, _) => tcs3.Task,
                    (_, _) => Task.FromException<Result>(new InvalidOperationException("ParallelLaunchFault_Sync3")),
                    (_, _) => throw new InvalidOperationException("SyncValidatorThrow3")
                }));
            tcs3.SetException(new InvalidOperationException("ParallelLaunchFault_Late3"));

            var tcs4 = new TaskCompletionSource<Result>();
            await Assert.ThrowsAsync<ArgumentNullException>(() => Result.ValidateAllParallelAsync(
                "payload",
                new Func<string, CancellationToken, Task<Result>>[]
                {
                    (_, _) => tcs4.Task,
                    (_, _) => null!
                }));
            tcs4.SetException(new InvalidOperationException("ParallelLaunchFault_Late4"));
        }
    }
}




