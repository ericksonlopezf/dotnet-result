// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Polly.CircuitBreaker;
using Polly.Timeout;
using Xunit;

namespace EricksonLopez.Result.AspNetCore.Tests;

public sealed class AspNetCoreComprehensiveBranchTests
{
    private sealed class StubHostEnvironment(string envName) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = envName;
        public string ApplicationName { get; set; } = "TestApp";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private sealed class CapturingLogger<T> : ILogger<T>
    {
        public List<(LogLevel Level, EventId EventId, string Message, Exception? Exception)> Entries { get; } = [];
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            => Entries.Add((logLevel, eventId, formatter(state, exception), exception));
    }

    private sealed class StartedResponseFeature : HttpResponseFeature
    {
        public override bool HasStarted => true;
    }

    private sealed class CustomFormattable(decimal value) : IFormattable
    {
        public string ToString(string? format, IFormatProvider? formatProvider)
            => value.ToString("F2", formatProvider);
    }

    private sealed class PlainObject(string tag)
    {
        public override string ToString() => tag;
    }

    private sealed class FakeEndpointConventionBuilder : IEndpointConventionBuilder
    {
        public List<Action<EndpointBuilder>> Conventions { get; } = [];
        public void Add(Action<EndpointBuilder> convention) => Conventions.Add(convention);
        public void Finally(Action<EndpointBuilder> finalConvention) => Conventions.Add(finalConvention);
    }

    private sealed class FakeEndpointBuilder : EndpointBuilder
    {
        public override Endpoint Build() => new(_ => Task.CompletedTask, new EndpointMetadataCollection(Metadata), DisplayName);
    }

    private sealed class StubProducesMetadata(Type? type) : IProducesResponseTypeMetadata
    {
        public Type? Type { get; } = type;
        public int StatusCode => StatusCodes.Status200OK;
        public IEnumerable<string> ContentTypes => ["application/json"];
    }

    [Theory]
    [InlineData(400, "15.5.1", "Bad Request")]
    [InlineData(401, "15.5.2", "Unauthorized")]
    [InlineData(402, "15.5.3", "Payment Required")]
    [InlineData(403, "15.5.4", "Forbidden")]
    [InlineData(404, "15.5.5", "Not Found")]
    [InlineData(405, "15.5.6", "Method Not Allowed")]
    [InlineData(406, "15.5.7", "Not Acceptable")]
    [InlineData(407, "15.5.8", "Client Error")]
    [InlineData(408, "15.5.9", "Request Timeout")]
    [InlineData(409, "15.5.10", "Conflict")]
    [InlineData(410, "15.5.11", "Gone")]
    [InlineData(411, "15.5.12", "Client Error")]
    [InlineData(412, "15.5.13", "Precondition Failed")]
    [InlineData(413, "15.5.14", "Content Too Large")]
    [InlineData(414, "15.5.15", "Client Error")]
    [InlineData(415, "15.5.16", "Unsupported Media Type")]
    [InlineData(416, "15.5.17", "Client Error")]
    [InlineData(417, "15.5.18", "Client Error")]
    [InlineData(418, "15.5", "Client Error")]
    [InlineData(422, "15.5.21", "Unprocessable Content")]
    [InlineData(426, "15.5.22", "Client Error")]
    [InlineData(428, "15.5.25", "Client Error")]
    [InlineData(429, "15.5.26", "Too Many Requests")]
    [InlineData(431, "15.5.28", "Client Error")]
    [InlineData(451, "15.5.30", "Client Error")]
    [InlineData(499, "15.5", "Client Error")]
    [InlineData(500, "15.6.1", "Internal Server Error")]
    [InlineData(501, "15.6.2", "Not Implemented")]
    [InlineData(502, "15.6.3", "Bad Gateway")]
    [InlineData(503, "15.6.4", "Service Unavailable")]
    [InlineData(504, "15.6.5", "Gateway Timeout")]
    [InlineData(505, "15.6.6", "Internal Server Error")]
    [InlineData(599, "15.6", "Internal Server Error")]
    [InlineData(300, "15", "Error")]
    public void BuildProblemDetailsObject_CoversAllRfcSectionsAndCanonicalTitles(
        int statusCode,
        string expectedSection,
        string expectedCanonicalTitle)
    {
        var optsUri = new ResultHttpOptions { TypeUriBase = "https://err.example/rfc#" };
        optsUri.ConfigureStatusCode(ErrorType.Custom, statusCode);
        var error = Error.Custom("C.1", "Desc", ErrorType.Custom);

        var pdUri = ResultHttpExtensions.BuildProblemDetailsObject(in error, optsUri, out var resolvedStatus);
        resolvedStatus.Should().Be(statusCode);
        pdUri.Type.Should().Be($"https://err.example/rfc#{expectedSection}");
        pdUri.Title.Should().Be("Application Error");

        var optsBlank = new ResultHttpOptions { TypeUriBase = "about:blank" };
        optsBlank.ConfigureStatusCode(ErrorType.Custom, statusCode);
        var pdBlank = ResultHttpExtensions.BuildProblemDetailsObject(in error, optsBlank, out _);
        pdBlank.Type.Should().Be("about:blank");
        pdBlank.Title.Should().Be(expectedCanonicalTitle);
    }

