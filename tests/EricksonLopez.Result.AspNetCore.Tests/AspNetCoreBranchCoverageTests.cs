// Copyright © Erickson Lopez. MIT License.
using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace EricksonLopez.Result.AspNetCore.Tests;

public sealed class AspNetCoreBranchCoverageTests
{
    private sealed class StubHostEnvironment(string environmentName) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = environmentName;
        public string ApplicationName { get; set; } = "TestApp";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private sealed class AbortingStream : Stream
    {
        public override bool CanRead => false;
        public override bool CanSeek => false;
        public override bool CanWrite => true;
        public override long Length => 0;
        public override long Position { get => 0; set { } }
        public override void Flush() { }
        public override int Read(byte[] buffer, int offset, int count) => 0;
        public override long Seek(long offset, SeekOrigin origin) => 0;
        public override void SetLength(long value) { }
        public override void Write(byte[] buffer, int offset, int count) => throw new OperationCanceledException("aborted");
        public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
            => ValueTask.FromException(new OperationCanceledException(cancellationToken));
    }

    [Fact]
    public void BuildProblemDetailsObject_CoversInnerErrors_CorrelationId_ReservedMetadataPrefixing_And_AboutBlank()
    {
        var child = Error.Validation("Field.Required", "Email is required");
        var parent = Error.Custom(
                "Order.Invalid",
                "Order validation failed",
                ErrorType.Validation,
                metadata: new System.Collections.Generic.Dictionary<string, object>
                {
                    ["errorCode"] = "shadowed-code",
                    ["tenantId"] = "t-42",
                    ["apiSecret"] = "top-secret"
                },
                innerErrors: new[] { child })
            .WithCorrelationId("corr-safe_01");

        var opts = new ResultHttpOptions
        {
            IncludeDescription = true,
            IncludeTraceId = true,
            IncludeCorrelationId = true,
            IncludeMetadata = true,
            TypeUriBase = "about:blank"
        };

        var pd = ResultHttpExtensions.BuildProblemDetailsObject(in parent, opts, out int status);
        status.Should().Be(StatusCodes.Status400BadRequest);
        pd.Type.Should().Be("about:blank");
        pd.Extensions["correlationId"].Should().Be("corr-safe_01");
        pd.Extensions.ContainsKey("errors").Should().BeTrue();
        pd.Extensions["meta.errorCode"].Should().Be("shadowed-code");
        pd.Extensions["tenantId"].Should().Be("t-42");
        pd.Extensions.ContainsKey("apiSecret").Should().BeFalse();

        // Also cover IncludeDescription = false on InnerErrors + unfrozen ConfigureAllowedMetadataKey + unsafe CorrelationId
        var redactedOpts = new ResultHttpOptions { IncludeDescription = false };
        redactedOpts.ConfigureAllowedMetadataKey("tenantId");
        redactedOpts.ShouldIncludeMetadataKey("tenantId").Should().BeTrue();
        redactedOpts.ShouldIncludeMetadataKey(" ").Should().BeFalse();
        ResultHttpOptions.IsSafeCorrelationId("Az09._:-").Should().BeTrue();
        ResultHttpOptions.IsSafeCorrelationId("bad/slash").Should().BeFalse();
        var pdRedacted = ResultHttpExtensions.BuildProblemDetailsObject(in parent, redactedOpts, out _);
        pdRedacted.Extensions.ContainsKey("errors").Should().BeTrue();
    }

    [Theory]
    [InlineData(StatusCodes.Status400BadRequest)]
    [InlineData(StatusCodes.Status403Forbidden)]
    [InlineData(StatusCodes.Status404NotFound)]
    [InlineData(StatusCodes.Status409Conflict)]
    [InlineData(StatusCodes.Status413RequestEntityTooLarge)]
    [InlineData(StatusCodes.Status422UnprocessableEntity)]
    [InlineData(StatusCodes.Status429TooManyRequests)]
    public async Task ProblemDetailsExceptionHandler_CoversStatusMappings_CustomTypeUri_And_ClientAbortCatch(int badHttpStatus)
    {
        var customOpts = Options.Create(new ResultHttpOptions
        {
            IncludeDescription = true,
            TypeUriBase = "https://errors.example.com/rfc#"
        });
        var handlerCustom = new ProblemDetailsExceptionHandler(
            new StubHostEnvironment(Environments.Production),
            NullLogger<ProblemDetailsExceptionHandler>.Instance,
            customOpts);

        var ctx1 = new DefaultHttpContext();
        ctx1.Response.Body = new MemoryStream();
        var services = new ServiceCollection().AddLogging().BuildServiceProvider();
        ctx1.RequestServices = services;

        bool handled1 = await handlerCustom.TryHandleAsync(
            ctx1,
            new BadHttpRequestException("Bad\r\nInput", badHttpStatus),
            CancellationToken.None);
        handled1.Should().BeTrue();
        ctx1.Response.StatusCode.Should().Be(badHttpStatus);

        // Also cover Default TypeUriBase ("about:blank" -> GetRfc9110TypeUri switch) for each status code
        var defaultOpts = Options.Create(new ResultHttpOptions { TypeUriBase = "about:blank" });
        var handlerDefault = new ProblemDetailsExceptionHandler(
            new StubHostEnvironment(Environments.Development),
            NullLogger<ProblemDetailsExceptionHandler>.Instance,
            defaultOpts);

        var ctx2 = new DefaultHttpContext();
        ctx2.Response.Body = new MemoryStream();
        ctx2.RequestServices = services;
        await handlerDefault.TryHandleAsync(
            ctx2,
            new BadHttpRequestException("BadInput", badHttpStatus),
            CancellationToken.None);
        ctx2.Response.StatusCode.Should().Be(badHttpStatus);

        // Client abort during body write hits `catch (OperationCanceledException) when (httpContext.RequestAborted.IsCancellationRequested)`
        using var abortCts = new CancellationTokenSource();
        await abortCts.CancelAsync();
        var abortCtx = new DefaultHttpContext { RequestAborted = abortCts.Token, RequestServices = services };
        abortCtx.Response.Body = new AbortingStream();

        bool handledAbort = await handlerDefault.TryHandleAsync(abortCtx, new UnauthorizedAccessException("denied"), abortCts.Token);
        handledAbort.Should().BeTrue();
    }
}
