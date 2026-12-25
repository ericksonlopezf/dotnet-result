// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using EricksonLopez.Result;
using EricksonLopez.Result.Testing;
using Xunit;

namespace EricksonLopez.Result.Tests.Monad;

public class ResultAssertionExceptionTests
{
    [Fact]
    public void ShouldBeSuccess_WhenFailure_Throws()
    {
        var result = Result.Failure(Error.Failure("X", "X"));
        Action act = () => result.ShouldBeSuccess();
        act.Should().Throw<Exception>();

        var resultT = Result.Failure<int>(Error.Failure("X", "X"));
        Action actT = () => resultT.ShouldBeSuccess();
        actT.Should().Throw<Exception>();
    }

    [Fact]
    public void ShouldBeFailure_WhenSuccess_Throws()
    {
        var result = Result.Success();
        Action act = () => result.ShouldBeFailure();
        act.Should().Throw<Exception>();

        var resultT = Result.Success(42);
        Action actT = () => resultT.ShouldBeFailure();
        actT.Should().Throw<Exception>();
    }

    [Fact]
    public void ShouldHaveErrorCode_WhenSuccess_Throws()
    {
        var result = Result.Success();
        Action act = () => result.ShouldHaveErrorCode("X");
        act.Should().Throw<Exception>();

        var resultT = Result.Success(42);
        Action actT = () => resultT.ShouldHaveErrorCode("X");
        actT.Should().Throw<Exception>();
    }

    [Fact]
    public void ShouldHaveErrorCode_WrongCode_Throws()
    {
        var result = Result.Failure(Error.Failure("Y", "Y"));
        Action act = () => result.ShouldHaveErrorCode("X");
        act.Should().Throw<Exception>();

        var resultT = Result.Failure<int>(Error.Failure("Y", "Y"));
        Action actT = () => resultT.ShouldHaveErrorCode("X");
        actT.Should().Throw<Exception>();
    }

    [Fact]
    public void ShouldHaveErrorType_WhenSuccess_Throws()
    {
        var result = Result.Success();
        Action act = () => result.ShouldHaveErrorType(ErrorType.Validation);
        act.Should().Throw<Exception>();

        var resultT = Result.Success(42);
        Action actT = () => resultT.ShouldHaveErrorType(ErrorType.Validation);
        actT.Should().Throw<Exception>();
    }

    [Fact]
    public void ShouldHaveErrorType_WrongType_Throws()
    {
        var result = Result.Failure(Error.Failure("X", "X"));
        Action act = () => result.ShouldHaveErrorType(ErrorType.Validation);
        act.Should().Throw<Exception>();

        var resultT = Result.Failure<int>(Error.Failure("X", "X"));
        Action actT = () => resultT.ShouldHaveErrorType(ErrorType.Validation);
        actT.Should().Throw<Exception>();
    }

    [Fact]
    public void ShouldHaveValue_WhenFailure_Throws()
    {
        var result = Result.Failure<int>(Error.Failure("X", "X"));
        Action act = () => result.ShouldHaveValue(42);
        act.Should().Throw<Exception>();
    }

    [Fact]
    public void ShouldHaveValue_WrongValue_Throws()
    {
        var result = Result.Success(10);
        Action act = () => result.ShouldHaveValue(42);
        act.Should().Throw<Exception>();
    }

    [Fact]
    public void ShouldHaveValue_Predicate_Throws()
    {
        var result = Result.Success(10);
        Action act = () => result.ShouldHaveValue(x => x == 42);
        act.Should().Throw<Exception>();
    }

    [Fact]
    public void ShouldHaveSeverity_WhenSuccess_Throws()
    {
        var result = Result.Success();
        Action act = () => result.ShouldHaveSeverity(ErrorSeverity.Critical);
        act.Should().Throw<Exception>();

        var resultT = Result.Success(42);
        Action actT = () => resultT.ShouldHaveSeverity(ErrorSeverity.Critical);
        actT.Should().Throw<Exception>();
    }

    [Fact]
    public void ShouldHaveSeverity_WrongSeverity_Throws()
    {
        var result = Result.Failure(Error.Failure("X", "X"));
        Action act = () => result.ShouldHaveSeverity(ErrorSeverity.Critical);
        act.Should().Throw<Exception>();

        var resultT = Result.Failure<int>(Error.Failure("X", "X"));
        Action actT = () => resultT.ShouldHaveSeverity(ErrorSeverity.Critical);
        actT.Should().Throw<Exception>();
    }