    [Theory]
    [InlineData(ErrorType.Failure, 500, "Internal Server Error")]
    [InlineData(ErrorType.Failure, 400, "Operation Failed")]
    [InlineData(ErrorType.Validation, 400, "Validation Error")]
    [InlineData(ErrorType.NotFound, 404, "Not Found")]
    [InlineData(ErrorType.Conflict, 409, "Conflict")]
    [InlineData(ErrorType.Unauthorized, 401, "Unauthorized")]
    [InlineData(ErrorType.Forbidden, 403, "Forbidden")]
    [InlineData(ErrorType.Unavailable, 503, "Service Unavailable")]
    [InlineData(ErrorType.Unexpected, 500, "Internal Server Error")]
    [InlineData(ErrorType.Domain, 422, "Domain Rule Violation")]
    [InlineData(ErrorType.Infrastructure, 500, "Infrastructure Error")]
    [InlineData(ErrorType.Custom, 500, "Application Error")]
    [InlineData((ErrorType)250, 500, "Operation Failed")]
    public void BuildProblemDetailsObject_CoversAllDescriptiveTitlesAndOverrides(
        ErrorType errorType,
        int statusCode,
        string expectedTitle)
    {
        var opts = new ResultHttpOptions { TypeUriBase = "https://err.example/rfc#" };
        opts.ConfigureStatusCode(errorType, statusCode);
        var err = Error.Custom("E.1", "Desc", errorType);

        var pd = ResultHttpExtensions.BuildProblemDetailsObject(in err, opts, out var actualStatus);
        actualStatus.Should().Be(statusCode);
        pd.Title.Should().Be(expectedTitle);

        var overrideOpts = new ResultHttpOptions { TypeUriBase = "https://err.example/rfc#" };
        overrideOpts.ConfigureTitleOverride(errorType, "Custom Override Title");
        var pdOverride = ResultHttpExtensions.BuildProblemDetailsObject(in err, overrideOpts, out _);
        pdOverride.Title.Should().Be("Custom Override Title");
    }

    [Fact]
    public void ToProblemDetails_And_ToHttpResult_CoverSuccessCodesAndGuards()
    {
        Assert.Throws<InvalidOperationException>(() => default(Result).ToProblemDetails());
        Assert.Throws<InvalidOperationException>(() => default(Result<int>).ToProblemDetails());
        Assert.Throws<InvalidOperationException>(() => Result.Success().ToProblemDetails());
        Assert.Throws<InvalidOperationException>(() => Result.Success(42).ToProblemDetails());

        Result.Success().ToHttpResult(new ResultHttpOptions { DefaultSuccessStatusCode = StatusCodes.Status200OK }).Should().BeOfType<Ok>();
        Result.Success().ToHttpResult(new ResultHttpOptions { DefaultSuccessStatusCode = StatusCodes.Status201Created }).Should().BeOfType<Created>();
        Result.Success().ToHttpResult(new ResultHttpOptions { DefaultSuccessStatusCode = StatusCodes.Status202Accepted }).Should().BeOfType<Accepted>();
        Result.Success().ToHttpResult(new ResultHttpOptions { DefaultSuccessStatusCode = StatusCodes.Status204NoContent }).Should().BeOfType<NoContent>();
        var custom205 = Result.Success().ToHttpResult(new ResultHttpOptions { DefaultSuccessStatusCode = StatusCodes.Status205ResetContent }).Should().BeOfType<StatusCodeHttpResult>().Subject;
        custom205.StatusCode.Should().Be(StatusCodes.Status205ResetContent);

        var okT = Result.Success(7).ToHttpResult().Should().BeOfType<Ok<int>>().Subject;
        okT.Value.Should().Be(7);

        var failRes = Result.Failure(Error.NotFound("NF", "Missing")).ToProblemDetails().Should().BeOfType<ProblemHttpResult>().Subject;
        failRes.StatusCode.Should().Be(StatusCodes.Status404NotFound);
    }

