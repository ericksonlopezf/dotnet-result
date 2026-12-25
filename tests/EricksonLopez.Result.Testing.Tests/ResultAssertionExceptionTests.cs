// Copyright © Erickson Lopez. MIT License.
using System;
using System.Threading.Tasks;
using EricksonLopez.Result;
using EricksonLopez.Result.Testing;
using Xunit;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace EricksonLopez.Result.Testing.Tests;

public class ResultAssertionExceptionTests
{
    [Fact]
    public void Constructor_Default_SetsStandardMessage()
    {
        var exception = new ResultAssertionException();

        Assert.Equal("A Result assertion failed.", exception.Message);
    }

    [Fact]
    public void Constructor_WithMessage_SetsMessageProperty()
    {
        const string expectedMessage = "Custom error message.";

        var exception = new ResultAssertionException(expectedMessage);

        Assert.Equal(expectedMessage, exception.Message);
    }

    [Fact]
    public void Constructor_WithMessageAndInnerException_SetsMessageAndInnerProperties()
    {
        const string expectedMessage = "Custom error message with inner.";
        var innerException = new InvalidOperationException("Inner error.");

        var exception = new ResultAssertionException(expectedMessage, innerException);

        Assert.Equal(expectedMessage, exception.Message);
        Assert.Same(innerException, exception.InnerException);
    }

    [Fact]
    public void Constructors_Work()
    {
        var ex1 = new ResultAssertionException();
        Assert.Equal("A Result assertion failed.", ex1.Message);

        var ex2 = new ResultAssertionException("Message");
        Assert.Equal("Message", ex2.Message);

        var inner = new FormatException("Inner");
        var ex3 = new ResultAssertionException("Message", inner);
        Assert.Equal("Message", ex3.Message);
        Assert.Equal(inner, ex3.InnerException);
    }

