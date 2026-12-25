// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using Xunit;

namespace EricksonLopez.Result.Tests.Audit;

public sealed class ErrorDiagnosticsBranchCoverageTests
{
    private static readonly string[] SampleValidationFields = ["field1"];

    [Fact]
    public void ErrorDiagnostics_And_ErrorBuilderDiagnostics_CoverAllFluentAndParsingBranches()
    {
        var plain = Error.Failure("E.Plain", "Plain");
        Assert.Null(plain.SuggestedAction);
        Assert.Null(plain.RetryAfter);
        Assert.Null(plain.DocumentationUrl);
        Assert.Null(plain.ValidationErrors);
        Assert.Null(plain.RequestId);
        Assert.Null(plain.Timestamp);
        Assert.Null(plain.SdkVersion);
        Assert.Null(plain.Details);
        Assert.Equal("Failure", plain.Category);
        Assert.False(plain.IsRetryable);
        Assert.Null(plain.InnerError);

        // HasMetadata == true but diagnostic keys absent (covers false branch of TryGetValue on all getters)
        var otherMeta = plain.WithMetadata("unrelatedKey", 123);
        Assert.Null(otherMeta.SuggestedAction);
        Assert.Null(otherMeta.RetryAfter);
        Assert.Null(otherMeta.DocumentationUrl);
        Assert.Null(otherMeta.ValidationErrors);
        Assert.Null(otherMeta.RequestId);
        Assert.Null(otherMeta.Timestamp);
        Assert.Null(otherMeta.SdkVersion);
        Assert.Null(otherMeta.Details);
        Assert.Equal("Failure", otherMeta.Category);
        Assert.Equal("Failure", plain.WithMetadata("category", 42).Category);
        Assert.Equal("Failure", plain.WithMetadata("category", "   ").Category);

        // No-op null/whitespace branches on Error
        Assert.Same(plain, plain.WithCategory(null));
        Assert.Same(plain, plain.WithCategory("  "));
        Assert.Same(plain, plain.WithSuggestedAction(null));
        Assert.Same(plain, plain.WithRetryAfter(null));
        Assert.Same(plain, plain.WithDocumentationUrl(""));
        Assert.Same(plain, plain.WithValidationErrors(null));
        Assert.Same(plain, plain.WithRequestId((string?)null));
        Assert.Same(plain, plain.WithRequestId((Guid?)null));
        Assert.Same(plain, plain.WithTimestamp(null));
        Assert.Same(plain, plain.WithSdkVersion(" "));
        Assert.Same(plain, plain.WithDetails(null));
        Assert.Same(plain, plain.WithInnerError(null));

        // Populated branches on Error
        var reqGuid = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        var inner = Error.Validation("E.Child", "Child");
        var rich = plain
            .WithCategory("Billing")
            .WithIsRetryable(true)
            .WithSuggestedAction("Retry in 5s")
            .WithRetryAfter(TimeSpan.FromSeconds(5))
            .WithDocumentationUrl("https://docs.example.com/e1")
            .WithValidationErrors(SampleValidationFields)
            .WithRequestId(reqGuid)
            .WithRequestId("req-override")
            .WithTimestamp(now)
            .WithSdkVersion("3.2.0")
            .WithDetails(new Dictionary<string, string> { ["k"] = "v" })
            .WithInnerError(inner);

        Assert.Equal("Billing", rich.Category);
        Assert.True(rich.IsRetryable);
        Assert.Equal("Retry in 5s", rich.SuggestedAction);
        Assert.Equal(TimeSpan.FromSeconds(5), rich.RetryAfter);
        Assert.Equal("https://docs.example.com/e1", rich.DocumentationUrl);
        Assert.NotNull(rich.ValidationErrors);
        Assert.Equal("req-override", rich.RequestId);
        Assert.Equal(now, rich.Timestamp);
        Assert.Equal("3.2.0", rich.SdkVersion);
        Assert.NotNull(rich.Details);
        Assert.Equal(inner, rich.InnerError);
        Assert.False(rich.WithIsRetryable(false).IsRetryable);

        // RetryAfter & Timestamp alternate CLR/JSON types
        Assert.Equal(TimeSpan.FromSeconds(12), plain.WithMetadata("retryAfter", 12).RetryAfter);
        Assert.Equal(TimeSpan.FromSeconds(30), plain.WithMetadata("retryAfter", 30L).RetryAfter);
        Assert.Equal(TimeSpan.FromSeconds(1.5), plain.WithMetadata("retryAfter", 1.5d).RetryAfter);
        Assert.Equal(TimeSpan.FromMinutes(2), plain.WithMetadata("retryAfter", "00:02:00").RetryAfter);
        Assert.Null(plain.WithMetadata("retryAfter", double.NaN).RetryAfter);
        Assert.Null(plain.WithMetadata("retryAfter", double.PositiveInfinity).RetryAfter);
        Assert.Null(plain.WithMetadata("retryAfter", "invalid-ts").RetryAfter);
        Assert.Null(plain.WithMetadata("retryAfter", new object()).RetryAfter);

        var dtUtc = new DateTime(2026, 12, 7, 12, 0, 0, DateTimeKind.Utc);
        Assert.Equal(new DateTimeOffset(dtUtc), plain.WithMetadata("timestamp", dtUtc).Timestamp);
        Assert.Equal(now, plain.WithMetadata("timestamp", now.ToString("O")).Timestamp);
        Assert.Null(plain.WithMetadata("timestamp", "not-a-date").Timestamp);
        Assert.Null(plain.WithMetadata("timestamp", 12345).Timestamp);

        // ErrorBuilder.Diagnostics branches (populated + null/whitespace + uninitialized guard)
        var built = Error.Create("B.1", "Builder test")
            .WithCategory(null)
            .WithCategory("Payments")
            .WithIsRetryable(false)
            .WithSuggestedAction(null)
            .WithSuggestedAction("Contact support")
            .WithRetryAfter(null)
            .WithRetryAfter(TimeSpan.FromSeconds(10))
            .WithDocumentationUrl(null)
            .WithDocumentationUrl("https://docs.example.com/b1")
            .WithValidationErrors(null)
            .WithValidationErrors("valErr")
            .WithRequestId((string?)null)
            .WithRequestId((Guid?)null)
            .WithRequestId(reqGuid)
            .WithRequestId("req-str")
            .WithTimestamp(null)
            .WithTimestamp(now)
            .WithSdkVersion(null)
            .WithSdkVersion("3.2.0")
            .WithDetails(null)
            .WithDetails("detailObj")
            .Build();

        Assert.Equal("Payments", built.Category);
        Assert.False(built.IsRetryable);
        Assert.Equal("Contact support", built.SuggestedAction);
        Assert.Equal(TimeSpan.FromSeconds(10), built.RetryAfter);
        Assert.Equal("req-str", built.RequestId);

        ErrorBuilder uninit = default;
        Assert.Throws<InvalidOperationException>(() => uninit.WithCategory("x"));
        Assert.Throws<InvalidOperationException>(() => uninit.WithIsRetryable(true));
        Assert.Throws<InvalidOperationException>(() => uninit.WithSuggestedAction("x"));
        Assert.Throws<InvalidOperationException>(() => uninit.WithRetryAfter(TimeSpan.Zero));
        Assert.Throws<InvalidOperationException>(() => uninit.WithDocumentationUrl("x"));
        Assert.Throws<InvalidOperationException>(() => uninit.WithValidationErrors("x"));
        Assert.Throws<InvalidOperationException>(() => uninit.WithRequestId("x"));
        Assert.Throws<InvalidOperationException>(() => uninit.WithRequestId(Guid.Empty));
        Assert.Throws<InvalidOperationException>(() => uninit.WithTimestamp(now));
        Assert.Throws<InvalidOperationException>(() => uninit.WithSdkVersion("1"));
        Assert.Throws<InvalidOperationException>(() => uninit.WithDetails("d"));
    }
}
