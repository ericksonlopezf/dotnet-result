// Copyright © Erickson Lopez. MIT License.
using System;
using System.Linq;
using System.Threading.Tasks;
using AwesomeAssertions;
using EricksonLopez.Result.OpenApi;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace EricksonLopez.Result.OpenApi.Tests;

public class ResultOpenApiExtensionsTests
{

    [Fact]
    public void ProducesResultProblemDetails_WhenBuilderNull_ThrowsArgumentNullException()
    {
        RouteHandlerBuilder builder = null!;
        var act = () => builder.ProducesResultProblemDetails();
        act.Should().Throw<ArgumentNullException>().WithParameterName("builder");
    }

    [Fact]
    public async Task ProducesResultProblemDetails_WhenCalled_ReturnsSameBuilderForChaining()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        await using var app = builder.Build();
        var routeBuilder = app.MapGet("/chain-test", () => Result.Success());

        var returnedBuilder = routeBuilder.ProducesResultProblemDetails();

        returnedBuilder.Should().BeSameAs(routeBuilder);
    }

    [Fact]
    public async Task ProducesResultProblemDetails_WhenCalled_AddsStandardProblemDetailsMetadata()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        await using var app = builder.Build();

        var routeBuilder = app.MapGet("/problem-details", () => Result.Success());
        routeBuilder.ProducesResultProblemDetails();

        await app.StartAsync();

        var dataSource = app.Services.GetRequiredService<EndpointDataSource>();
        var endpoint = dataSource.Endpoints.OfType<RouteEndpoint>().First(e => e.RoutePattern.RawText == "/problem-details");
        var metadata = endpoint.Metadata.OfType<IProducesResponseTypeMetadata>().ToList();

        var statusCodes = metadata.Select(m => m.StatusCode).ToList();
        statusCodes.Should().Contain(StatusCodes.Status400BadRequest);
        statusCodes.Should().Contain(StatusCodes.Status404NotFound);
        statusCodes.Should().Contain(StatusCodes.Status409Conflict);
        statusCodes.Should().Contain(StatusCodes.Status500InternalServerError);

        foreach (var status in new[] { 400, 401, 403, 404, 409, 422, 500, 503 })
        {
            var entry = metadata.First(m => m.StatusCode == status);
            entry.ContentTypes.Should().Contain("application/problem+json");
        }

        await app.StopAsync();
    }


    [Fact]
    public void ProducesResultT_WhenBuilderNull_ThrowsArgumentNullException()
    {
        RouteHandlerBuilder builder = null!;
        var act = () => builder.ProducesResult<string>();
        act.Should().Throw<ArgumentNullException>().WithParameterName("builder");
    }

    [Fact]
    public async Task ProducesResultT_WhenCalled_ReturnsSameBuilderForChaining()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        await using var app = builder.Build();
        var routeBuilder = app.MapGet("/chain-test-t", () => Result.Success(42));

        var returnedBuilder = routeBuilder.ProducesResult<int>();

        returnedBuilder.Should().BeSameAs(routeBuilder);
    }

    [Fact]
    public async Task ProducesResultT_WhenCalledWithDefaultStatusCode_Produces200OkWithApplicationJsonAndType()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        await using var app = builder.Build();

        var routeBuilder = app.MapGet("/generic-default", () => Result.Success(new TestPayload(1, "Widget")));
        routeBuilder.ProducesResult<TestPayload>();

        await app.StartAsync();

        var dataSource = app.Services.GetRequiredService<EndpointDataSource>();
        var endpoint = dataSource.Endpoints.OfType<RouteEndpoint>().First(e => e.RoutePattern.RawText == "/generic-default");
        var metadata = endpoint.Metadata.OfType<IProducesResponseTypeMetadata>().ToList();

        var successMetadata = metadata.FirstOrDefault(m => m.StatusCode == StatusCodes.Status200OK && m.Type == typeof(TestPayload));
        successMetadata.Should().NotBeNull();
        successMetadata!.Type.Should().Be<TestPayload>();
        successMetadata.ContentTypes.Should().Contain("application/json");

        // Verify ProblemDetails are also present
        metadata.Should().Contain(m => m.StatusCode == StatusCodes.Status400BadRequest);
        metadata.Should().Contain(m => m.StatusCode == StatusCodes.Status404NotFound);
        metadata.Should().Contain(m => m.StatusCode == StatusCodes.Status409Conflict);
        metadata.Should().Contain(m => m.StatusCode == StatusCodes.Status500InternalServerError);

        await app.StopAsync();
    }

    [Fact]
    public async Task ProducesResultT_WhenCalledWithCustomStatusCode_ProducesSpecifiedStatusCodeWithApplicationJsonAndType()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        await using var app = builder.Build();

        var routeBuilder = app.MapGet("/generic-custom", () => Result.Success(new TestPayload(2, "Gadget")));
        routeBuilder.ProducesResult<TestPayload>(StatusCodes.Status201Created);

        await app.StartAsync();

        var dataSource = app.Services.GetRequiredService<EndpointDataSource>();
        var endpoint = dataSource.Endpoints.OfType<RouteEndpoint>().First(e => e.RoutePattern.RawText == "/generic-custom");
        var metadata = endpoint.Metadata.OfType<IProducesResponseTypeMetadata>().ToList();

        var successMetadata = metadata.FirstOrDefault(m => m.StatusCode == StatusCodes.Status201Created && m.Type == typeof(TestPayload));
        successMetadata.Should().NotBeNull();
        successMetadata!.Type.Should().Be<TestPayload>();
        successMetadata.ContentTypes.Should().Contain("application/json");
        metadata.Should().NotContain(m => m.Type == typeof(Result<TestPayload>));

        await app.StopAsync();
    }


    [Fact]
    public void ProducesResult_WhenBuilderNull_ThrowsArgumentNullException()
    {
        RouteHandlerBuilder builder = null!;
        var act = () => builder.ProducesResult();
        act.Should().Throw<ArgumentNullException>().WithParameterName("builder");
    }

    [Fact]
    public async Task ProducesResult_WhenCalled_ReturnsSameBuilderForChaining()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        await using var app = builder.Build();
        var routeBuilder = app.MapGet("/chain-test-nongeneric", () => Result.Success());

        var returnedBuilder = routeBuilder.ProducesResult();

        returnedBuilder.Should().BeSameAs(routeBuilder);
    }

    [Fact]
    public async Task ProducesResult_WhenCalledWithDefaultStatusCode_Produces204NoContent()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        await using var app = builder.Build();

        var routeBuilder = app.MapGet("/nongeneric-default", () => Result.Success());
        routeBuilder.ProducesResult();

        await app.StartAsync();

        var dataSource = app.Services.GetRequiredService<EndpointDataSource>();
        var endpoint = dataSource.Endpoints.OfType<RouteEndpoint>().First(e => e.RoutePattern.RawText == "/nongeneric-default");
        var metadata = endpoint.Metadata.OfType<IProducesResponseTypeMetadata>().ToList();

        var successMetadata = metadata.FirstOrDefault(m => m.StatusCode == StatusCodes.Status204NoContent);
        successMetadata.Should().NotBeNull();

        // Verify ProblemDetails are also present
        metadata.Should().Contain(m => m.StatusCode == StatusCodes.Status400BadRequest);
        metadata.Should().Contain(m => m.StatusCode == StatusCodes.Status404NotFound);
        metadata.Should().Contain(m => m.StatusCode == StatusCodes.Status409Conflict);
        metadata.Should().Contain(m => m.StatusCode == StatusCodes.Status500InternalServerError);

        await app.StopAsync();
    }

    [Fact]
    public async Task ProducesResult_WhenCalledWithCustomStatusCode_ProducesSpecifiedStatusCode()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        await using var app = builder.Build();

        var routeBuilder = app.MapGet("/nongeneric-custom", () => Result.Success());
        routeBuilder.ProducesResult(StatusCodes.Status200OK);

        await app.StartAsync();

        var dataSource = app.Services.GetRequiredService<EndpointDataSource>();
        var endpoint = dataSource.Endpoints.OfType<RouteEndpoint>().First(e => e.RoutePattern.RawText == "/nongeneric-custom");
        var metadata = endpoint.Metadata.OfType<IProducesResponseTypeMetadata>().ToList();

        var successMetadata = metadata.FirstOrDefault(m => m.StatusCode == StatusCodes.Status200OK);
        successMetadata.Should().NotBeNull();

        await app.StopAsync();
    }

    [Fact]
    public async Task ProducesResult_WhenInferredMetadataPresentAtIndexZeroOrAddedLater_RemovesItViaAddAndFinally()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        await using var app = builder.Build();

        bool addRanT = false;
        bool seenDuringAddT = true;
        var rbT = app.MapGet("/clean-t", () => Result.Success(new TestPayload(1, "A")));
        rbT.Add(eb => eb.Metadata.Insert(0, new ProducesResponseTypeMetadata(200, typeof(Result<TestPayload>), ["application/json"])));
        rbT.ProducesResult<TestPayload>();
        rbT.Add(eb => { addRanT = true; seenDuringAddT = eb.Metadata.OfType<IProducesResponseTypeMetadata>().Any(m => m.Type == typeof(Result<TestPayload>)); });

        // Register a second endpoint without post-Finally insertion to prove Finally removes late-added metadata
        var rbTLate = app.MapGet("/clean-t-late", () => Result.Success(new TestPayload(2, "B")));
        rbTLate.ProducesResult<TestPayload>();
        rbTLate.Add(eb => eb.Metadata.Insert(0, new ProducesResponseTypeMetadata(200, typeof(Result<TestPayload>), ["application/json"])));

        bool addRanNonGeneric = false;
        bool seenDuringAddNonGeneric = true;
        var rbNon = app.MapGet("/clean-r", () => Result.Success());
        rbNon.Add(eb => eb.Metadata.Insert(0, new ProducesResponseTypeMetadata(200, typeof(Result), ["application/json"])));
        rbNon.ProducesResult();
        rbNon.Add(eb => { addRanNonGeneric = true; seenDuringAddNonGeneric = eb.Metadata.OfType<IProducesResponseTypeMetadata>().Any(m => m.Type == typeof(Result)); });
        rbNon.Add(eb => eb.Metadata.Insert(0, new ProducesResponseTypeMetadata(200, typeof(Result), ["application/json"])));

        await app.StartAsync();

        var dataSource = app.Services.GetRequiredService<EndpointDataSource>();
        _ = dataSource.Endpoints.Count;

        addRanT.Should().BeTrue();
        seenDuringAddT.Should().BeFalse();
        addRanNonGeneric.Should().BeTrue();
        seenDuringAddNonGeneric.Should().BeFalse();

        var epTLate = dataSource.Endpoints.OfType<RouteEndpoint>().First(e => e.RoutePattern.RawText == "/clean-t-late");
        epTLate.Metadata.OfType<IProducesResponseTypeMetadata>().Should().NotContain(m => m.Type == typeof(Result<TestPayload>));

        var epNon = dataSource.Endpoints.OfType<RouteEndpoint>().First(e => e.RoutePattern.RawText == "/clean-r");
        epNon.Metadata.OfType<IProducesResponseTypeMetadata>().Should().NotContain(m => m.Type == typeof(Result));

        await app.StopAsync();
    }

    private sealed record TestPayload(int Id, string Name);
}
