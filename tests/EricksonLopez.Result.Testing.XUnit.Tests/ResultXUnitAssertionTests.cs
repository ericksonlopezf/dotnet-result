// Copyright © Erickson Lopez. MIT License.
using System;
using System.Reflection;
using AwesomeAssertions;
using EricksonLopez.Result;
using EricksonLopez.Result.Testing;
using EricksonLopez.Result.Testing.XUnit;
using Xunit;

namespace EricksonLopez.Result.Testing.XUnit.Tests;

public class ResultXUnitAssertionTests : IDisposable
{
    private readonly Type _xunitExceptionType;

    public ResultXUnitAssertionTests()
    {
        // Reset state before each test to ensure isolation (via InternalsVisibleTo)
        ResultXUnitAssertionConfig.Reset();

        // Find the exception type dynamically to avoid CS0433 ambiguous type errors
        // since xunit.v3.assert is excluded from compile assets in test harness.
        var assembly = typeof(ResultXUnitAssertionConfig).Assembly;
        _xunitExceptionType = assembly.GetType("EricksonLopez.Result.Testing.XUnit.ResultAssertionXUnitException")!;
    }

    public void Dispose()
    {
        // Restore default for other tests
        ResultXUnitAssertionConfig.Reset();
        GC.SuppressFinalize(this);
    }

    [Fact]
    public void ResultAssertionXUnitException_DefaultConstructor_SetsDefaultMessage()
    {
        var exception = (Exception)Activator.CreateInstance(_xunitExceptionType)!;

        exception.Message.Should().Be("A Result assertion failed.");
        exception.InnerException.Should().BeNull();
    }

    [Fact]
    public void ResultAssertionXUnitException_MessageConstructor_SetsMessage()
    {
        var exception = (Exception)Activator.CreateInstance(_xunitExceptionType, "Test message")!;

        exception.Message.Should().Be("Test message");
        exception.InnerException.Should().BeNull();
    }

    [Fact]
    public void ResultAssertionXUnitException_InnerExceptionConstructor_PreservesMessageAndInner()
    {
        var inner = new ResultAssertionException("Inner message");
        var exception = (Exception)Activator.CreateInstance(_xunitExceptionType, inner)!;

        exception.Message.Should().Be("Inner message");
        exception.InnerException.Should().BeSameAs(inner);
    }

    [Fact]
    public void ResultAssertionXUnitException_InnerExceptionConstructorWithNull_SetsDefaultMessage()
    {
        var constructor = _xunitExceptionType.GetConstructor(new[] { typeof(ResultAssertionException) })!;
        var exception = (Exception)constructor.Invoke(new object?[] { null })!;

        exception.Message.Should().Be("A Result assertion failed.");
        exception.InnerException.Should().BeNull();
    }

    [Fact]
    public void ResultXUnitAssertionConfig_UseXUnitExceptions_SetsExceptionFactory()
    {
        ResultXUnitAssertionConfig.UseXUnitExceptions();

        var factory = ResultAssertionException.ExceptionFactory;

        var exception = factory("Factory test");
        exception.Should().BeOfType(_xunitExceptionType);
        exception.Message.Should().Be("Factory test");
    }

    [Fact]
    public void ResultXUnitAssertionConfig_UseXUnitExceptions_IsIdempotent()
    {
        ResultXUnitAssertionConfig.UseXUnitExceptions();
        var factory1 = ResultAssertionException.ExceptionFactory;

        ResultXUnitAssertionConfig.UseXUnitExceptions();
        var factory2 = ResultAssertionException.ExceptionFactory;

        factory1.Should().NotBeNull();
        factory2.Should().NotBeNull();

        // Custom sentinel delegate to verify second call returns early when already configured
        Func<string, Exception> customSentinel = static _ => new InvalidOperationException("sentinel");
        ResultAssertionException.ExceptionFactory = customSentinel;

        ResultXUnitAssertionConfig.UseXUnitExceptions();
        Assert.Same(customSentinel, ResultAssertionException.ExceptionFactory);
    }


    [Fact]
    public void ResultXUnitAssertionConfig_Reset_RestoresDefaultExceptionFactory()
    {
        ResultXUnitAssertionConfig.UseXUnitExceptions();

        ResultXUnitAssertionConfig.Reset();

        var factory = ResultAssertionException.ExceptionFactory;

        var exception = factory("Factory test");
        exception.Should().BeOfType<ResultAssertionException>()
            .Which.Message.Should().Be("Factory test");
    }

    [Fact]
    public void ResultXUnitAssertionConfig_UseXUnitExceptions_AfterReset_Works()
    {
        ResultXUnitAssertionConfig.UseXUnitExceptions();
        ResultXUnitAssertionConfig.Reset();

        ResultXUnitAssertionConfig.UseXUnitExceptions();
        var factory = ResultAssertionException.ExceptionFactory;
        var exception = factory("Factory test");
        exception.Should().BeOfType(_xunitExceptionType);
    }

