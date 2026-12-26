// Copyright © Erickson Lopez. MIT License.
using System;
using System.Reflection;
using AwesomeAssertions;
using EricksonLopez.Result;
using EricksonLopez.Result.Testing;
using EricksonLopez.Result.Testing.NUnit;
using Xunit;

namespace EricksonLopez.Result.Testing.NUnit.Tests;

public class ResultNUnitAssertionTests : IDisposable
{
    public ResultNUnitAssertionTests()
    {
        // Reset state before each test to ensure isolation (via InternalsVisibleTo)
        ResultNUnitAssertionConfig.Reset();
    }

    public void Dispose()
    {
        // Restore default for other tests
        ResultNUnitAssertionConfig.Reset();
        GC.SuppressFinalize(this);
    }

    [Fact]
    public void ResultAssertionNUnitException_DefaultConstructor_SetsDefaultMessage()
    {
        var exception = new ResultAssertionNUnitException();

        exception.Message.Should().Be("A Result assertion failed.");
        exception.InnerException.Should().BeNull();
    }

    [Fact]
    public void ResultAssertionNUnitException_MessageConstructor_SetsMessage()
    {
        var exception = new ResultAssertionNUnitException("Test message");

        exception.Message.Should().Be("Test message");
        exception.InnerException.Should().BeNull();
    }

    [Fact]
    public void ResultAssertionNUnitException_InnerExceptionConstructor_PreservesMessageAndInner()
    {
        var inner = new ResultAssertionException("Inner message");
        var exception = new ResultAssertionNUnitException(inner);

        exception.Message.Should().Be("Inner message");
        exception.InnerException.Should().BeSameAs(inner);
    }

    [Fact]
    public void ResultAssertionNUnitException_InnerExceptionConstructorWithNull_SetsDefaultMessage()
    {
        var exception = new ResultAssertionNUnitException((ResultAssertionException)null!);

        exception.Message.Should().Be("A Result assertion failed.");
        exception.InnerException.Should().BeNull();
    }

    [Fact]
    public void ResultNUnitAssertionConfig_UseNUnitExceptions_SetsExceptionFactory()
    {
        ResultNUnitAssertionConfig.UseNUnitExceptions();

        var factory = ResultAssertionException.ExceptionFactory;

        var exception = factory("Factory test");
        exception.Should().BeOfType<ResultAssertionNUnitException>();
        exception.Message.Should().Be("Factory test");
    }

    [Fact]
    public void ResultNUnitAssertionConfig_UseNUnitExceptions_IsIdempotent()
    {
        ResultNUnitAssertionConfig.UseNUnitExceptions();
        var factory1 = ResultAssertionException.ExceptionFactory;

        ResultNUnitAssertionConfig.UseNUnitExceptions();
        var factory2 = ResultAssertionException.ExceptionFactory;

        factory1.Should().NotBeNull();
        factory2.Should().NotBeNull();

        // Custom sentinel delegate to verify second call returns early when already configured
        Func<string, Exception> customSentinel = static _ => new InvalidOperationException("sentinel");
        ResultAssertionException.ExceptionFactory = customSentinel;

        ResultNUnitAssertionConfig.UseNUnitExceptions();
        Assert.Same(customSentinel, ResultAssertionException.ExceptionFactory);
    }

    [Fact]
    public void ResultNUnitAssertionConfig_Reset_RestoresDefaultExceptionFactory()
    {
        ResultNUnitAssertionConfig.UseNUnitExceptions();

        ResultNUnitAssertionConfig.Reset();

        var factory = ResultAssertionException.ExceptionFactory;

        var exception = factory("Factory test");
        exception.Should().BeOfType<ResultAssertionException>()
            .Which.Message.Should().Be("Factory test");
    }

    [Fact]
    public void ResultNUnitAssertionConfig_UseNUnitExceptions_AfterReset_Works()
    {
        ResultNUnitAssertionConfig.UseNUnitExceptions();
        ResultNUnitAssertionConfig.Reset();

        ResultNUnitAssertionConfig.UseNUnitExceptions();
        var factory = ResultAssertionException.ExceptionFactory;
        var exception = factory("Factory test");
        exception.Should().BeOfType<ResultAssertionNUnitException>();
    }

    [Fact]
    public void ResultNUnitAssertionConfig_AutoConfigure_SetsExceptionFactory()
    {
        ResultNUnitAssertionConfig.Reset();
        ResultNUnitAssertionConfig.AutoConfigure();

        var factory = ResultAssertionException.ExceptionFactory;
        var exception = factory("Factory test");
        exception.Should().BeOfType<ResultAssertionNUnitException>();
    }

