// Copyright © Erickson Lopez. MIT License.
using System;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Polly.Timeout;
using Xunit;

namespace EricksonLopez.Result.AspNetCore.Tests;

public sealed class ErrorHttpMetadataAndHandlerBranchTests
{
    private sealed class FakeEnv(string envName) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = envName;
        public string ApplicationName { get; set; } = "App";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private sealed class DisposedStream : MemoryStream
    {
        public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
            => throw new ObjectDisposedException(nameof(DisposedStream));
    }

    [Fact]
    public void ErrorHttpMetadataExtensions_CoversAllConversionsAndNullBranches()
    {
        Assert.Throws<ArgumentNullException>(() => ErrorHttpMetadataExtensions.GetHttpStatus(null!));
        Assert.Throws<ArgumentNullException>(() => ErrorHttpMetadataExtensions.WithHttpStatus((Error)null!, 400));

        var plain = Error.Failure("E", "D");
        Assert.Null(plain.GetHttpStatus());
        Assert.Same(plain, plain.WithHttpStatus(null));

        var withInt = plain.WithHttpStatus(429);
        Assert.Equal(429, withInt.GetHttpStatus());

        var withLong = plain.WithMetadata(ErrorHttpMetadataExtensions.HttpStatusMetadataKey, 503L);
        Assert.Equal(503, withLong.GetHttpStatus());

        var withOverflowLong = plain.WithMetadata(ErrorHttpMetadataExtensions.HttpStatusMetadataKey, (long)int.MaxValue + 10L);
        Assert.Null(withOverflowLong.GetHttpStatus());

        var withString = plain.WithMetadata(ErrorHttpMetadataExtensions.HttpStatusMetadataKey, "418");
        Assert.Equal(418, withString.GetHttpStatus());

        var withInvalidString = plain.WithMetadata(ErrorHttpMetadataExtensions.HttpStatusMetadataKey, "not-an-int");
        Assert.Null(withInvalidString.GetHttpStatus());

        var withOtherObj = plain.WithMetadata(ErrorHttpMetadataExtensions.HttpStatusMetadataKey, true);
        Assert.Null(withOtherObj.GetHttpStatus());

        var builtWithStatus = Error.Create("E.B", "Builder").WithHttpStatus(422).Build();
        Assert.Equal(422, builtWithStatus.GetHttpStatus());

        var builtWithoutStatus = Error.Create("E.B2", "Builder").WithCategory("Auth").WithHttpStatus(null).Build();
        Assert.Null(builtWithoutStatus.GetHttpStatus());
        Assert.Equal("Auth", builtWithoutStatus.Category);
    }