    [Fact]
    public void SerializeMetadataValue_HandlesReservedCollisionsDepthLimitDictionariesCollectionsFormattablesAndNull()
    {
        var nested5 = new List<object?> { new List<object?> { new List<object?> { new List<object?> { new List<object?> { "too-deep" } } } } };
        var metadata = new Dictionary<string, object>
        {
            ["errorCode"] = "x1",
            ["severity"] = "x2",
            ["retryability"] = "x3",
            ["errors"] = "x4",
            ["traceId"] = "x5",
            ["correlationId"] = "x6",
            ["dict"] = new Dictionary<string, object?> { ["k"] = 123, ["n"] = null },
            ["list"] = new object?[] { "a", null, new CustomFormattable(12.34m), new PlainObject("plain-obj") },
            ["deep"] = nested5
        };

        var err = Error.Custom("M.1", "Meta", ErrorType.Validation, metadata: metadata);
        var opts = new ResultHttpOptions { IncludeMetadata = true };
        var pd = ResultHttpExtensions.BuildProblemDetailsObject(in err, opts, out _);

        pd.Extensions["meta.errorCode"].Should().Be("x1");
        pd.Extensions["meta.severity"].Should().Be("x2");
        pd.Extensions["meta.retryability"].Should().Be("x3");
        pd.Extensions["meta.errors"].Should().Be("x4");
        pd.Extensions["meta.traceId"].Should().Be("x5");
        pd.Extensions["meta.correlationId"].Should().Be("x6");

        var dict = pd.Extensions["dict"].Should().BeOfType<Dictionary<string, object?>>().Subject;
        dict["k"].Should().Be(123);
        dict["n"].Should().BeNull();

        var list = pd.Extensions["list"].Should().BeOfType<List<object?>>().Subject;
        list[0].Should().Be("a");
        list[1].Should().BeNull();
        list[2].Should().Be(12.34m.ToString("F2", CultureInfo.InvariantCulture));
        list[3].Should().Be("plain-obj");

        var l1 = pd.Extensions["deep"].Should().BeOfType<List<object?>>().Subject;
        var l2 = l1[0].Should().BeOfType<List<object?>>().Subject;
        var l3 = l2[0].Should().BeOfType<List<object?>>().Subject;
        var l4 = l3[0].Should().BeOfType<List<object?>>().Subject;
        var l5 = l4[0].Should().BeOfType<List<object?>>().Subject;
        l5[0].Should().Be("[Depth Limit Exceeded]");
    }

    [Fact]
    public void EndpointRouteBuilderExtensions_ThrowOnNullBuilders_And_ProducesResultConventionFiltersResultMetadata()
    {
        Assert.Throws<ArgumentNullException>("builder", () => ResultEndpointRouteBuilderExtensions.AddResultEndpointFilter((RouteHandlerBuilder)null!));
        Assert.Throws<ArgumentNullException>("builder", () => ResultEndpointRouteBuilderExtensions.AddResultEndpointFilter((RouteGroupBuilder)null!));
        Assert.Throws<ArgumentNullException>("builder", () => ResultEndpointRouteBuilderExtensions.ProducesResult<string>((RouteHandlerBuilder)null!));
        Assert.Throws<ArgumentNullException>("builder", () => ResultEndpointRouteBuilderExtensions.ProducesResult<string>((RouteGroupBuilder)null!));
        Assert.Throws<ArgumentNullException>("builder", () => ResultEndpointRouteBuilderExtensions.ProducesResult<string>((IEndpointConventionBuilder)null!));

        var conventionBuilder = new FakeEndpointConventionBuilder();
        conventionBuilder.ProducesResult<string>(StatusCodes.Status201Created);
        conventionBuilder.Conventions.Should().ContainSingle();

        var ep = new FakeEndpointBuilder();
        ep.Metadata.Add(new StubProducesMetadata(typeof(Result)));
        ep.Metadata.Add(new StubProducesMetadata(typeof(Result<string>)));
        ep.Metadata.Add("keep-me");
        conventionBuilder.Conventions[0](ep);

        ep.Metadata.Should().Contain("keep-me");
        var produces = ep.Metadata.OfType<IProducesResponseTypeMetadata>().ToList();
        produces.Should().NotContain(p => p.Type == typeof(Result) || p.Type == typeof(Result<string>));
        produces.Should().Contain(p => p.Type == typeof(string) && p.StatusCode == StatusCodes.Status201Created);
        produces.Should().Contain(p => p.Type == typeof(ProblemDetails) && p.StatusCode == StatusCodes.Status400BadRequest);
    }