    [Fact]
    public async System.Threading.Tasks.Task ResultAssertions_And_ErrorAssertions_WhenConfigured_ThrowResultAssertionNUnitException()
    {
        ResultNUnitAssertionConfig.UseNUnitExceptions();

        var err = Error.Failure("E.Code", "Failure description");
        var failed = Result.Failure(err);
        var failedT = Result.Failure<int>(err);
        var success = Result.Success();
        var successT = Result.Success(42);
        Result uninit = default;
        Result<int> uninitT = default;

        static void AssertThrowsNUnit(Action action, string expectedSubstring)
        {
            var ex = Record.Exception(action);
            ex.Should().NotBeNull();
            ex.Should().BeOfType<ResultAssertionNUnitException>();
            ex.Should().BeAssignableTo<global::NUnit.Framework.AssertionException>();
            ex.Should().NotBeOfType<ResultAssertionException>();
            ex!.Message.Should().Contain(expectedSubstring);
        }

        AssertThrowsNUnit(() => failed.ShouldBeSuccess(), "E.Code");
        AssertThrowsNUnit(() => uninit.ShouldBeSuccess(), "uninitialized");
        AssertThrowsNUnit(() => failedT.ShouldBeSuccess(), "E.Code");
        AssertThrowsNUnit(() => uninitT.ShouldBeSuccess(), "uninitialized");
        AssertThrowsNUnit(() => successT.ShouldHaveValue(99), "99");
        AssertThrowsNUnit(() => successT.ShouldHaveValue(x => x < 0), "predicate");
        AssertThrowsNUnit(() => success.ShouldBeFailure(), "Failure");
        AssertThrowsNUnit(() => uninit.ShouldBeFailure(), "uninitialized");
        AssertThrowsNUnit(() => successT.ShouldBeFailure(), "Failure");
        AssertThrowsNUnit(() => uninitT.ShouldBeFailure(), "uninitialized");
        AssertThrowsNUnit(() => success.ShouldBeUninitialized(), "Uninitialized");
        AssertThrowsNUnit(() => successT.ShouldBeUninitialized(), "Uninitialized");
        AssertThrowsNUnit(() => failed.ShouldHaveErrorCode("Other"), "Other");
        AssertThrowsNUnit(() => failedT.ShouldHaveErrorCode("Other"), "Other");
        AssertThrowsNUnit(() => failed.ShouldHaveErrorType(ErrorType.NotFound), "NotFound");
        AssertThrowsNUnit(() => failedT.ShouldHaveErrorType(ErrorType.NotFound), "NotFound");
        AssertThrowsNUnit(() => failed.ShouldHaveSeverity(ErrorSeverity.Critical), "Critical");
        AssertThrowsNUnit(() => failedT.ShouldHaveSeverity(ErrorSeverity.Critical), "Critical");
        AssertThrowsNUnit(() => failed.ShouldContainInnerError("Missing"), "Missing");
        AssertThrowsNUnit(() => failedT.ShouldContainInnerError("Missing"), "Missing");

        AssertThrowsNUnit(() => err.ShouldHaveErrorCode("Other"), "Other");
        AssertThrowsNUnit(() => err.ShouldHaveErrorType(ErrorType.NotFound), "NotFound");
        AssertThrowsNUnit(() => err.ShouldHaveSeverity(ErrorSeverity.Critical), "Critical");
        AssertThrowsNUnit(() => err.ShouldHaveRetryability(ErrorRetryability.Transient), "Transient");
        AssertThrowsNUnit(() => err.ShouldHaveDescription("Other"), "Other");
        AssertThrowsNUnit(() => err.ShouldHaveMetadata("k", "v"), "k");
        AssertThrowsNUnit(() => err.ShouldHaveMetadataKey("k"), "k");
        AssertThrowsNUnit(() => err.ShouldHaveTraceId("t"), "t");
        AssertThrowsNUnit(() => err.ShouldHaveCorrelationId("c"), "c");
        AssertThrowsNUnit(() => err.ShouldBeRetryable(), "Transient");
        AssertThrowsNUnit(() => err.ShouldHaveInnerErrors(1), "1");
        AssertThrowsNUnit(() => err.ShouldContainInnerError("Missing"), "Missing");

        var asyncEx = await Record.ExceptionAsync(() => System.Threading.Tasks.Task.FromResult(failed).ShouldBeSuccessAsync());
        asyncEx.Should().NotBeNull();
        asyncEx.Should().BeOfType<ResultAssertionNUnitException>();

        ResultNUnitAssertionConfig.Reset();
        var fallbackEx = Record.Exception(() => failed.ShouldBeSuccess());
        fallbackEx.Should().BeOfType<ResultAssertionException>();
    }
}