    [Fact]
    public async Task ProblemDetailsExceptionHandler_CoversAllClassificationAndOptionBranches()
    {
        // 1. Client-aborted request -> 499
        var prodHandler = new ProblemDetailsExceptionHandler(
            new FakeEnv(Environments.Production),
            NullLogger<ProblemDetailsExceptionHandler>.Instance);

        using var cts = new CancellationTokenSource();
        cts.Cancel();
        var abortedCtx = new DefaultHttpContext { RequestAborted = cts.Token };
        Assert.True(await prodHandler.TryHandleAsync(abortedCtx, new OperationCanceledException(cts.Token), CancellationToken.None));
        Assert.Equal(499, abortedCtx.Response.StatusCode);

        // 2. BadHttpRequestException (400 & out-of-range status) + UnauthorizedAccessException in Dev vs Prod + custom TypeUriBase
        var customOpts = Options.Create(new ResultHttpOptions
        {
            IncludeDescription = false,
            IncludeCorrelationId = false,
            TypeUriBase = "https://errors.example.com/rfc#"
        });
        var devHandler = new ProblemDetailsExceptionHandler(
            new FakeEnv(Environments.Development),
            NullLogger<ProblemDetailsExceptionHandler>.Instance,
            customOpts);

        foreach (Exception ex in new Exception[]
        {
            new BadHttpRequestException("Malformed\r\nJSON", 400),
            new BadHttpRequestException("Out-of-range status", 500),
            new UnauthorizedAccessException("Token\nexpired"),
            new InvalidOperationException("Wrapped timeout", new TimeoutRejectedException("inner timeout"))
        })
        {
            var ctx = new DefaultHttpContext();
            ctx.Response.Body = new MemoryStream();
            ctx.Request.Method = "POST";
            ctx.Request.Headers["X-Correlation-ID"] = "corr-should-be-suppressed";
            Assert.True(await devHandler.TryHandleAsync(ctx, ex, CancellationToken.None));
            ctx.Response.Body.Position = 0;
            using var doc = await JsonDocument.ParseAsync(ctx.Response.Body);
            Assert.StartsWith("https://errors.example.com/rfc#", doc.RootElement.GetProperty("type").GetString());
            Assert.False(doc.RootElement.TryGetProperty("correlationId", out _));
        }

        // 3. Prod redaction for BadHttpRequestException and UnauthorizedAccessException + multi-header X-Correlation-ID rejection
        foreach (Exception ex in new Exception[]
        {
            new BadHttpRequestException("Internal Kestrel detail", 400),
            new UnauthorizedAccessException("Internal auth detail")
        })
        {
            var ctx = new DefaultHttpContext();
            ctx.Response.Body = new MemoryStream();
            ctx.Request.Headers.Append("X-Correlation-ID", "c1");
            ctx.Request.Headers.Append("X-Correlation-ID", "c2");
            Assert.True(await prodHandler.TryHandleAsync(ctx, ex, CancellationToken.None));
            ctx.Response.Body.Position = 0;
            using var doc = await JsonDocument.ParseAsync(ctx.Response.Body);
            Assert.DoesNotContain("Internal", doc.RootElement.GetProperty("detail").GetString() ?? string.Empty);
            Assert.False(doc.RootElement.TryGetProperty("correlationId", out _));
        }

        // 4. Disposed stream safety
        var disposedCtx = new DefaultHttpContext();
        disposedCtx.Response.Body = new DisposedStream();
        Assert.True(await prodHandler.TryHandleAsync(disposedCtx, new InvalidOperationException("Boom"), CancellationToken.None));
    }

    [Fact]
    public void ResultHttpOptions_And_ResultMvcExtensions_CoverAllNewBranches()
    {
        var opts = new ResultHttpOptions
        {
            DefaultSuccessStatusCode = StatusCodes.Status200OK,
            IncludeMetadata = false,
            IncludeCorrelationId = false
        };
        Assert.Throws<ArgumentException>(() => opts.ConfigureAllowedMetadataKey("   "));
        opts.ConfigureAllowedMetadataKey("safeKey");

        Assert.IsType<OkResult>(Result.Success().ToActionResult(opts));
        Assert.IsType<StatusCodeResult>(Result.Success().ToActionResult(new ResultHttpOptions { DefaultSuccessStatusCode = StatusCodes.Status202Accepted }));
        Assert.Throws<InvalidOperationException>(() => default(Result).ToActionResult());
        Assert.Throws<InvalidOperationException>(() => default(Result<int>).ToActionResult());

        var err = Error.Validation("V", "D")
            .WithCorrelationId("corr-1")
            .WithMetadata("safeKey", "visible")
            .WithMetadata("otherKey", "hidden");
        var actionRes = Assert.IsType<ObjectResult>(Result.Failure(err).ToActionResult(opts));
        Assert.Contains("application/problem+json", actionRes.ContentTypes);
        var pd = Assert.IsType<ProblemDetails>(actionRes.Value);
        Assert.True(pd.Extensions.ContainsKey("safeKey"));
        Assert.False(pd.Extensions.ContainsKey("otherKey"));
        Assert.False(pd.Extensions.ContainsKey("correlationId"));

        // Post-freeze guards on new options
        Assert.Throws<InvalidOperationException>(() => opts.IncludeMetadata = true);
        Assert.Throws<InvalidOperationException>(() => opts.IncludeCorrelationId = true);
        Assert.Throws<InvalidOperationException>(() => opts.ConfigureAllowedMetadataKey("lateKey"));
    }
}
