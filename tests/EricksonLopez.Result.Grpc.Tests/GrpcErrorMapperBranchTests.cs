// Copyright © Erickson Lopez. MIT License.
using System.Collections.Generic;
using AwesomeAssertions;
using Grpc.Core;
using Xunit;

namespace EricksonLopez.Result.Grpc.Tests;

public sealed class GrpcErrorMapperBranchTests
{
    private static readonly byte[] SampleBinaryBytes = [1, 2, 3];

    [Theory]
    [InlineData(StatusCode.InvalidArgument, "Failure", "Info", "NotApplicable", ErrorType.Failure, ErrorSeverity.Info, ErrorRetryability.NotApplicable)]
    [InlineData(StatusCode.NotFound, "Validation", "Warning", "Transient", ErrorType.Validation, ErrorSeverity.Warning, ErrorRetryability.Transient)]
    [InlineData(StatusCode.AlreadyExists, "NotFound", "Error", "Permanent", ErrorType.NotFound, ErrorSeverity.Error, ErrorRetryability.Permanent)]
    [InlineData(StatusCode.Aborted, "Conflict", "Critical", "UnknownRetry", ErrorType.Conflict, ErrorSeverity.Critical, ErrorRetryability.NotApplicable)]
    [InlineData(StatusCode.FailedPrecondition, "Unauthorized", "UnknownSev", null, ErrorType.Unauthorized, ErrorSeverity.Error, ErrorRetryability.NotApplicable)]
    [InlineData(StatusCode.Unauthenticated, "Forbidden", null, null, ErrorType.Forbidden, ErrorSeverity.Error, ErrorRetryability.NotApplicable)]
    [InlineData(StatusCode.PermissionDenied, "Unavailable", null, null, ErrorType.Unavailable, ErrorSeverity.Error, ErrorRetryability.NotApplicable)]
    [InlineData(StatusCode.Unavailable, "Unexpected", null, null, ErrorType.Unexpected, ErrorSeverity.Error, ErrorRetryability.Transient)]
    [InlineData(StatusCode.DeadlineExceeded, "Domain", null, null, ErrorType.Domain, ErrorSeverity.Error, ErrorRetryability.Transient)]
    [InlineData(StatusCode.DataLoss, "Infrastructure", null, null, ErrorType.Infrastructure, ErrorSeverity.Error, ErrorRetryability.NotApplicable)]
    [InlineData(StatusCode.Internal, "Custom", null, null, ErrorType.Custom, ErrorSeverity.Error, ErrorRetryability.NotApplicable)]
    [InlineData(StatusCode.FailedPrecondition, null, null, null, ErrorType.Domain, ErrorSeverity.Error, ErrorRetryability.NotApplicable)]
    public void ToError_And_ToRpcException_CoverAllStatusTypeSeverityRetryabilityAndTrailerEncodingBranches(
        StatusCode statusCode,
        string? trailerType,
        string? trailerSeverity,
        string? trailerRetryability,
        ErrorType expectedType,
        ErrorSeverity expectedSeverity,
        ErrorRetryability expectedRetryability)
    {
        var trailers = new Metadata
        {
            { "error-code", "%u%Order.Code" },
            { "error-meta-baduri", "%u%%ZZ-malformed" },
            { "error-binary-bin", SampleBinaryBytes }
        };

        if (trailerType is not null) trailers.Add("error-type", trailerType);
        if (trailerSeverity is not null) trailers.Add("error-severity", trailerSeverity);
        if (trailerRetryability is not null) trailers.Add("error-retryability", trailerRetryability);

        var rpcEx = new RpcException(new Status(statusCode, "Detail line 1\r\nline 2"), trailers);
        var mapped = rpcEx.ToError();

        mapped.Code.Should().Be("Order.Code");
        mapped.Type.Should().Be(expectedType);
        mapped.Severity.Should().Be(expectedSeverity);
        mapped.Retryability.Should().Be(expectedRetryability);

        var richErr = Error.Custom(
            "Grpc.Test",
            "Line1\nLine2",
            expectedType,
            expectedSeverity,
            expectedRetryability,
            metadata: new Dictionary<string, object>
            {
                ["emptyVal"] = "",
                ["prefixedVal"] = "%u%literal",
                ["unicodeVal"] = "café",
                ["bad-bin"] = "ignored",
                ["apiKey"] = "redacted"
            });

        var roundtrippedEx = richErr.ToRpcException(includeMetadata: true);
        roundtrippedEx.Status.Detail.Should().NotContain("\n");
    }