    [Fact]
    public void ShouldHaveInnerErrors_WhenSuccess_Throws()
    {
        var result = Result.Success();
        Action act = () => result.ShouldHaveInnerErrors(1);
        act.Should().Throw<Exception>();

        var resultT = Result.Success(42);
        Action actT = () => resultT.ShouldHaveInnerErrors(1);
        actT.Should().Throw<Exception>();
    }

    [Fact]
    public void ShouldHaveInnerErrors_WrongInnerError_Throws()
    {
        var result = Result.Failure(Error.Create("X", "X").WithInnerError(Error.Failure("Z", "Z")).Build());
        Action act = () => result.ShouldHaveInnerErrors(2);
        act.Should().Throw<Exception>();
    }

    [Fact]
    public void ShouldHaveInnerErrors_WrongCount_Throws()
    {
        var result = Result.Failure(Error.Failure("X", "X"));
        Action act = () => result.ShouldHaveInnerErrors(1);
        act.Should().Throw<Exception>();

        var resultT = Result.Failure<int>(Error.Failure("X", "X"));
        Action actT = () => resultT.ShouldHaveInnerErrors(1);
        actT.Should().Throw<Exception>();
    }

    [Fact]
    public void ShouldHaveMetadata_WhenSuccess_Throws()
    {
        var result = Result.Success();
        Action act = () => result.ShouldHaveMetadata("key", "val");
        act.Should().Throw<Exception>();

        var resultT = Result.Success(42);
        Action actT = () => resultT.ShouldHaveMetadata("key", "val");
        actT.Should().Throw<Exception>();
    }

    [Fact]
    public void ShouldHaveMetadata_WrongValue_Throws()
    {
        var result = Result.Failure(Error.Failure("X", "X").WithMetadata("key", "wrong"));
        Action act = () => result.ShouldHaveMetadata("key", "val");
        act.Should().Throw<Exception>();

        var resultT = Result.Failure<int>(Error.Failure("X", "X").WithMetadata("key", "wrong"));
        Action actT = () => resultT.ShouldHaveMetadata("key", "val");
        actT.Should().Throw<Exception>();
    }

    [Fact]
    public void ShouldHaveMetadataValue_WhenSuccess_Throws()
    {
        var result = Result.Success();
        Action act = () => result.ShouldHaveMetadataValue("key", 1);
        act.Should().Throw<Exception>();

        var resultT = Result.Success(42);
        Action actT = () => resultT.ShouldHaveMetadataValue("key", 1);
        actT.Should().Throw<Exception>();
    }

    [Fact]
    public void ShouldHaveMetadataValue_WrongValue_Throws()
    {
        var result = Result.Failure(Error.Failure("X", "X").WithMetadata("key", 2));
        Action act = () => result.ShouldHaveMetadataValue("key", 1);
        act.Should().Throw<Exception>();

        var resultT = Result.Failure<int>(Error.Failure("X", "X").WithMetadata("key", 2));
        Action actT = () => resultT.ShouldHaveMetadataValue("key", 1);
        actT.Should().Throw<Exception>();
    }

    [Fact]
    public void ShouldHaveErrorMatching_Throws()
    {
        var result = Result.Success();
        Action act = () => result.ShouldHaveErrorMatching(e => e.Code == "X");
        act.Should().Throw<Exception>();

        var result2 = Result.Failure(Error.Failure("Y", "Y"));
        Action act2 = () => result2.ShouldHaveErrorMatching(e => e.Code == "X");
        act2.Should().Throw<Exception>();
    }

    [Fact]
    public void ShouldBeCombinedFailure_Throws()
    {
        var result = Result.Success();
        Action act = () => result.ShouldBeCombinedFailure(1);
        act.Should().Throw<Exception>();

        var result2 = Result.Failure(Error.Failure("Y", "Y"));
        Action act2 = () => result2.ShouldBeCombinedFailure(2);
        act2.Should().Throw<Exception>();
    }

