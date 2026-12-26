// Copyright © Erickson Lopez. MIT License.
using System;
using System.Threading.Tasks;
using Xunit;

namespace EricksonLopez.Result.Testing.Tests;

public sealed class TestingAsyncSlowPathCoverageTests
{
    private static async Task ExerciseTaskR(Func<Task<Result>, Task> assertion, Result value)
    {
        var tcs = new TaskCompletionSource<Result>(TaskCreationOptions.RunContinuationsAsynchronously);
        var pending = assertion(tcs.Task);
        tcs.SetResult(value);
        await pending;
    }

    private static async Task ExerciseTaskT(Func<Task<Result<int>>, Task> assertion, Result<int> value)
    {
        var tcs = new TaskCompletionSource<Result<int>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var pending = assertion(tcs.Task);
        tcs.SetResult(value);
        await pending;
    }

    private static async Task ExerciseValueTaskR(Func<ValueTask<Result>, Task> assertion, Result value)
    {
        var tcs = new TaskCompletionSource<Result>(TaskCreationOptions.RunContinuationsAsynchronously);
        var pending = assertion(new ValueTask<Result>(tcs.Task));
        tcs.SetResult(value);
        await pending;
    }

    private static async Task ExerciseValueTaskT(Func<ValueTask<Result<int>>, Task> assertion, Result<int> value)
    {
        var tcs = new TaskCompletionSource<Result<int>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var pending = assertion(new ValueTask<Result<int>>(tcs.Task));
        tcs.SetResult(value);
        await pending;
    }