    [Fact]
    public async Task ProblemDetailsExceptionHandler_LogsAndMapsArgumentAndDomainExceptionsCleanly()
    {
        var logger = new CapturingLogger<ProblemDetailsExceptionHandler>();
        var handler = new ProblemDetailsExceptionHandler(
            new StubHostEnvironment(Environments.Development),
            logger,
            Options.Create(new ResultHttpOptions { IncludeDescription = true, IncludeTraceId = true, IncludeCorrelationId = true }));

        var ctx = new DefaultHttpContext { TraceIdentifier = "trace-001" };
        ctx.Response.Body = new MemoryStream();
        ctx.Request.Method = "DELETE";
        ctx.Request.Path = "/items/1";

        var handled = await handler.TryHandleAsync(ctx, new ArgumentException("bad arg"), CancellationToken.None);
        handled.Should().BeTrue();
        ctx.Response.StatusCode.Should().Be(StatusCodes.Status500InternalServerError);
        logger.Entries.Should().NotBeEmpty();

        ctx.Response.Body.Position = 0;
        using var doc = await JsonDocument.ParseAsync(ctx.Response.Body);
        doc.RootElement.GetProperty("detail").GetString().Should().Contain("bad arg");
        doc.RootElement.GetProperty("traceId").GetString().Should().Be("trace-001");
    }

