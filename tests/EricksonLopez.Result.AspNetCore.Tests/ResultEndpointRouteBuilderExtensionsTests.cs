// Copyright © Erickson Lopez. MIT License.
using System;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using EricksonLopez.Result;
using EricksonLopez.Result.AspNetCore;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Xunit;

namespace EricksonLopez.Result.AspNetCore.Tests;

[Trait("Category", "Integration")]
public class ResultEndpointRouteBuilderExtensionsTests
{
    [Fact]
    public async Task AddResultEndpointFilter_WhenRouteHandlerBuilder_AddsFilter()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        await using var app = builder.Build();

        var routeBuilder = app.MapGet("/test", () => Result.Failure(Error.Validation("V", "Desc")));
        var returnedBuilder = routeBuilder.AddResultEndpointFilter();
        returnedBuilder.Should().BeSameAs(routeBuilder);

        await app.StartAsync();
        var client = app.GetTestClient();
        var response = await client.GetAsync("/test");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task AddResultEndpointFilter_WhenRouteGroupBuilder_AddsFilter()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        await using var app = builder.Build();

        var groupBuilder = app.MapGroup("/testgroup");
        var returnedBuilder = groupBuilder.AddResultEndpointFilter();
        returnedBuilder.Should().BeSameAs(groupBuilder);

        groupBuilder.MapGet("/test", () => Result.Failure(Error.Conflict("C", "Desc")));

        await app.StartAsync();
        var client = app.GetTestClient();
        var response = await client.GetAsync("/testgroup/test");

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task ProducesResult_WhenConfigured_AddsProducesMetadata()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        await using var app = builder.Build();

        var routeBuilder1 = app.MapGet("/api/order", () => Result.Success("OrderData"))
            .AddResultEndpointFilter()
            .ProducesResult<string>();
        routeBuilder1.Should().NotBeNull();

        var routeBuilder2 = app.MapPost("/api/order", () => Result.Success("OrderCreated"))
            .AddResultEndpointFilter()
            .ProducesResult<string>(StatusCodes.Status201Created);
        routeBuilder2.Should().NotBeNull();

        await app.StartAsync();
        var client = app.GetTestClient();
        var res1 = await client.GetAsync("/api/order");
        res1.StatusCode.Should().Be(HttpStatusCode.OK);

        var res2 = await client.PostAsync("/api/order", null);
        res2.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public void Extensions_NullGuards_And_NonRouteHandlerBuilder_ConventionBuilder()
    {
        RouteHandlerBuilder nullHandler = null!;
        Microsoft.AspNetCore.Routing.RouteGroupBuilder nullGroup = null!;
        Microsoft.AspNetCore.Builder.IEndpointConventionBuilder nullConvention = null!;

        Action act1 = () => nullHandler.AddResultEndpointFilter();
        Action act2 = () => nullGroup.AddResultEndpointFilter();
        Action act3 = () => nullConvention.ProducesResult<string>();

        act1.Should().Throw<ArgumentNullException>();
        act2.Should().Throw<ArgumentNullException>();
        act3.Should().Throw<ArgumentNullException>();

        var customConvention = new CustomConventionBuilder();
        var returned = customConvention.ProducesResult<string>(StatusCodes.Status201Created);
        returned.Should().BeSameAs(customConvention);
        customConvention.Conventions.Should().ContainSingle();

        var endpointBuilder = new TestEndpointBuilder();
        customConvention.Conventions[0](endpointBuilder);

        endpointBuilder.Metadata.Should().HaveCount(2);
        var meta1 = endpointBuilder.Metadata[0].Should().BeAssignableTo<Microsoft.AspNetCore.Http.Metadata.IProducesResponseTypeMetadata>().Subject;
        meta1.StatusCode.Should().Be(StatusCodes.Status201Created);
        meta1.Type.Should().Be<string>();
        meta1.ContentTypes.Should().ContainSingle().Which.Should().Be("application/json");

        var meta2 = endpointBuilder.Metadata[1].Should().BeAssignableTo<Microsoft.AspNetCore.Http.Metadata.IProducesResponseTypeMetadata>().Subject;
        meta2.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
        meta2.Type.Should().Be<Microsoft.AspNetCore.Mvc.ProblemDetails>();
        meta2.ContentTypes.Should().ContainSingle().Which.Should().Be("application/problem+json");
    }

    [Fact]
    public async Task ProducesResult_OnRouteGroupBuilder_ChainsWithoutNullAndStripsPhantomResultMetadata()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        await using var app = builder.Build();

        var group = app.MapGroup("/v1")
            .AddResultEndpointFilter()
            .ProducesResult<string>(StatusCodes.Status201Created);
        group.Should().NotBeNull();

        group.MapPost("/items", () => Result.Success("created"));

        await app.StartAsync();

        var dataSource = Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions
            .GetRequiredService<Microsoft.AspNetCore.Routing.EndpointDataSource>(app.Services);
        var endpoint = dataSource.Endpoints.OfType<Microsoft.AspNetCore.Routing.RouteEndpoint>().Single();
        var produces = endpoint.Metadata.OfType<Microsoft.AspNetCore.Http.Metadata.IProducesResponseTypeMetadata>().ToList();

        produces.Should().Contain(m => m.StatusCode == StatusCodes.Status201Created && m.Type == typeof(string));
        produces.Should().NotContain(m => m.Type == typeof(Result<string>));
    }

    private sealed class CustomConventionBuilder : Microsoft.AspNetCore.Builder.IEndpointConventionBuilder
    {
        public System.Collections.Generic.List<Action<EndpointBuilder>> Conventions { get; } = [];
        public void Add(Action<EndpointBuilder> convention) => Conventions.Add(convention);
    }

    private sealed class TestEndpointBuilder : EndpointBuilder
    {
        public override Endpoint Build() => new(RequestDelegate, new EndpointMetadataCollection(Metadata), DisplayName);
    }
}