    [Fact]
    public async Task ResultAssertions_AllMethods_PassOnMatchAndThrowResultAssertionExceptionOnMismatch()
    {
        var inner1 = Error.Failure("Inner.1", "Inner one");
        var inner2 = Error.Failure("Inner.2", "Inner two");
        var richError = Error.Create("Root.Code", "Root description")
            .WithType(ErrorType.Validation)
            .WithSeverity(ErrorSeverity.Critical)
            .WithRetryability(ErrorRetryability.Transient)
            .WithTraceId("trace-1")
            .WithCorrelationId("corr-1")
            .WithMetadata("key", 42)
            .WithInnerError(inner1)
            .Build();
        var combinedError = Error.Create(WellKnownErrors.CombinedFailuresCode, "Combined")
            .WithInnerError(inner1)
            .WithInnerError(inner2)
            .Build();
        var plainError = Error.Failure("Plain.Code", "Plain description")
            .WithRetryability(ErrorRetryability.Permanent);

        var ok = Result.Success();
        var okT = Result.Success(1);
        var fail = Result.Failure(richError);
        var failT = Result.Failure<int>(richError);
        var failCombined = Result.Failure(combinedError);
        var failCombinedT = Result.Failure<int>(combinedError);
        var failPlain = Result.Failure(plainError);
        var failPlainT = Result.Failure<int>(plainError);
        Result uninit = default;
        Result<int> uninitT = default;

        // Matching state succeeds without throwing
        ok.ShouldBeSuccess();
        okT.ShouldBeSuccess().Should().Be(1);
        okT.ShouldHaveValue(1);
        okT.ShouldHaveValue(v => v == 1);
        fail.ShouldBeFailure().Should().Be(richError);
        failT.ShouldBeFailure().Should().Be(richError);
        fail.ShouldHaveErrorCode("Root.Code");
        failT.ShouldHaveErrorCode("Root.Code");
        fail.ShouldHaveErrorType(ErrorType.Validation);
        failT.ShouldHaveErrorType(ErrorType.Validation);
        fail.ShouldHaveSeverity(ErrorSeverity.Critical);
        failT.ShouldHaveSeverity(ErrorSeverity.Critical);
        fail.ShouldHaveMetadata("key", 42);
        failT.ShouldHaveMetadata("key", 42);
        fail.ShouldHaveMetadataValue("key", 42);
        failT.ShouldHaveMetadataValue("key", 42);
        fail.ShouldHaveMetadataKey("key");
        failT.ShouldHaveMetadataKey("key");
        failPlain.ShouldNotHaveMetadata("key");
        failPlainT.ShouldNotHaveMetadata("key");
        fail.ShouldHaveErrorMatching(e => e.Code == "Root.Code");
        failT.ShouldHaveErrorMatching(e => e.Code == "Root.Code");
        fail.ShouldHaveErrorCount(1);
        failT.ShouldHaveErrorCount(1);
        fail.ShouldHaveInnerErrors(1);
        failT.ShouldHaveInnerErrors(1);
        fail.ShouldHaveInnerErrorCount(1);
        failT.ShouldHaveInnerErrorCount(1);
        fail.ShouldHaveInnerErrorsMatching(errs => errs.Length == 1);
        failT.ShouldHaveInnerErrorsMatching(errs => errs.Length == 1);
        fail.ShouldContainInnerError("Inner.1");
        failT.ShouldContainInnerError("Inner.1");
        failPlain.ShouldNotHaveInnerErrors();
        failPlainT.ShouldNotHaveInnerErrors();
        failPlain.ShouldHaveNoInnerErrors();
        failPlainT.ShouldHaveNoInnerErrors();
        failCombined.ShouldBeCombinedFailure(2);
        failCombinedT.ShouldBeCombinedFailure(2);
        fail.ShouldStrictlyEqual(richError);
        failT.ShouldStrictlyEqual(richError);
        fail.ShouldBeRetryable();
        failT.ShouldBeRetryable();
        failPlain.ShouldBePermanent();
        failPlainT.ShouldBePermanent();
        fail.ShouldHaveTraceId("trace-1");
        failT.ShouldHaveTraceId("trace-1");
        fail.ShouldHaveCorrelationId("corr-1");
        failT.ShouldHaveCorrelationId("corr-1");
        fail.ShouldHaveDescription("Root description");
        failT.ShouldHaveDescription("Root description");
        uninit.ShouldBeUninitialized();
        uninitT.ShouldBeUninitialized();
        ok.ShouldSatisfy(r => r.IsSuccess.Should().BeTrue());
        okT.ShouldSatisfy(v => v.Should().Be(1));
        fail.ShouldSatisfyError(e => e.Code.Should().Be("Root.Code"));
        failT.ShouldSatisfyError(e => e.Code.Should().Be("Root.Code"));

        // Async matching state succeeds
        await Task.FromResult(ok).ShouldBeSuccessAsync();
        await Task.FromResult(okT).ShouldBeSuccessAsync();
        await new ValueTask<Result>(ok).ShouldBeSuccessAsync();
        await new ValueTask<Result<int>>(okT).ShouldBeSuccessAsync();
        await Task.FromResult(okT).ShouldHaveValueAsync(1);
        await new ValueTask<Result<int>>(okT).ShouldHaveValueAsync(1);
        await Task.FromResult(fail).ShouldBeFailureAsync();
        await Task.FromResult(failT).ShouldBeFailureAsync();
        await new ValueTask<Result>(fail).ShouldBeFailureAsync();
        await new ValueTask<Result<int>>(failT).ShouldBeFailureAsync();
        await Task.FromResult(fail).ShouldHaveErrorCodeAsync("Root.Code");
        await Task.FromResult(failT).ShouldHaveErrorCodeAsync("Root.Code");
        await new ValueTask<Result>(fail).ShouldHaveErrorCodeAsync("Root.Code");
        await new ValueTask<Result<int>>(failT).ShouldHaveErrorCodeAsync("Root.Code");
        await Task.FromResult(fail).ShouldHaveErrorTypeAsync(ErrorType.Validation);
        await Task.FromResult(failT).ShouldHaveErrorTypeAsync(ErrorType.Validation);
        await new ValueTask<Result>(fail).ShouldHaveErrorTypeAsync(ErrorType.Validation);
        await new ValueTask<Result<int>>(failT).ShouldHaveErrorTypeAsync(ErrorType.Validation);
        await Task.FromResult(fail).ShouldHaveSeverityAsync(ErrorSeverity.Critical);
        await Task.FromResult(failT).ShouldHaveSeverityAsync(ErrorSeverity.Critical);
        await new ValueTask<Result>(fail).ShouldHaveSeverityAsync(ErrorSeverity.Critical);
        await new ValueTask<Result<int>>(failT).ShouldHaveSeverityAsync(ErrorSeverity.Critical);
        await Task.FromResult(fail).ShouldHaveMetadataAsync("key", 42);
        await Task.FromResult(failT).ShouldHaveMetadataAsync("key", 42);
        await new ValueTask<Result>(fail).ShouldHaveMetadataAsync("key", 42);
        await new ValueTask<Result<int>>(failT).ShouldHaveMetadataAsync("key", 42);
        await Task.FromResult(fail).ShouldHaveErrorMatchingAsync(e => e.Code == "Root.Code");
        await Task.FromResult(failT).ShouldHaveErrorMatchingAsync(e => e.Code == "Root.Code");
        await new ValueTask<Result>(fail).ShouldHaveErrorMatchingAsync(e => e.Code == "Root.Code");
        await new ValueTask<Result<int>>(failT).ShouldHaveErrorMatchingAsync(e => e.Code == "Root.Code");
        await Task.FromResult(failCombined).ShouldBeCombinedFailureAsync(2);
        await Task.FromResult(failCombinedT).ShouldBeCombinedFailureAsync(2);
        await new ValueTask<Result>(failCombined).ShouldBeCombinedFailureAsync(2);
        await new ValueTask<Result<int>>(failCombinedT).ShouldBeCombinedFailureAsync(2);
        await Task.FromResult(fail).ShouldHaveInnerErrorsAsync(1);
        await Task.FromResult(failT).ShouldHaveInnerErrorsAsync(1);
        await new ValueTask<Result>(fail).ShouldHaveInnerErrorsAsync(1);
        await new ValueTask<Result<int>>(failT).ShouldHaveInnerErrorsAsync(1);
        await Task.FromResult(fail).ShouldHaveInnerErrorCountAsync(1);
        await Task.FromResult(failT).ShouldHaveInnerErrorCountAsync(1);
        await new ValueTask<Result>(fail).ShouldHaveInnerErrorCountAsync(1);
        await new ValueTask<Result<int>>(failT).ShouldHaveInnerErrorCountAsync(1);
        await Task.FromResult(failPlain).ShouldNotHaveInnerErrorsAsync();
        await Task.FromResult(failPlainT).ShouldNotHaveInnerErrorsAsync();
        await new ValueTask<Result>(failPlain).ShouldNotHaveInnerErrorsAsync();
        await new ValueTask<Result<int>>(failPlainT).ShouldNotHaveInnerErrorsAsync();
        await Task.FromResult(fail).ShouldContainInnerErrorAsync("Inner.1");
        await Task.FromResult(failT).ShouldContainInnerErrorAsync("Inner.1");
        await new ValueTask<Result>(fail).ShouldContainInnerErrorAsync("Inner.1");
        await new ValueTask<Result<int>>(failT).ShouldContainInnerErrorAsync("Inner.1");
        await Task.FromResult(fail).ShouldBeRetryableAsync();
        await Task.FromResult(failT).ShouldBeRetryableAsync();
        await new ValueTask<Result>(fail).ShouldBeRetryableAsync();
        await new ValueTask<Result<int>>(failT).ShouldBeRetryableAsync();
        await Task.FromResult(failPlain).ShouldBePermanentAsync();
        await Task.FromResult(failPlainT).ShouldBePermanentAsync();
        await new ValueTask<Result>(failPlain).ShouldBePermanentAsync();
        await new ValueTask<Result<int>>(failPlainT).ShouldBePermanentAsync();
        await Task.FromResult(fail).ShouldHaveTraceIdAsync("trace-1");
        await Task.FromResult(failT).ShouldHaveTraceIdAsync("trace-1");
        await new ValueTask<Result>(fail).ShouldHaveTraceIdAsync("trace-1");
        await new ValueTask<Result<int>>(failT).ShouldHaveTraceIdAsync("trace-1");
        await Task.FromResult(fail).ShouldHaveCorrelationIdAsync("corr-1");
        await Task.FromResult(failT).ShouldHaveCorrelationIdAsync("corr-1");
        await new ValueTask<Result>(fail).ShouldHaveCorrelationIdAsync("corr-1");
        await new ValueTask<Result<int>>(failT).ShouldHaveCorrelationIdAsync("corr-1");
        await Task.FromResult(fail).ShouldHaveDescriptionAsync("Root description");
        await Task.FromResult(failT).ShouldHaveDescriptionAsync("Root description");
        await new ValueTask<Result>(fail).ShouldHaveDescriptionAsync("Root description");
        await new ValueTask<Result<int>>(failT).ShouldHaveDescriptionAsync("Root description");
        await Task.FromResult(uninit).ShouldBeUninitializedAsync();
        await Task.FromResult(uninitT).ShouldBeUninitializedAsync();
        await new ValueTask<Result>(uninit).ShouldBeUninitializedAsync();
        await new ValueTask<Result<int>>(uninitT).ShouldBeUninitializedAsync();
        await Task.FromResult(ok).ShouldSatisfyAsync(r => r.IsSuccess.Should().BeTrue());
        await Task.FromResult(okT).ShouldSatisfyAsync(v => v.Should().Be(1));
        await new ValueTask<Result>(ok).ShouldSatisfyAsync(r => r.IsSuccess.Should().BeTrue());
        await new ValueTask<Result<int>>(okT).ShouldSatisfyAsync(v => v.Should().Be(1));
        await Task.FromResult(fail).ShouldSatisfyErrorAsync(e => e.Code.Should().Be("Root.Code"));
        await Task.FromResult(failT).ShouldSatisfyErrorAsync(e => e.Code.Should().Be("Root.Code"));
        await new ValueTask<Result>(fail).ShouldSatisfyErrorAsync(e => e.Code.Should().Be("Root.Code"));
        await new ValueTask<Result<int>>(failT).ShouldSatisfyErrorAsync(e => e.Code.Should().Be("Root.Code"));

        // Mismatching state throws ResultAssertionException
        Action[] mismatches =
        [
            () => fail.ShouldBeSuccess(),
            () => failT.ShouldBeSuccess(),
            () => okT.ShouldHaveValue(99),
            () => okT.ShouldHaveValue(v => v == 99),
            () => ok.ShouldBeFailure(),
            () => okT.ShouldBeFailure(),
            () => fail.ShouldHaveErrorCode("Wrong"),
            () => failT.ShouldHaveErrorCode("Wrong"),
            () => fail.ShouldHaveErrorType(ErrorType.NotFound),
            () => failT.ShouldHaveErrorType(ErrorType.NotFound),
            () => fail.ShouldHaveSeverity(ErrorSeverity.Info),
            () => failT.ShouldHaveSeverity(ErrorSeverity.Info),
            () => fail.ShouldHaveMetadata("key", 99),
            () => failT.ShouldHaveMetadata("key", 99),
            () => fail.ShouldHaveMetadataValue("key", 99),
            () => failT.ShouldHaveMetadataValue("key", 99),
            () => fail.ShouldHaveMetadataKey("missing"),
            () => failT.ShouldHaveMetadataKey("missing"),
            () => fail.ShouldNotHaveMetadata("key"),
            () => failT.ShouldNotHaveMetadata("key"),
            () => fail.ShouldHaveErrorMatching(e => e.Code == "Wrong"),
            () => failT.ShouldHaveErrorMatching(e => e.Code == "Wrong"),
            () => fail.ShouldHaveErrorCount(3),
            () => failT.ShouldHaveErrorCount(3),
            () => fail.ShouldHaveInnerErrors(3),
            () => failT.ShouldHaveInnerErrors(3),
            () => fail.ShouldHaveInnerErrorCount(3),
            () => failT.ShouldHaveInnerErrorCount(3),
            () => fail.ShouldHaveInnerErrorsMatching(errs => errs.Length == 3),
            () => failT.ShouldHaveInnerErrorsMatching(errs => errs.Length == 3),
            () => fail.ShouldContainInnerError("Missing.Inner"),
            () => failT.ShouldContainInnerError("Missing.Inner"),
            () => fail.ShouldNotHaveInnerErrors(),
            () => failT.ShouldNotHaveInnerErrors(),
            () => fail.ShouldHaveNoInnerErrors(),
            () => failT.ShouldHaveNoInnerErrors(),
            () => failCombined.ShouldBeCombinedFailure(5),
            () => failCombinedT.ShouldBeCombinedFailure(5),
            () => fail.ShouldStrictlyEqual(plainError),
            () => failT.ShouldStrictlyEqual(plainError),
            () => failPlain.ShouldBeRetryable(),
            () => failPlainT.ShouldBeRetryable(),
            () => fail.ShouldBePermanent(),
            () => failT.ShouldBePermanent(),
            () => fail.ShouldHaveTraceId("wrong-trace"),
            () => failT.ShouldHaveTraceId("wrong-trace"),
            () => fail.ShouldHaveCorrelationId("wrong-corr"),
            () => failT.ShouldHaveCorrelationId("wrong-corr"),
            () => fail.ShouldHaveDescription("Wrong description"),
            () => failT.ShouldHaveDescription("Wrong description"),
            () => ok.ShouldBeUninitialized(),
            () => okT.ShouldBeUninitialized(),
            () => fail.ShouldSatisfy(r => { }),
            () => failT.ShouldSatisfy(v => { }),
            () => ok.ShouldSatisfyError(e => { }),
            () => okT.ShouldSatisfyError(e => { }),
        ];

        foreach (var mismatch in mismatches)
        {
            mismatch.Should().Throw<ResultAssertionException>();
        }

        await Assert.ThrowsAsync<ResultAssertionException>(() => Task.FromResult(fail).ShouldBeSuccessAsync());
        await Assert.ThrowsAsync<ResultAssertionException>(() => Task.FromResult(ok).ShouldBeFailureAsync());
        await Assert.ThrowsAsync<ResultAssertionException>(async () => await new ValueTask<Result>(ok).ShouldBeUninitializedAsync());
        await Assert.ThrowsAsync<ResultAssertionException>(async () => await new ValueTask<Result<int>>(failT).ShouldHaveValueAsync(1));
    }
}