    [Fact]
    public async Task DeterministicIncompleteTaskCompletionSource_CoversAllTaskAndValueTaskAssertionSlowPaths()
    {
        var err = Error.Create("Slow.Err", "Slow description")
            .WithType(ErrorType.Validation)
            .WithSeverity(ErrorSeverity.Warning)
            .WithRetryability(ErrorRetryability.Permanent)
            .WithTraceId("trace-slow")
            .WithCorrelationId("corr-slow")
            .WithMetadata("metaK", "metaV")
            .WithInnerError(Error.Validation("Child.1", "Child"))
            .Build();

        var transientErr = Error.Create("Slow.Transient", "Transient description")
            .WithRetryability(ErrorRetryability.Transient)
            .Build();

        await ExerciseTaskR(static t => t.ShouldBeSuccessAsync(), Result.Success());
        await ExerciseTaskT(static t => t.ShouldBeSuccessAsync(), Result.Success(5));
        await ExerciseValueTaskR(static t => t.ShouldBeSuccessAsync().AsTask(), Result.Success());
        await ExerciseValueTaskT(static t => t.ShouldBeSuccessAsync().AsTask(), Result.Success(5));

        await ExerciseTaskT(static t => t.ShouldHaveValueAsync(5), Result.Success(5));
        await ExerciseValueTaskT(static t => t.ShouldHaveValueAsync(5).AsTask(), Result.Success(5));

        await ExerciseTaskR(static t => t.ShouldBeFailureAsync(), Result.Failure(err));
        await ExerciseTaskT(static t => t.ShouldBeFailureAsync(), Result.Failure<int>(err));
        await ExerciseValueTaskR(static t => t.ShouldBeFailureAsync().AsTask(), Result.Failure(err));
        await ExerciseValueTaskT(static t => t.ShouldBeFailureAsync().AsTask(), Result.Failure<int>(err));

        await ExerciseTaskR(static t => t.ShouldHaveErrorCodeAsync("Slow.Err"), Result.Failure(err));
        await ExerciseTaskT(static t => t.ShouldHaveErrorCodeAsync("Slow.Err"), Result.Failure<int>(err));
        await ExerciseValueTaskR(static t => t.ShouldHaveErrorCodeAsync("Slow.Err").AsTask(), Result.Failure(err));
        await ExerciseValueTaskT(static t => t.ShouldHaveErrorCodeAsync("Slow.Err").AsTask(), Result.Failure<int>(err));

        await ExerciseTaskR(static t => t.ShouldHaveErrorTypeAsync(ErrorType.Validation), Result.Failure(err));
        await ExerciseTaskT(static t => t.ShouldHaveErrorTypeAsync(ErrorType.Validation), Result.Failure<int>(err));
        await ExerciseValueTaskR(static t => t.ShouldHaveErrorTypeAsync(ErrorType.Validation).AsTask(), Result.Failure(err));
        await ExerciseValueTaskT(static t => t.ShouldHaveErrorTypeAsync(ErrorType.Validation).AsTask(), Result.Failure<int>(err));

        await ExerciseTaskR(static t => t.ShouldHaveMetadataAsync("metaK", "metaV"), Result.Failure(err));
        await ExerciseTaskT(static t => t.ShouldHaveMetadataAsync("metaK", "metaV"), Result.Failure<int>(err));
        await ExerciseValueTaskR(static t => t.ShouldHaveMetadataAsync("metaK", "metaV").AsTask(), Result.Failure(err));
        await ExerciseValueTaskT(static t => t.ShouldHaveMetadataAsync("metaK", "metaV").AsTask(), Result.Failure<int>(err));

        await ExerciseTaskR(static t => t.ShouldHaveSeverityAsync(ErrorSeverity.Warning), Result.Failure(err));
        await ExerciseTaskT(static t => t.ShouldHaveSeverityAsync(ErrorSeverity.Warning), Result.Failure<int>(err));
        await ExerciseValueTaskR(static t => t.ShouldHaveSeverityAsync(ErrorSeverity.Warning).AsTask(), Result.Failure(err));
        await ExerciseValueTaskT(static t => t.ShouldHaveSeverityAsync(ErrorSeverity.Warning).AsTask(), Result.Failure<int>(err));

        await ExerciseTaskR(static t => t.ShouldBeRetryableAsync(), Result.Failure(transientErr));
        await ExerciseTaskT(static t => t.ShouldBeRetryableAsync(), Result.Failure<int>(transientErr));
        await ExerciseValueTaskR(static t => t.ShouldBeRetryableAsync().AsTask(), Result.Failure(transientErr));
        await ExerciseValueTaskT(static t => t.ShouldBeRetryableAsync().AsTask(), Result.Failure<int>(transientErr));

        await ExerciseTaskR(static t => t.ShouldBePermanentAsync(), Result.Failure(err));
        await ExerciseTaskT(static t => t.ShouldBePermanentAsync(), Result.Failure<int>(err));
        await ExerciseValueTaskR(static t => t.ShouldBePermanentAsync().AsTask(), Result.Failure(err));
        await ExerciseValueTaskT(static t => t.ShouldBePermanentAsync().AsTask(), Result.Failure<int>(err));

        await ExerciseTaskR(static t => t.ShouldContainInnerErrorAsync("Child.1"), Result.Failure(err));
        await ExerciseTaskT(static t => t.ShouldContainInnerErrorAsync("Child.1"), Result.Failure<int>(err));
        await ExerciseValueTaskR(static t => t.ShouldContainInnerErrorAsync("Child.1").AsTask(), Result.Failure(err));
        await ExerciseValueTaskT(static t => t.ShouldContainInnerErrorAsync("Child.1").AsTask(), Result.Failure<int>(err));

        await ExerciseTaskR(static t => t.ShouldHaveInnerErrorsAsync(1), Result.Failure(err));
        await ExerciseTaskT(static t => t.ShouldHaveInnerErrorsAsync(1), Result.Failure<int>(err));
        await ExerciseValueTaskR(static t => t.ShouldHaveInnerErrorsAsync(1).AsTask(), Result.Failure(err));
        await ExerciseValueTaskT(static t => t.ShouldHaveInnerErrorsAsync(1).AsTask(), Result.Failure<int>(err));

        await ExerciseTaskR(static t => t.ShouldHaveDescriptionAsync("Slow description"), Result.Failure(err));
        await ExerciseTaskT(static t => t.ShouldHaveDescriptionAsync("Slow description"), Result.Failure<int>(err));
        await ExerciseValueTaskR(static t => t.ShouldHaveDescriptionAsync("Slow description").AsTask(), Result.Failure(err));
        await ExerciseValueTaskT(static t => t.ShouldHaveDescriptionAsync("Slow description").AsTask(), Result.Failure<int>(err));

        await ExerciseTaskR(static t => t.ShouldHaveTraceIdAsync("trace-slow"), Result.Failure(err));
        await ExerciseTaskT(static t => t.ShouldHaveTraceIdAsync("trace-slow"), Result.Failure<int>(err));
        await ExerciseValueTaskR(static t => t.ShouldHaveTraceIdAsync("trace-slow").AsTask(), Result.Failure(err));
        await ExerciseValueTaskT(static t => t.ShouldHaveTraceIdAsync("trace-slow").AsTask(), Result.Failure<int>(err));

        await ExerciseTaskR(static t => t.ShouldHaveCorrelationIdAsync("corr-slow"), Result.Failure(err));
        await ExerciseTaskT(static t => t.ShouldHaveCorrelationIdAsync("corr-slow"), Result.Failure<int>(err));
        await ExerciseValueTaskR(static t => t.ShouldHaveCorrelationIdAsync("corr-slow").AsTask(), Result.Failure(err));
        await ExerciseValueTaskT(static t => t.ShouldHaveCorrelationIdAsync("corr-slow").AsTask(), Result.Failure<int>(err));

        var combinedR = Result.Combine(Result.Failure(Error.Validation("E1", "D1")), Result.Failure(Error.Validation("E2", "D2")));
        var combinedT = Result.Failure<int>(combinedR.Error);
        await ExerciseTaskR(static t => t.ShouldBeCombinedFailureAsync(2), combinedR);
        await ExerciseTaskT(static t => t.ShouldBeCombinedFailureAsync(2), combinedT);
        await ExerciseValueTaskR(static t => t.ShouldBeCombinedFailureAsync(2).AsTask(), combinedR);

        var nullMetaErr = Error.Create("Null.Meta", "Null meta").WithMetadata("nil", null!).Build();
        Assert.Equal("Null meta", nullMetaErr.Message);
        Result.Failure(nullMetaErr).ShouldHaveMetadataValue<string?>("nil", null);
        Result.Failure<int>(nullMetaErr).ShouldHaveMetadataValue<int, string?>("nil", null);
    }
}