    [Fact]
    public void ResultXUnitAssertionConfig_AutoConfigure_SetsExceptionFactory()
    {
        ResultXUnitAssertionConfig.Reset();
        ResultXUnitAssertionConfig.AutoConfigure();

        var factory = ResultAssertionException.ExceptionFactory;
        var exception = factory("Factory test");
        exception.Should().BeOfType(_xunitExceptionType);
    }

    [Fact]
    public async System.Threading.Tasks.Task ResultAssertions_And_ErrorAssertions_WhenConfigured_ThrowResultAssertionXUnitException()
    {
        ResultXUnitAssertionConfig.UseXUnitExceptions();

        var err = Error.Failure("E.Code", "Failure description");
        var failed = Result.Failure(err);
        var failedT = Result.Failure<int>(err);
        var success = Result.Success();
        var successT = Result.Success(42);
        Result uninit = default;
        Result<int> uninitT = default;

        void AssertThrowsXUnit(Action action, string expectedSubstring)
        {
            var ex = Record.Exception(action);
            ex.Should().NotBeNull();
            ex.Should().BeOfType(_xunitExceptionType);
            ex.Should().NotBeOfType<ResultAssertionException>();
            ex!.Message.Should().Contain(expectedSubstring);
        }

        AssertThrowsXUnit(() => failed.ShouldBeSuccess(), "E.Code");
        AssertThrowsXUnit(() => uninit.ShouldBeSuccess(), "uninitialized");
        AssertThrowsXUnit(() => failedT.ShouldBeSuccess(), "E.Code");
        AssertThrowsXUnit(() => uninitT.ShouldBeSuccess(), "uninitialized");
        AssertThrowsXUnit(() => successT.ShouldHaveValue(99), "99");
        AssertThrowsXUnit(() => successT.ShouldHaveValue(x => x < 0), "predicate");
        AssertThrowsXUnit(() => success.ShouldBeFailure(), "Failure");
        AssertThrowsXUnit(() => uninit.ShouldBeFailure(), "uninitialized");
        AssertThrowsXUnit(() => successT.ShouldBeFailure(), "Failure");
        AssertThrowsXUnit(() => uninitT.ShouldBeFailure(), "uninitialized");
        AssertThrowsXUnit(() => success.ShouldBeUninitialized(), "Uninitialized");
        AssertThrowsXUnit(() => successT.ShouldBeUninitialized(), "Uninitialized");
        AssertThrowsXUnit(() => failed.ShouldHaveErrorCode("Other"), "Other");
        AssertThrowsXUnit(() => failedT.ShouldHaveErrorCode("Other"), "Other");
        AssertThrowsXUnit(() => failed.ShouldHaveErrorType(ErrorType.NotFound), "NotFound");
        AssertThrowsXUnit(() => failedT.ShouldHaveErrorType(ErrorType.NotFound), "NotFound");
        AssertThrowsXUnit(() => failed.ShouldHaveSeverity(ErrorSeverity.Critical), "Critical");
        AssertThrowsXUnit(() => failedT.ShouldHaveSeverity(ErrorSeverity.Critical), "Critical");
        AssertThrowsXUnit(() => failed.ShouldContainInnerError("Missing"), "Missing");
        AssertThrowsXUnit(() => failedT.ShouldContainInnerError("Missing"), "Missing");

        AssertThrowsXUnit(() => err.ShouldHaveErrorCode("Other"), "Other");
        AssertThrowsXUnit(() => err.ShouldHaveErrorType(ErrorType.NotFound), "NotFound");
        AssertThrowsXUnit(() => err.ShouldHaveSeverity(ErrorSeverity.Critical), "Critical");
        AssertThrowsXUnit(() => err.ShouldHaveRetryability(ErrorRetryability.Transient), "Transient");
        AssertThrowsXUnit(() => err.ShouldHaveDescription("Other"), "Other");
        AssertThrowsXUnit(() => err.ShouldHaveMetadata("k", "v"), "k");
        AssertThrowsXUnit(() => err.ShouldHaveMetadataKey("k"), "k");
        AssertThrowsXUnit(() => err.ShouldHaveTraceId("t"), "t");
        AssertThrowsXUnit(() => err.ShouldHaveCorrelationId("c"), "c");
        AssertThrowsXUnit(() => err.ShouldBeRetryable(), "Transient");
        AssertThrowsXUnit(() => err.ShouldHaveInnerErrors(1), "1");
        AssertThrowsXUnit(() => err.ShouldContainInnerError("Missing"), "Missing");

        var asyncEx = await Record.ExceptionAsync(() => System.Threading.Tasks.Task.FromResult(failed).ShouldBeSuccessAsync());
        asyncEx.Should().NotBeNull();
        asyncEx.Should().BeOfType(_xunitExceptionType);

        ResultXUnitAssertionConfig.Reset();
        var fallbackEx = Record.Exception(() => failed.ShouldBeSuccess());
        fallbackEx.Should().BeOfType<ResultAssertionException>();
    }
}