    [Fact]
    public void ExceptionFactory_SetsAndGets()
    {
        Func<string, Exception> oldFactory = ResultAssertionException.ExceptionFactory;
        try
        {
            Func<string, Exception> newFactory = msg => new InvalidOperationException(msg);
            ResultAssertionException.ExceptionFactory = newFactory;
            Assert.Equal(newFactory, ResultAssertionException.ExceptionFactory);

            var m = typeof(ResultAssertionException).GetMethod("Throw", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            var ex = Assert.Throws<System.Reflection.TargetInvocationException>(() => m!.Invoke(null, new object[] { "test" }));
            Assert.IsType<InvalidOperationException>(ex.InnerException);
        }
        finally
        {
            ResultAssertionException.ExceptionFactory = oldFactory;
        }
    }

    private sealed class CustomAssertionException(string message) : Exception(message);

    [Fact]
    public async Task ExceptionFactory_RoutesAllResultAndErrorAssertions_ThroughConfiguredFactory()
    {
        Func<string, Exception> oldFactory = ResultAssertionException.ExceptionFactory;
        try
        {
            ResultAssertionException.ExceptionFactory = static msg => new CustomAssertionException(msg);

            var err = Error.Failure("E.Code", "Failure description");
            var failed = Result.Failure(err);
            var failedT = Result.Failure<int>(err);
            var success = Result.Success();
            var successT = Result.Success(42);
            Result uninit = default;
            Result<int> uninitT = default;

            Assert.Throws<CustomAssertionException>(() => failed.ShouldBeSuccess());
            Assert.Throws<CustomAssertionException>(() => uninit.ShouldBeSuccess());
            Assert.Throws<CustomAssertionException>(() => failedT.ShouldBeSuccess());
            Assert.Throws<CustomAssertionException>(() => uninitT.ShouldBeSuccess());
            Assert.Throws<CustomAssertionException>(() => successT.ShouldHaveValue(99));
            Assert.Throws<CustomAssertionException>(() => successT.ShouldHaveValue(v => v < 0));
            Assert.Throws<CustomAssertionException>(() => success.ShouldBeFailure());
            Assert.Throws<CustomAssertionException>(() => uninit.ShouldBeFailure());
            Assert.Throws<CustomAssertionException>(() => successT.ShouldBeFailure());
            Assert.Throws<CustomAssertionException>(() => uninitT.ShouldBeFailure());
            Assert.Throws<CustomAssertionException>(() => success.ShouldBeUninitialized());
            Assert.Throws<CustomAssertionException>(() => successT.ShouldBeUninitialized());
            Assert.Throws<CustomAssertionException>(() => failed.ShouldHaveErrorCode("Other"));
            Assert.Throws<CustomAssertionException>(() => failedT.ShouldHaveErrorCode("Other"));
            Assert.Throws<CustomAssertionException>(() => failed.ShouldHaveErrorType(ErrorType.NotFound));
            Assert.Throws<CustomAssertionException>(() => failedT.ShouldHaveErrorType(ErrorType.NotFound));
            Assert.Throws<CustomAssertionException>(() => failed.ShouldHaveSeverity(ErrorSeverity.Critical));
            Assert.Throws<CustomAssertionException>(() => failedT.ShouldHaveSeverity(ErrorSeverity.Critical));
            Assert.Throws<CustomAssertionException>(() => failed.ShouldContainInnerError("Missing"));
            Assert.Throws<CustomAssertionException>(() => failedT.ShouldContainInnerError("Missing"));

            Assert.Throws<CustomAssertionException>(() => err.ShouldHaveErrorCode("Other"));
            Assert.Throws<CustomAssertionException>(() => err.ShouldHaveErrorType(ErrorType.NotFound));
            Assert.Throws<CustomAssertionException>(() => err.ShouldHaveSeverity(ErrorSeverity.Critical));
            Assert.Throws<CustomAssertionException>(() => err.ShouldHaveRetryability(ErrorRetryability.Transient));
            Assert.Throws<CustomAssertionException>(() => err.ShouldHaveDescription("Other"));
            Assert.Throws<CustomAssertionException>(() => err.ShouldHaveMetadata("k", "v"));
            Assert.Throws<CustomAssertionException>(() => err.ShouldHaveMetadataKey("k"));
            Assert.Throws<CustomAssertionException>(() => err.ShouldHaveTraceId("t"));
            Assert.Throws<CustomAssertionException>(() => err.ShouldHaveCorrelationId("c"));
            Assert.Throws<CustomAssertionException>(() => err.ShouldBeRetryable());
            Assert.Throws<CustomAssertionException>(() => err.ShouldHaveInnerErrors(1));
            Assert.Throws<CustomAssertionException>(() => err.ShouldContainInnerError("Missing"));

            await Assert.ThrowsAsync<CustomAssertionException>(() => Task.FromResult(failed).ShouldBeSuccessAsync());
            await Assert.ThrowsAsync<CustomAssertionException>(() => ValueTask.FromResult(failed).ShouldBeSuccessAsync().AsTask());
        }
        finally
        {
            ResultAssertionException.ExceptionFactory = oldFactory;
        }
    }

    [Fact]
    public void ExceptionFactory_Throws_OnNull()
    {
        Assert.Throws<ArgumentNullException>(() => ResultAssertionException.ExceptionFactory = null!);
    }

    [Fact]
    public void DefaultMessagesAndTypeAliases_AreVerified()
    {
        var err = Error.Failure("E.Code", "Failure description");
        var errWithMeta = err.WithMetadata("k", "v");
        var errWithTrace = err.WithTraceId("trace-1");

        Assert.Contains("Result<bool>", Assert.Throws<ResultAssertionException>(() => Result.Failure<bool>(err).ShouldBeSuccess()).Message);
        Assert.Contains("Result<byte>", Assert.Throws<ResultAssertionException>(() => Result.Failure<byte>(err).ShouldBeSuccess()).Message);
        Assert.Contains("Result<sbyte>", Assert.Throws<ResultAssertionException>(() => Result.Failure<sbyte>(err).ShouldBeSuccess()).Message);
        Assert.Contains("Result<short>", Assert.Throws<ResultAssertionException>(() => Result.Failure<short>(err).ShouldBeSuccess()).Message);
        Assert.Contains("Result<ushort>", Assert.Throws<ResultAssertionException>(() => Result.Failure<ushort>(err).ShouldBeSuccess()).Message);
        Assert.Contains("Result<int>", Assert.Throws<ResultAssertionException>(() => Result.Failure<int>(err).ShouldBeSuccess()).Message);
        Assert.Contains("Result<uint>", Assert.Throws<ResultAssertionException>(() => Result.Failure<uint>(err).ShouldBeSuccess()).Message);
        Assert.Contains("Result<long>", Assert.Throws<ResultAssertionException>(() => Result.Failure<long>(err).ShouldBeSuccess()).Message);
        Assert.Contains("Result<ulong>", Assert.Throws<ResultAssertionException>(() => Result.Failure<ulong>(err).ShouldBeSuccess()).Message);
        Assert.Contains("Result<float>", Assert.Throws<ResultAssertionException>(() => Result.Failure<float>(err).ShouldBeSuccess()).Message);
        Assert.Contains("Result<double>", Assert.Throws<ResultAssertionException>(() => Result.Failure<double>(err).ShouldBeSuccess()).Message);
        Assert.Contains("Result<decimal>", Assert.Throws<ResultAssertionException>(() => Result.Failure<decimal>(err).ShouldBeSuccess()).Message);
        Assert.Contains("Result<char>", Assert.Throws<ResultAssertionException>(() => Result.Failure<char>(err).ShouldBeSuccess()).Message);
        Assert.Contains("Result<string>", Assert.Throws<ResultAssertionException>(() => Result.Failure<string>(err).ShouldBeSuccess()).Message);
        Assert.Contains("Result<object>", Assert.Throws<ResultAssertionException>(() => Result.Failure<object>(err).ShouldBeSuccess()).Message);
        Assert.Contains("Result<List<int>>", Assert.Throws<ResultAssertionException>(() => Result.Failure<System.Collections.Generic.List<int>>(err).ShouldBeSuccess()).Message);
        Assert.Contains("Result<Dictionary<string, int>>", Assert.Throws<ResultAssertionException>(() => Result.Failure<System.Collections.Generic.Dictionary<string, int>>(err).ShouldBeSuccess()).Message);

        var failed = Result.Failure(err);
        var failedT = Result.Failure<int>(err);
        var failedWithMeta = Result.Failure(errWithMeta);
        var failedTWithMeta = Result.Failure<int>(errWithMeta);

        Assert.Equal("Expected Result to be Failure, but it was Success.", Assert.Throws<ResultAssertionException>(() => Result.Success().ShouldBeFailure()).Message);
        Assert.Contains("Expected error to satisfy the predicate", Assert.Throws<ResultAssertionException>(() => failed.ShouldHaveErrorMatching(_ => false)).Message);
        Assert.Contains("Expected Result<int> error to satisfy the predicate", Assert.Throws<ResultAssertionException>(() => failedT.ShouldHaveErrorMatching(_ => false)).Message);
        Assert.Contains("Expected Result to have 2 inner errors", Assert.Throws<ResultAssertionException>(() => failed.ShouldHaveErrorCount(2, null)).Message);
        Assert.Contains("Expected Result to have 2 inner errors", Assert.Throws<ResultAssertionException>(() => failedT.ShouldHaveErrorCount(2, null)).Message);
        Assert.Contains("Expected Result inner errors to satisfy the predicate", Assert.Throws<ResultAssertionException>(() => failed.ShouldHaveInnerErrorsMatching(_ => false)).Message);
        Assert.Contains("Expected Result inner errors to satisfy the predicate", Assert.Throws<ResultAssertionException>(() => failedT.ShouldHaveInnerErrorsMatching(_ => false)).Message);
        Assert.Contains("Expected metadata key 'missing' to be present, but it was not found. Available keys: [k]", Assert.Throws<ResultAssertionException>(() => failedWithMeta.ShouldHaveMetadataValue("missing", 1)).Message);
        Assert.Contains("Expected metadata key 'missing' to be present, but it was not found. Available keys: [k]", Assert.Throws<ResultAssertionException>(() => failedTWithMeta.ShouldHaveMetadataValue("missing", 1)).Message);
        Assert.Contains("Expected metadata key 'k' to be of type 'Int32', but got 'String'.", Assert.Throws<ResultAssertionException>(() => failedWithMeta.ShouldHaveMetadataValue("k", 123)).Message);
        Assert.Contains("Expected metadata key 'k' to be of type 'Int32', but got 'String'.", Assert.Throws<ResultAssertionException>(() => failedTWithMeta.ShouldHaveMetadataValue("k", 123)).Message);

        var msgCombined = Assert.Throws<ResultAssertionException>(() => failed.ShouldBeCombinedFailure(2)).Message;
        Assert.Contains("but got error code 'E.Code'.", msgCombined);
        Assert.Contains("If only one operation failed, Result.Combine returns a direct failure", msgCombined);

        var msgCombinedT = Assert.Throws<ResultAssertionException>(() => failedT.ShouldBeCombinedFailure(2)).Message;
        Assert.Contains("but got error code 'E.Code' in Result<int>.", msgCombinedT);

        var msgStrict = Assert.Throws<ResultAssertionException>(() => failed.ShouldStrictlyEqual(errWithTrace)).Message;
        Assert.Contains("but the errors differ in one or more diagnostic fields", msgStrict);

        var msgStrictT = Assert.Throws<ResultAssertionException>(() => failedT.ShouldStrictlyEqual(errWithTrace)).Message;
        Assert.Contains("but the errors differ in one or more diagnostic fields", msgStrictT);

        Assert.Contains("Expected error metadata to contain key 'missing', but it was not found.", Assert.Throws<ResultAssertionException>(() => failed.ShouldHaveMetadataKey("missing")).Message);
        Assert.Contains("Expected error metadata to contain key 'missing', but it was not found.", Assert.Throws<ResultAssertionException>(() => failedT.ShouldHaveMetadataKey("missing")).Message);
        Assert.Contains("Expected error metadata to NOT contain key 'k', but it was present with value 'v'.", Assert.Throws<ResultAssertionException>(() => failedWithMeta.ShouldNotHaveMetadata("k")).Message);
        Assert.Contains("Expected error metadata to NOT contain key 'k', but it was present with value 'v'.", Assert.Throws<ResultAssertionException>(() => failedTWithMeta.ShouldNotHaveMetadata("k")).Message);
    }
}
