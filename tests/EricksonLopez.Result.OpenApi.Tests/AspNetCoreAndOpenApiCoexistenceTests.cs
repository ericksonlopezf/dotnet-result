// Copyright © Erickson Lopez. MIT License.
using System;
using System.Linq;
using System.Threading.Tasks;
using AwesomeAssertions;
using EricksonLopez.Result;
using EricksonLopez.Result.AspNetCore;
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

/// <summary>
/// Regression tests for RESULT-AUDIT-ASPNET-001 proving that importing both
/// <c>EricksonLopez.Result.AspNetCore</c> and <c>EricksonLopez.Result.OpenApi</c>
/// in the same file compiles without CS0121 ambiguity when calling <c>.ProducesResult&lt;T&gt;()</c>.
/// </summary>
public class AspNetCoreAndOpenApiCoexistenceTests
{
    private sealed record OrderDto(Guid Id, string Name);

    [Fact]
    public async Task ProducesResult_WhenBothAspNetCoreAndOpenApiNamespacesImported_ResolvesToOpenApiWithoutCS0121()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddResultProblemDetails();

        await using var app = builder.Build();

        app.MapGet("/orders/{id:guid}", (Guid id) => Result.Success(new OrderDto(id, "Item")))
           .AddResultEndpointFilter()
           .ProducesResult<OrderDto>();

        app.MapPost("/orders", () => Result.Success(new OrderDto(Guid.NewGuid(), "Created")))
           .AddResultEndpointFilter()
           .ProducesResult<OrderDto>(StatusCodes.Status201Created);

        app.MapDelete("/orders/{id:guid}", (Guid id) => Result.Success())
           .AddResultEndpointFilter()
           .ProducesResult(StatusCodes.Status204NoContent);

        await app.StartAsync();

        var dataSource = app.Services.GetRequiredService<EndpointDataSource>();
        var getEndpoint = dataSource.Endpoints.OfType<RouteEndpoint>().First(e => e.RoutePattern.RawText == "/orders/{id:guid}" && e.DisplayName!.Contains("GET"));
        var metadata = getEndpoint.Metadata.OfType<IProducesResponseTypeMetadata>().ToList();

        metadata.Should().Contain(m => m.StatusCode == StatusCodes.Status200OK && m.Type == typeof(OrderDto));
        metadata.Should().Contain(m => m.StatusCode == StatusCodes.Status400BadRequest);
        metadata.Should().Contain(m => m.StatusCode == StatusCodes.Status404NotFound);
        metadata.Should().Contain(m => m.StatusCode == StatusCodes.Status409Conflict);
        metadata.Should().Contain(m => m.StatusCode == StatusCodes.Status500InternalServerError);

        await app.StopAsync();
    }
}