    [Fact]
    public async Task ProblemDetailsExceptionHandler_CoversGuardsLoggingStatusCodesSanitizationAndRfcUris()
    {
        var logger = new CapturingLogger<ProblemDetailsExceptionHandler>();
        var prodEnv = new StubHostEnvironment(Environments.Production);
        var devEnv = new StubHostEnvironment(Environments.Development);

        Assert.Throws<ArgumentNullException>("environment", () => new ProblemDetailsExceptionHandler(null!, logger, null));
        Assert.Throws<ArgumentNullException>("logger", () => new ProblemDetailsExceptionHandler(prodEnv, null!, null));

        var prodHandler = new ProblemDetailsExceptionHandler(
            prodEnv,
            logger,
            Options.Create(new ResultHttpOptions { IncludeDescription = false, IncludeTraceId = true, IncludeCorrelationId = true }));
        var devHandler = new ProblemDetailsExceptionHandler(
            devEnv,
            logger,
            Options.Create(new ResultHttpOptions { IncludeDescription = false, IncludeTraceId = true, IncludeCorrelationId = true }));
        var includeDescProdHandler = new ProblemDetailsExceptionHandler(
            prodEnv,
            logger,
            Options.Create(new ResultHttpOptions { IncludeDescription = true, IncludeTraceId = true }));

        await Assert.ThrowsAsync<ArgumentNullException>("httpContext", async () => await prodHandler.TryHandleAsync(null!, new InvalidOperationException("x"), CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentNullException>("exception", async () => await prodHandler.TryHandleAsync(new DefaultHttpContext(), null!, CancellationToken.None));

        // HasStarted == true logs EventId 1 Warning and returns false
        var startedCtx = new DefaultHttpContext();
        startedCtx.Features.Set<IHttpResponseFeature>(new StartedResponseFeature());
        startedCtx.Request.Method = "GET";
        startedCtx.Request.Path = "/started";
        (await prodHandler.TryHandleAsync(startedCtx, new InvalidOperationException("late"), CancellationToken.None)).Should().BeFalse();
        logger.Entries.Should().Contain(e => e.Level == LogLevel.Warning && e.EventId.Id == 1 && e.Message == "Response has already started for GET /started; ProblemDetailsExceptionHandler cannot write an error payload.");

        // OCE without RequestAborted -> 500 (not 499); non-OCE with RequestAborted -> 500 (not 499)
        using var abortedCts = new CancellationTokenSource();
        abortedCts.Cancel();
        var nonAbortedOceCtx = new DefaultHttpContext { Request = { Method = "GET", Path = "/oce" }, Response = { Body = new MemoryStream() } };
        (await prodHandler.TryHandleAsync(nonAbortedOceCtx, new OperationCanceledException(), CancellationToken.None)).Should().BeTrue();
        nonAbortedOceCtx.Response.StatusCode.Should().Be(StatusCodes.Status500InternalServerError);

        var abortedOtherExCtx = new DefaultHttpContext { RequestAborted = abortedCts.Token, Request = { Method = "GET", Path = "/other" }, Response = { Body = new MemoryStream() } };
        (await prodHandler.TryHandleAsync(abortedOtherExCtx, new InvalidOperationException("not oce"), CancellationToken.None)).Should().BeTrue();
        abortedOtherExCtx.Response.StatusCode.Should().Be(StatusCodes.Status500InternalServerError);

        // Activity.Current == null -> TraceIdentifier fallback, empty path Instance == Method, Prod redaction & Error log (EventId 2)
        Activity? priorActivity = Activity.Current;
        Activity.Current = null;
        try
        {
            var errCtx = new DefaultHttpContext { TraceIdentifier = "http-trace-99", Request = { Method = "POST", Path = PathString.Empty }, Response = { Body = new MemoryStream() } };
            (await prodHandler.TryHandleAsync(errCtx, new InvalidOperationException("secret\nboom"), CancellationToken.None)).Should().BeTrue();
            errCtx.Response.StatusCode.Should().Be(500);
            errCtx.Response.ContentType.Should().Be("application/problem+json");
            logger.Entries.Should().Contain(e => e.Level == LogLevel.Error && e.EventId.Id == 2 && e.Message == "Unhandled exception mapped to HTTP 500 for POST .");
            errCtx.Response.Body.Position = 0;
            using var errDoc = await JsonDocument.ParseAsync(errCtx.Response.Body);
            errDoc.RootElement.GetProperty("title").GetString().Should().Be("Internal Server Error");
            errDoc.RootElement.GetProperty("detail").GetString().Should().Be("An unexpected error occurred. Please try again later.");
            errDoc.RootElement.GetProperty("instance").GetString().Should().Be("POST");
            errDoc.RootElement.GetProperty("traceId").GetString().Should().Be("http-trace-99");
            errDoc.RootElement.GetProperty("type").GetString().Should().Be("https://datatracker.ietf.org/doc/html/rfc9110#section-15.6.1");
        }
        finally
        {
            Activity.Current = priorActivity;
        }

        // IncludeDescription == true in Production exposes sanitized message
        var exposeCtx = new DefaultHttpContext { Request = { Method = "GET", Path = "/expose" }, Response = { Body = new MemoryStream() } };
        await includeDescProdHandler.TryHandleAsync(exposeCtx, new InvalidOperationException("line1\r\nline2"), CancellationToken.None);
        exposeCtx.Response.Body.Position = 0;
        using (var doc2 = await JsonDocument.ParseAsync(exposeCtx.Response.Body))
        {
            doc2.RootElement.GetProperty("detail").GetString().Should().Be("line1line2");
        }

        // BadHttpRequestException: 400 (prod redacted, Dev exposed+sanitized), 499 (clamped upper bound, Warning EventId 3), 500 (clamped to 400), 413 (Payload Too Large)
        var bad400Prod = new DefaultHttpContext { Request = { Method = "GET", Path = "/bad" }, Response = { Body = new MemoryStream() } };
        await prodHandler.TryHandleAsync(bad400Prod, new BadHttpRequestException("secret body", 400), CancellationToken.None);
        bad400Prod.Response.StatusCode.Should().Be(400);
        logger.Entries.Should().Contain(e => e.Level == LogLevel.Warning && e.EventId.Id == 3 && e.Message == "Request exception mapped to HTTP 400 for GET /bad.");
        bad400Prod.Response.Body.Position = 0;
        using (var d = await JsonDocument.ParseAsync(bad400Prod.Response.Body))
        {
            d.RootElement.GetProperty("title").GetString().Should().Be("Bad Request");
            d.RootElement.GetProperty("detail").GetString().Should().Be("The HTTP request was malformed or invalid.");
        }

        var bad499Dev = new DefaultHttpContext { Request = { Method = "PUT", Path = "/bad499" }, Response = { Body = new MemoryStream() } };
        await devHandler.TryHandleAsync(bad499Dev, new BadHttpRequestException("bad\tctrl", 499), CancellationToken.None);
        bad499Dev.Response.StatusCode.Should().Be(499);
        logger.Entries.Should().Contain(e => e.Level == LogLevel.Warning && e.EventId.Id == 3 && e.Message == "Request exception mapped to HTTP 499 for PUT /bad499.");
        bad499Dev.Response.Body.Position = 0;
        using (var d = await JsonDocument.ParseAsync(bad499Dev.Response.Body))
        {
            d.RootElement.GetProperty("detail").GetString().Should().Be("badctrl");
        }

        var bad500Prod = new DefaultHttpContext { Request = { Method = "GET", Path = "/bad500" }, Response = { Body = new MemoryStream() } };
        await prodHandler.TryHandleAsync(bad500Prod, new BadHttpRequestException("not 500", 500), CancellationToken.None);
        bad500Prod.Response.StatusCode.Should().Be(400);

        var bad413Prod = new DefaultHttpContext { Request = { Method = "POST", Path = "/upload" }, Response = { Body = new MemoryStream() } };
        await prodHandler.TryHandleAsync(bad413Prod, new BadHttpRequestException("big", 413), CancellationToken.None);
        bad413Prod.Response.StatusCode.Should().Be(413);
        bad413Prod.Response.Body.Position = 0;
        using (var d = await JsonDocument.ParseAsync(bad413Prod.Response.Body))
        {
            d.RootElement.GetProperty("title").GetString().Should().Be("Payload Too Large");
            d.RootElement.GetProperty("detail").GetString().Should().Be("The request payload exceeds the maximum configured size limit.");
            d.RootElement.GetProperty("type").GetString().Should().Be("https://datatracker.ietf.org/doc/html/rfc9110#section-15.5.14");
        }

        // UnauthorizedAccessException Prod vs Dev
        var unauthProd = new DefaultHttpContext { Request = { Method = "GET", Path = "/u1" }, Response = { Body = new MemoryStream() } };
        await prodHandler.TryHandleAsync(unauthProd, new UnauthorizedAccessException("token bad"), CancellationToken.None);
        unauthProd.Response.StatusCode.Should().Be(401);
        unauthProd.Response.Body.Position = 0;
        using (var d = await JsonDocument.ParseAsync(unauthProd.Response.Body))
        {
            d.RootElement.GetProperty("title").GetString().Should().Be("Unauthorized");
            d.RootElement.GetProperty("detail").GetString().Should().Be("Authentication is required to access this resource.");
        }

        var unauthDev = new DefaultHttpContext { Request = { Method = "GET", Path = "/u2" }, Response = { Body = new MemoryStream() } };
        await devHandler.TryHandleAsync(unauthDev, new UnauthorizedAccessException("bad\nclaim"), CancellationToken.None);
        unauthDev.Response.Body.Position = 0;
        using (var d = await JsonDocument.ParseAsync(unauthDev.Response.Body))
        {
            d.RootElement.GetProperty("detail").GetString().Should().Be("badclaim");
        }

        // TimeoutException / IsolatedCircuitException / TimeoutRejectedException (depth 31 vs 32) -> 503 vs 500
        var timeoutCtx = new DefaultHttpContext { Request = { Method = "GET", Path = "/to" }, Response = { Body = new MemoryStream() } };
        await prodHandler.TryHandleAsync(timeoutCtx, new TimeoutException("timed out"), CancellationToken.None);
        timeoutCtx.Response.StatusCode.Should().Be(503);
        timeoutCtx.Response.Headers["Retry-After"].ToString().Should().Be("30");
        timeoutCtx.Response.Body.Position = 0;
        using (var d = await JsonDocument.ParseAsync(timeoutCtx.Response.Body))
        {
            d.RootElement.GetProperty("title").GetString().Should().Be("Service Unavailable");
            d.RootElement.GetProperty("detail").GetString().Should().Be("The service is temporarily unavailable due to an upstream timeout or open circuit breaker. Please retry after the indicated interval.");
        }

        Exception depth31 = new TimeoutRejectedException("at31");
        for (int i = 0; i < 31; i++) depth31 = new InvalidOperationException("wrap", depth31);
        var ctx31 = new DefaultHttpContext { Request = { Method = "GET", Path = "/d31" }, Response = { Body = new MemoryStream() } };
        await prodHandler.TryHandleAsync(ctx31, depth31, CancellationToken.None);
        ctx31.Response.StatusCode.Should().Be(503);

        Exception depth32 = new IsolatedCircuitException("at32");
        for (int i = 0; i < 32; i++) depth32 = new InvalidOperationException("wrap", depth32);
        var ctx32 = new DefaultHttpContext { Request = { Method = "GET", Path = "/d32" }, Response = { Body = new MemoryStream() } };
        await prodHandler.TryHandleAsync(ctx32, depth32, CancellationToken.None);
        ctx32.Response.StatusCode.Should().Be(500);

        var isolatedCtx = new DefaultHttpContext { Request = { Method = "GET", Path = "/iso" }, Response = { Body = new MemoryStream() } };
        await prodHandler.TryHandleAsync(isolatedCtx, new IsolatedCircuitException("isolated"), CancellationToken.None);
        isolatedCtx.Response.StatusCode.Should().Be(503);

        // RFC 9110 & custom TypeUriBase across all mapped status codes
        var customUriHandler = new ProblemDetailsExceptionHandler(
            prodEnv,
            logger,
            Options.Create(new ResultHttpOptions { TypeUriBase = "https://err.example/" }));

        var expectedRfcMap = new (Exception Ex, string Section, string RfcUri)[]
        {
            (new BadHttpRequestException("400", 400), "15.5.1", "https://datatracker.ietf.org/doc/html/rfc9110#section-15.5.1"),
            (new UnauthorizedAccessException(), "15.5.2", "https://datatracker.ietf.org/doc/html/rfc9110#section-15.5.2"),
            (new BadHttpRequestException("403", 403), "15.5.4", "https://datatracker.ietf.org/doc/html/rfc9110#section-15.5.4"),
            (new BadHttpRequestException("404", 404), "15.5.5", "https://datatracker.ietf.org/doc/html/rfc9110#section-15.5.5"),
            (new BadHttpRequestException("409", 409), "15.5.10", "https://datatracker.ietf.org/doc/html/rfc9110#section-15.5.10"),
            (new BadHttpRequestException("413", 413), "15.5.14", "https://datatracker.ietf.org/doc/html/rfc9110#section-15.5.14"),
            (new BadHttpRequestException("422", 422), "15.5.21", "https://datatracker.ietf.org/doc/html/rfc9110#section-15.5.21"),
            (new BadHttpRequestException("429", 429), "15.5.26", "https://datatracker.ietf.org/doc/html/rfc6585#section-4"),
            (new TimeoutException(), "15.6.4", "https://datatracker.ietf.org/doc/html/rfc9110#section-15.6.4"),
            (new InvalidOperationException("500"), "15.6.1", "https://datatracker.ietf.org/doc/html/rfc9110#section-15.6.1")
        };

        foreach (var (ex, section, rfcUri) in expectedRfcMap)
        {
            var rfcCtx = new DefaultHttpContext { Request = { Method = "GET", Path = "/rfc" }, Response = { Body = new MemoryStream() } };
            await prodHandler.TryHandleAsync(rfcCtx, ex, CancellationToken.None);
            rfcCtx.Response.Body.Position = 0;
            using var d1 = await JsonDocument.ParseAsync(rfcCtx.Response.Body);
            d1.RootElement.GetProperty("type").GetString().Should().Be(rfcUri);

            var customCtx = new DefaultHttpContext { Request = { Method = "GET", Path = "/custom" }, Response = { Body = new MemoryStream() } };
            await customUriHandler.TryHandleAsync(customCtx, ex, CancellationToken.None);
            customCtx.Response.Body.Position = 0;
            using var d2 = await JsonDocument.ParseAsync(customCtx.Response.Body);
            d2.RootElement.GetProperty("type").GetString().Should().Be($"https://err.example/{section}");
        }
    }

    [Fact]
    public async Task OptionsHttpExtensionsMvcAndDi_CoverRemainingSurvivingBranches()
    {
        // ErrorHttpMetadataExtensions exact long int32 boundaries
        var minErr = Error.Failure("E", "D").WithMetadata(ErrorHttpMetadataExtensions.HttpStatusMetadataKey, (long)int.MinValue);
        var maxErr = Error.Failure("E", "D").WithMetadata(ErrorHttpMetadataExtensions.HttpStatusMetadataKey, (long)int.MaxValue);
        minErr.GetHttpStatus().Should().Be(int.MinValue);
        maxErr.GetHttpStatus().Should().Be(int.MaxValue);

        // ResultHttpOptions validation, thread-safe lock exit, freezing, sensitivity & correlationId boundaries
        var opts = new ResultHttpOptions { IncludeTraceId = true, IncludeCorrelationId = true, IncludeDescription = false, DefaultFallbackDescription = "Safe fallback" };
        var argEx = Assert.Throws<ArgumentException>("key", () => opts.ConfigureAllowedMetadataKey(" "));
        argEx.Message.Should().Contain("Metadata key cannot be null or whitespace.");

        opts.ConfigureAllowedMetadataKey("allowedKey");
        await Task.Run(() => opts.ConfigureAllowedMetadataKey("allowedKey2"));
        opts.ShouldIncludeMetadataKey("allowedKey").Should().BeTrue();
        await Task.Run(() => opts.ShouldIncludeMetadataKey("other").Should().BeFalse());

        // Freeze options via GetFrozenStatusCodeMap()
        _ = opts.GetFrozenStatusCodeMap();
        opts.ShouldIncludeMetadataKey("allowedKey").Should().BeTrue();
        opts.ShouldIncludeMetadataKey("other").Should().BeFalse();
        var frozenEx = Assert.Throws<InvalidOperationException>(() => opts.ConfigureAllowedMetadataKey("lateKey"));
        frozenEx.Message.Should().Contain("ResultHttpOptions cannot be modified after the first request has been processed.");
        frozenEx.Message.Should().Contain("Call ConfigureAllowedMetadataKey during application startup before any requests are handled.");

        // Sensitive keys "passwd", "pwd" & correlationId 128 ('Z') vs 129
        ResultHttpOptions.IsSensitiveMetadataKey("user_passwd").Should().BeTrue();
        ResultHttpOptions.IsSensitiveMetadataKey("pwd").Should().BeTrue();
        ResultHttpOptions.IsSensitiveMetadataKey("normal").Should().BeFalse();

        string id128 = new string('Z', 128);
        string id129 = new string('Z', 129);
        ResultHttpOptions.IsSafeCorrelationId(id128).Should().BeTrue();
        ResultHttpOptions.IsSafeCorrelationId(id129).Should().BeFalse();

        // BuildProblemDetailsObject: unmapped ErrorType -> 500, severity/retryability/traceId, inner errors fallback+traceId
        var innerWithTrace = Error.Validation("Inner.Code", "Inner secret").WithTraceId("inner-trace");
        var unmappedWithTrace = Error.Custom(
            "Out.Code",
            "Outer secret",
            (ErrorType)250,
            ErrorSeverity.Critical,
            ErrorRetryability.Transient,
            innerErrors: [innerWithTrace]).WithTraceId("outer-trace");

        var pdNoDesc = ResultHttpExtensions.BuildProblemDetailsObject(in unmappedWithTrace, opts, out int code500);
        code500.Should().Be(500);
        pdNoDesc.Extensions["severity"].Should().Be("Critical");
        pdNoDesc.Extensions["retryability"].Should().Be("Transient");
        pdNoDesc.Extensions["traceId"].Should().Be("outer-trace");
        var dtosNoDesc = pdNoDesc.Extensions["errors"].Should().BeAssignableTo<IReadOnlyList<ErrorDetailDto>>().Subject;
        dtosNoDesc[0].Description.Should().Be("Safe fallback");
        dtosNoDesc[0].TraceId.Should().Be("inner-trace");

        var optsNoTraceWithDesc = new ResultHttpOptions { IncludeTraceId = false, IncludeDescription = true };
        var pdNoTrace = ResultHttpExtensions.BuildProblemDetailsObject(in unmappedWithTrace, optsNoTraceWithDesc, out _);
        pdNoTrace.Extensions.Should().NotContainKey("traceId");
        var dtosWithDesc = pdNoTrace.Extensions["errors"].Should().BeAssignableTo<IReadOnlyList<ErrorDetailDto>>().Subject;
        dtosWithDesc[0].Description.Should().Be("Inner secret");
        dtosWithDesc[0].TraceId.Should().BeNull();

        // ResultMvcExtensions uninitialized messages & problem+json ContentType
        Result<int> uninitT = default;
        Result uninit = default;
        Assert.Throws<InvalidOperationException>(() => uninitT.ToActionResult()).Message.Should().NotBeNullOrWhiteSpace();
        Assert.Throws<InvalidOperationException>(() => uninit.ToActionResult()).Message.Should().NotBeNullOrWhiteSpace();
        var failMvc = Result.Failure<int>(Error.Validation("V", "Bad")).ToActionResult().Should().BeOfType<ObjectResult>().Subject;
        failMvc.ContentTypes.Should().Contain("application/problem+json");

        // EndpointRouteBuilderExtensions via real WebApplication (RouteHandlerBuilder, RouteGroupBuilder, IEndpointConventionBuilder)
        var builder = WebApplication.CreateBuilder();
        await using var app = builder.Build();
        var rhb = app.MapGet("/rhb", () => Result.Success("ok"));
        ((IEndpointConventionBuilder)rhb).ProducesResult<string>(StatusCodes.Status201Created);
        var group = app.MapGroup("/grp");
        ((IEndpointConventionBuilder)group).ProducesResult<string>(StatusCodes.Status202Accepted);
        group.MapGet("/item", () => Result.Success("g"));

        var allEndpoints = ((IEndpointRouteBuilder)app).DataSources.SelectMany(static ds => ds.Endpoints).ToList();
        foreach (var endpoint in allEndpoints)
        {
            var meta = endpoint.Metadata.OfType<IProducesResponseTypeMetadata>().ToList();
            meta.Should().NotContain(m => m.Type == typeof(Result<string>));
            meta.Should().Contain(m => m.Type == typeof(ProblemDetails) && m.StatusCode == StatusCodes.Status400BadRequest);
        }

        // ResultServiceCollectionExtensions.AddResultExceptionHandler
        Assert.Throws<ArgumentNullException>("services", () => ((IServiceCollection)null!).AddResultExceptionHandler());
        var services = new ServiceCollection();
        services.AddResultExceptionHandler(o => o.IncludeDescription = true);
        services.Should().Contain(sd => sd.ServiceType == typeof(IExceptionHandler) && sd.ImplementationType == typeof(ProblemDetailsExceptionHandler));
    }
}
