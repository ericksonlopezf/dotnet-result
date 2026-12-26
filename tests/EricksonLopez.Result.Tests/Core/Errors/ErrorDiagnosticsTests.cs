// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Globalization;
using AwesomeAssertions;
using Xunit;

namespace EricksonLopez.Result.Tests.Core.Errors;

public sealed class ErrorDiagnosticsTests
{
    [Fact]
    public void Error_DiagnosticsProperties_ShouldRoundTripViaFluentMethods()
    {
        var timestamp = DateTimeOffset.UtcNow;
        var inner = Error.Failure("INNER_001", "Inner cause");
        var details = new Dictionary<string, object> { ["dgiiCode"] = "DGII-400" };
        var validationErrors = new[] { "RNC is invalid" };

        var error = Error.Validation("FE_VAL_001", "Invalid RNC")
            .WithCategory("Validation")
            .WithIsRetryable(true)
            .WithSuggestedAction("Check RNC digits")
            .WithRetryAfter(TimeSpan.FromSeconds(15))
            .WithDocumentationUrl("https://docs.fe.do/errors/FE_VAL_001")
            .WithValidationErrors(validationErrors)
            .WithRequestId("req-12345")
            .WithTimestamp(timestamp)
            .WithSdkVersion("1.0.0")
            .WithDetails(details)
            .WithInnerError(inner);

        error.Category.Should().Be("Validation");
        error.IsRetryable.Should().BeTrue();
        error.Retryability.Should().Be(ErrorRetryability.Transient);
        error.SuggestedAction.Should().Be("Check RNC digits");
        error.RetryAfter.Should().Be(TimeSpan.FromSeconds(15));
        error.DocumentationUrl.Should().Be("https://docs.fe.do/errors/FE_VAL_001");
        error.ValidationErrors.Should().BeSameAs(validationErrors);
        error.RequestId.Should().Be("req-12345");
        error.Timestamp.Should().Be(timestamp);
        error.SdkVersion.Should().Be("1.0.0");
        error.Details.Should().BeSameAs(details);
        error.InnerError.Should().Be(inner);
    }

    [Fact]
    public void ErrorBuilder_DiagnosticsProperties_ShouldBuildCompleteError_AndSurviveJsonNarrowedTypes()
    {
        var requestId = Guid.NewGuid();
        var timestamp = new DateTimeOffset(2026, 12, 7, 15, 0, 0, TimeSpan.Zero);

        var error = Error.Create("FE_RATE_001", "Rate limit exceeded")
            .WithType(ErrorType.Unavailable)
            .WithCategory("RateLimit")
            .WithIsRetryable(true)
            .WithSuggestedAction("Retry after cooldown")
            .WithRetryAfter(TimeSpan.FromSeconds(30))
            .WithDocumentationUrl("https://docs.fe.do/errors/FE_RATE_001")
            .WithRequestId(requestId)
            .WithTimestamp(timestamp)
            .WithSdkVersion("2.0.0")
            .Build();

        error.Category.Should().Be("RateLimit");
        error.IsRetryable.Should().BeTrue();
        error.SuggestedAction.Should().Be("Retry after cooldown");
        error.RetryAfter.Should().Be(TimeSpan.FromSeconds(30));
        error.DocumentationUrl.Should().Be("https://docs.fe.do/errors/FE_RATE_001");
        error.RequestId.Should().Be(requestId.ToString());
        error.Timestamp.Should().Be(timestamp);
        error.SdkVersion.Should().Be("2.0.0");

        // RESULT-ERR-004: Post-JSON round-trip narrowed metadata types (string & Int64)
        var narrowed = Error.Failure("FE_JSON_001", "Narrowed")
            .WithMetadata("retryAfter", 45L)
            .WithMetadata("timestamp", timestamp.ToString("O", CultureInfo.InvariantCulture));
        narrowed.RetryAfter.Should().Be(TimeSpan.FromSeconds(45));
        narrowed.Timestamp.Should().Be(timestamp);

        var narrowedStringDuration = Error.Failure("FE_JSON_002", "Narrowed duration")
            .WithMetadata("retryAfter", "00:01:30");
        narrowedStringDuration.RetryAfter.Should().Be(TimeSpan.FromSeconds(90));

        // RESULT-ERR-005: Uninitialized default(ErrorBuilder) rejects diagnostic With* calls immediately
        ErrorBuilder uninit = default;
        FluentActions.Invoking(() => uninit.WithCategory(null)).Should().Throw<InvalidOperationException>();
        FluentActions.Invoking(() => uninit.WithTimestamp(null)).Should().Throw<InvalidOperationException>();
        FluentActions.Invoking(() => uninit.WithRetryAfter(null)).Should().Throw<InvalidOperationException>();
    }
}
