// Copyright © Erickson Lopez. MIT License.
using System;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Polly.CircuitBreaker;
using Xunit;

namespace EricksonLopez.Result.AspNetCore.Tests;

public sealed class ProblemDetailsExceptionHandlerTests
{
    private sealed class FakeHostEnvironment(string environmentName) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = environmentName;
        public string ApplicationName { get; set; } = "TestApp";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private sealed class StartedResponseFeature : HttpResponseFeature
    {
        public override bool HasStarted => true;
    }

    [Fact]
    public async Task TryHandleAsync_WhenBrokenCircuitException_Returns503WithRetryAfter()
    {
        var handler = new ProblemDetailsExceptionHandler(
            new FakeHostEnvironment(Environments.Production),
            NullLogger<ProblemDetailsExceptionHandler>.Instance);

        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();
        context.Request.Method = "POST";
        context.Request.Path = "/api/v1/sales";
        context.Request.Headers["X-Correlation-ID"] = "corr-123";

        bool handled = await handler.TryHandleAsync(context, new BrokenCircuitException("Circuit open"), CancellationToken.None);

        Assert.True(handled);
        Assert.Equal(StatusCodes.Status503ServiceUnavailable, context.Response.StatusCode);
        Assert.Equal("30", context.Response.Headers["Retry-After"].ToString());

        context.Response.Body.Position = 0;
        using var doc = await JsonDocument.ParseAsync(context.Response.Body);
        Assert.Equal(503, doc.RootElement.GetProperty("status").GetInt32());
        Assert.Equal("corr-123", doc.RootElement.GetProperty("correlationId").GetString());
    }

    [Fact]
    public async Task TryHandleAsync_InStagingAndProduction_RedactsInternalExceptionMessage()
    {
        var handler = new ProblemDetailsExceptionHandler(
            new FakeHostEnvironment(Environments.Staging),
            NullLogger<ProblemDetailsExceptionHandler>.Instance);

        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        bool handled = await handler.TryHandleAsync(
            context,
            new InvalidOperationException("SECRET_CONNECTION_STRING_LEAK"),
            CancellationToken.None);

        Assert.True(handled);
        Assert.Equal(StatusCodes.Status500InternalServerError, context.Response.StatusCode);

        context.Response.Body.Position = 0;
        string json = await new StreamReader(context.Response.Body).ReadToEndAsync();
        Assert.DoesNotContain("SECRET_CONNECTION_STRING_LEAK", json, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TryHandleAsync_WhenBadHttpRequest413_Maps413PayloadTooLarge()
    {
        var handler = new ProblemDetailsExceptionHandler(
            new FakeHostEnvironment(Environments.Production),
            NullLogger<ProblemDetailsExceptionHandler>.Instance);

        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        bool handled = await handler.TryHandleAsync(
            context,
            new BadHttpRequestException("Body too large", StatusCodes.Status413RequestEntityTooLarge),
            CancellationToken.None);

        Assert.True(handled);
        Assert.Equal(StatusCodes.Status413RequestEntityTooLarge, context.Response.StatusCode);
    }

    [Fact]
    public async Task TryHandleAsync_WhenResponseAlreadyStarted_ReturnsFalseSafely()
    {
        var handler = new ProblemDetailsExceptionHandler(
            new FakeHostEnvironment(Environments.Production),
            NullLogger<ProblemDetailsExceptionHandler>.Instance);

        var features = new FeatureCollection();
        features.Set<IHttpResponseFeature>(new StartedResponseFeature());
        features.Set<IHttpRequestFeature>(new HttpRequestFeature());
        var context = new DefaultHttpContext(features);

        bool handled = await handler.TryHandleAsync(context, new InvalidOperationException("Boom"), CancellationToken.None);

        Assert.False(handled);
    }

    [Fact]
    public async Task TryHandleAsync_HonorsIncludeTraceId_RejectsForgedCorrelationId_AndSanitizesLogPath()
    {
        var handlerDefault = new ProblemDetailsExceptionHandler(
            new FakeHostEnvironment(Environments.Production),
            NullLogger<ProblemDetailsExceptionHandler>.Instance,
            Microsoft.Extensions.Options.Options.Create(new ResultHttpOptions { IncludeTraceId = false }));

        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();
        context.Request.Method = "GET";
        context.Request.Path = "/api/orders\r\nFAKE_LOG_ENTRY";
        context.Request.Headers["X-Correlation-ID"] = "bad\r\nheader";

        bool handled = await handlerDefault.TryHandleAsync(context, new InvalidOperationException("Boom"), CancellationToken.None);
        Assert.True(handled);

        context.Response.Body.Position = 0;
        using var doc = await JsonDocument.ParseAsync(context.Response.Body);
        Assert.False(doc.RootElement.TryGetProperty("traceId", out _));
        Assert.False(doc.RootElement.TryGetProperty("correlationId", out _));
        Assert.DoesNotContain("\n", doc.RootElement.GetProperty("instance").GetString() ?? string.Empty, StringComparison.Ordinal);

        var handlerWithTrace = new ProblemDetailsExceptionHandler(
            new FakeHostEnvironment(Environments.Production),
            NullLogger<ProblemDetailsExceptionHandler>.Instance,
            Microsoft.Extensions.Options.Options.Create(new ResultHttpOptions { IncludeTraceId = true }));
        var context2 = new DefaultHttpContext { TraceIdentifier = "trace-xyz" };
        context2.Response.Body = new MemoryStream();
        await handlerWithTrace.TryHandleAsync(context2, new InvalidOperationException("Boom"), CancellationToken.None);
        context2.Response.Body.Position = 0;
        using var doc2 = await JsonDocument.ParseAsync(context2.Response.Body);
        Assert.True(doc2.RootElement.TryGetProperty("traceId", out _));
    }
}
