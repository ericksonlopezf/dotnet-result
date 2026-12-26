// Copyright © Erickson Lopez. MIT License.
using AwesomeAssertions;
using Grpc.Core;
using Xunit;

namespace EricksonLopez.Result.Grpc.Tests;

public sealed class GrpcErrorMapperRemainingBranchTests
{
    private sealed class NullToStringObject
    {
        public override string? ToString() => null;
    }

    [Fact]
    public void ToRpcException_SanitizesEachLineBreakIndividually_And_EncodesEmptyMetadataValue()
    {
        var crErr = Error.Failure("G.Cr", "line1\rline2")
            .WithMetadata("emptyKey", string.Empty)
            .WithMetadata("nullStr", new NullToStringObject());
        var crEx = crErr.ToRpcException(includeMetadata: true);
        crEx.Status.Detail.Should().Be("line1 line2");
        crEx.Trailers.GetValue("error-meta-emptykey").Should().Be(string.Empty);
        crEx.Trailers.GetValue("error-meta-nullstr").Should().Be(string.Empty);

        var lfErr = Error.Failure("G.Lf", "line1\nline2");
        lfErr.ToRpcException().Status.Detail.Should().Be("line1 line2");

        var nulErr = Error.Failure("G.Nul", "line1\0line2");
        nulErr.ToRpcException().Status.Detail.Should().Be("line1 line2");

        // Control char followed by non-control preserves non-control characters cleanly
        var mixedErr = Error.Failure("G.Mix", "ab\rcd");
        mixedErr.ToRpcException().Status.Detail.Should().Be("ab cd");

        // Clean detail must avoid StringBuilder allocation and preserve exact string reference
        string cleanDetail = "clean detail";
        var cleanErr = Error.Failure("G.Clean", cleanDetail);
        Assert.Same(cleanDetail, cleanErr.ToRpcException().Status.Detail);

        // Non-ASCII followed by regular ASCII verifies EncodeTrailerValue early-break stops checking after first non-ASCII
        var nonAsciiMeta = Error.Failure("G.Meta", "desc").WithMetadata("note", "\u00E9plain");
        var metaEx = nonAsciiMeta.ToRpcException(includeMetadata: true);
        metaEx.Trailers.GetValue("error-meta-note").Should().StartWith("%u%");
    }

    [Fact]
    public void ToError_CoversPrecedenceBinaryEntriesMalformedEncodingEmptyValuesAndEnumMappings()
    {
        var trailers = new Metadata
        {
            { "error-code", "G.Full" },
            { "error-type", "Conflict" },
            { "error-retryability", "NotApplicable" },
            { "error-traceid", "primary-trace" },
            { "trace-id", "fallback-trace" },
            new Metadata.Entry("error-meta-raw-bin", new byte[] { 1, 2, 3 }),
            { "error-meta-empty", string.Empty },
            { "error-meta-bad", "%u%%ZZ" }
        };

        var rpc = new RpcException(new Status(StatusCode.Unavailable, "Detail"), trailers);
        var mapped = rpc.ToError();

        mapped.Type.Should().Be(ErrorType.Conflict);
        mapped.Retryability.Should().Be(ErrorRetryability.NotApplicable);
        mapped.TraceId.Should().Be("primary-trace");
        mapped.Metadata["empty"].Should().Be(string.Empty);
        mapped.Metadata["bad"].Should().Be("%ZZ");

        var infraTrailers = new Metadata
        {
            { "error-type", "Infrastructure" }
        };
        var infraErr = new RpcException(new Status(StatusCode.InvalidArgument, "D"), infraTrailers).ToError();
        infraErr.Type.Should().Be(ErrorType.Infrastructure);
    }
}