    [Fact]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "CA2201:Do not raise reserved exception types", Justification = "Adversarial verification that fatal CLR exceptions are never swallowed by ResultServerInterceptor.")]
    public async System.Threading.Tasks.Task MalformedUriTrailer_NullTrailers_And_FatalExceptionsInInterceptor_AreCovered()
    {
        var badUriEx = new RpcException(
            new Status(StatusCode.InvalidArgument, "bad"),
            new Metadata { { "error-code", "%u% trailing%" } });
        badUriEx.ToError().Code.Should().Be(" trailing%");

        var nullTrailerEx = new RpcException(new Status(StatusCode.NotFound, "missing"));
        nullTrailerEx.ToError().Type.Should().Be(ErrorType.NotFound);

        var interceptor = new ResultServerInterceptor();
        var ctx = ResultServerInterceptorTests.TestServerCallContext.Create();

        // Parameterless ctor must redact exception messages AND omit metadata trailers
        var redactedEx = await Assert.ThrowsAsync<RpcException>(() =>
            interceptor.UnaryServerHandler<string, object>("req", ctx, static (_, _) => throw new System.InvalidOperationException("secret-ex-msg")));
        redactedEx.Status.Detail.Should().Be("An unexpected RPC server error occurred.");
        redactedEx.Trailers.Should().NotContain(t => t.Key.StartsWith("error-meta-", System.StringComparison.OrdinalIgnoreCase));

        var handlerMetaErr = Error.Failure("Rpc.Meta", "Failed").WithMetadata("tenant", "acme");
        var noMetaRpc = await Assert.ThrowsAsync<RpcException>(() =>
            interceptor.UnaryServerHandler<string, object>("req", ctx, (_, _) => System.Threading.Tasks.Task.FromResult<object>(Result.Failure(handlerMetaErr))));
        noMetaRpc.Trailers.Should().NotContain(t => t.Key == "error-meta-tenant");

        var interceptorWithDetailsAndMeta = new ResultServerInterceptor(includeExceptionDetails: true, includeMetadata: true);
        var detailedEx = await Assert.ThrowsAsync<RpcException>(() =>
            interceptorWithDetailsAndMeta.UnaryServerHandler<string, object>("req", ctx, static (_, _) => throw new System.InvalidOperationException("visible-ex-msg")));
        detailedEx.Status.Detail.Should().Be("visible-ex-msg");

        var withMetaRpc = await Assert.ThrowsAsync<RpcException>(() =>
            interceptorWithDetailsAndMeta.UnaryServerHandler<string, object>("req", ctx, (_, _) => System.Threading.Tasks.Task.FromResult<object>(Result.Failure(handlerMetaErr))));
        withMetaRpc.Trailers.Should().Contain(t => t.Key == "error-meta-tenant" && t.Value == "acme");

        var okOutcome = (Result)await interceptor.UnaryServerHandler<string, object>("req", ctx, static (_, _) => System.Threading.Tasks.Task.FromResult<object>(Result.Success()));
        okOutcome.IsSuccess.Should().BeTrue();

        // ToRpcException(includeMetadata: false) omits metadata, ToError handles trace-id fallback & blank meta key, ASCII boundary 0x20/0x7E
        var errWithAllSensitive = Error.Custom(
            "Sec.Keys",
            "Desc",
            ErrorType.Forbidden,
            metadata: new Dictionary<string, object>
            {
                ["password"] = "1",
                ["passwd"] = "1",
                ["pwd"] = "1",
                ["secret"] = "1",
                ["token"] = "1",
                ["apikey"] = "1",
                ["api_key"] = "1",
                ["api-key"] = "1",
                ["authorization"] = "1",
                ["connectionstring"] = "1",
                ["connection_string"] = "1",
                ["credential"] = "1",
                ["privatekey"] = "1",
                ["private_key"] = "1",
                ["boundary"] = " ~", // 0x20 space and 0x7E tilde must stay unencoded; 0x1F/0x7F must encode
                ["ctrlLow"] = "\u001f",
                ["ctrlHigh"] = "\u007f",
                ["my_pwd_ok"] = "keep"
            });
        var strippedRpc = errWithAllSensitive.ToRpcException(includeMetadata: false);
        strippedRpc.Trailers.Should().NotContain(t => t.Key.StartsWith("error-meta-", System.StringComparison.OrdinalIgnoreCase));

        var sensitiveFilteredRpc = errWithAllSensitive.ToRpcException(includeMetadata: true);
        sensitiveFilteredRpc.Trailers.Should().NotContain(t => t.Key.Contains("password") || t.Key.Contains("secret") || t.Key.Contains("token") || t.Key.Contains("api") || t.Key.Contains("auth") || t.Key.Contains("connection") || t.Key.Contains("credential") || t.Key.Contains("private") || t.Key == "error-meta-pwd");
        sensitiveFilteredRpc.Trailers.Should().Contain(t => t.Key == "error-meta-boundary" && t.Value == " ~");
        sensitiveFilteredRpc.Trailers.Should().Contain(t => t.Key == "error-meta-ctrllow" && t.Value.StartsWith("%u%"));
        sensitiveFilteredRpc.Trailers.Should().Contain(t => t.Key == "error-meta-ctrlhigh" && t.Value.StartsWith("%u%"));
        sensitiveFilteredRpc.Trailers.Should().Contain(t => t.Key == "error-meta-my_pwd_ok" && t.Value == "keep");

        var traceFallbackRpc = new RpcException(
            new Status(StatusCode.Unknown, ""),
            new Metadata { { "trace-id", "tr-999" }, { "error-meta-", "ignored" } });
        var traceMapped = traceFallbackRpc.ToError();
        traceMapped.Description.Should().Be("gRPC call failed.");
        traceMapped.TraceId.Should().Be("tr-999");
        traceMapped.Metadata.ContainsKey("").Should().BeFalse();

        Assert.Throws<System.ArgumentNullException>("error", () => ((Error)null!).ToRpcException(false));
        Assert.Throws<System.ArgumentNullException>("rpcException", () => ((RpcException)null!).ToError());

        await Assert.ThrowsAsync<System.BadImageFormatException>(() =>
            interceptor.UnaryServerHandler<string, object>("req", ctx, static (_, _) => throw new System.BadImageFormatException()));
        await Assert.ThrowsAsync<System.InvalidProgramException>(() =>
            interceptor.UnaryServerHandler<string, object>("req", ctx, static (_, _) => throw new System.InvalidProgramException()));
        await Assert.ThrowsAsync<System.AppDomainUnloadedException>(() =>
            interceptor.UnaryServerHandler<string, object>("req", ctx, static (_, _) => throw new System.AppDomainUnloadedException()));
        await Assert.ThrowsAsync<System.AccessViolationException>(() =>
            interceptor.UnaryServerHandler<string, object>("req", ctx, static (_, _) => throw new System.AccessViolationException()));
        await Assert.ThrowsAsync<System.OutOfMemoryException>(() =>
            interceptor.UnaryServerHandler<string, object>("req", ctx, static (_, _) => throw new System.OutOfMemoryException()));
    }
}
