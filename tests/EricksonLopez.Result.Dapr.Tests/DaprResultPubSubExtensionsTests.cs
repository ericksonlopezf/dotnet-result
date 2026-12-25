// Copyright © Erickson Lopez. MIT License.
using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace EricksonLopez.Result.Dapr.Tests;

public sealed class DaprResultPubSubExtensionsTests
{
    [Fact]
    public void ToDaprTopicResult_WhenResultIsUninitialized_ThrowsInvalidOperationException()
    {
        Result uninitialized = default;
        Result<string> uninitializedGeneric = default;

        Assert.Throws<InvalidOperationException>(() => uninitialized.ToDaprTopicResult());
        Assert.Throws<InvalidOperationException>(() => uninitializedGeneric.ToDaprTopicResult());
    }

    [Fact]
    public void ToDaprTopicResult_WhenResultIsSuccess_ReturnsOkResult()
    {
        var result = Result.Success();

        var httpResult = result.ToDaprTopicResult();

        Assert.IsType<Ok>(httpResult);
    }

    [Fact]
    public void ToDaprTopicResult_WhenErrorIsTransient_ReturnsStatusCode503()
    {
        var error = Error.Unavailable("Dapr.NetworkFlake", "Connection lost");
        var result = Result.Failure(error);

        var httpResult = result.ToDaprTopicResult();

        var statusCodeResult = Assert.IsType<StatusCodeHttpResult>(httpResult);
        Assert.Equal(StatusCodes.Status503ServiceUnavailable, statusCodeResult.StatusCode);
    }

    [Fact]
    public async Task ToDaprTopicResult_WhenErrorIsPermanent_ReturnsHttp200OkWithAotSafeDropPayloadAndRedactsDescriptionByDefault()
    {
        var error = Error.Validation("Dapr.PoisonPill", "Sensitive internal details")
            .WithRetryability(ErrorRetryability.Permanent);
        var result = Result.Failure(error);

        var httpResult = result.ToDaprTopicResult();

        var jsonResult = Assert.IsType<JsonHttpResult<DaprErrorResponse>>(httpResult);
        Assert.Equal(StatusCodes.Status200OK, jsonResult.StatusCode);
        Assert.Equal("DROP", jsonResult.Value?.Status);
        Assert.Equal("Dapr.PoisonPill", jsonResult.Value?.Code);
        Assert.Equal(string.Empty, jsonResult.Value?.Description);

        // Execute against real DefaultHttpContext to verify source-generated JSON serialization without reflection
        var services = new ServiceCollection().AddLogging().BuildServiceProvider();
        using var bodyStream = new MemoryStream();
        var httpContext = new DefaultHttpContext { RequestServices = services };
        httpContext.Response.Body = bodyStream;

        await httpResult.ExecuteAsync(httpContext);

        Assert.Equal(StatusCodes.Status200OK, httpContext.Response.StatusCode);
        string body = Encoding.UTF8.GetString(bodyStream.ToArray());
        Assert.Contains("\"status\":\"DROP\"", body);
        Assert.Contains("\"code\":\"Dapr.PoisonPill\"", body);
        Assert.DoesNotContain("Sensitive internal details", body);
    }

    [Fact]
    public void ToDaprTopicResultGeneric_WhenResultIsSuccess_ReturnsOkWithValue()
    {
        var result = Result<string>.Success("processed-order");

        var httpResult = result.ToDaprTopicResult();

        var okResult = Assert.IsType<Ok<string>>(httpResult);
        Assert.Equal("processed-order", okResult.Value);
    }

    [Fact]
    public void ToDaprTopicResultGeneric_WhenErrorIsTransient_ReturnsStatusCode503()
    {
        var error = Error.Unavailable("Dapr.Timeout", "Service busy");
        var result = Result<string>.Failure(error);

        var httpResult = result.ToDaprTopicResult();

        var statusCodeResult = Assert.IsType<StatusCodeHttpResult>(httpResult);
        Assert.Equal(StatusCodes.Status503ServiceUnavailable, statusCodeResult.StatusCode);
    }

    [Fact]
    public void ToDaprTopicResultGeneric_WhenErrorIsPermanent_ReturnsHttp200OkWithDropStatus()
    {
        var error = Error.Conflict("Dapr.DuplicateOrder", "Order already exists")
            .WithRetryability(ErrorRetryability.Permanent);
        var result = Result<string>.Failure(error);

        var httpResult = result.ToDaprTopicResult();

        var jsonResult = Assert.IsType<JsonHttpResult<DaprErrorResponse>>(httpResult);
        Assert.Equal(StatusCodes.Status200OK, jsonResult.StatusCode);
        Assert.Equal("DROP", jsonResult.Value?.Status);
        Assert.Equal("Dapr.DuplicateOrder", jsonResult.Value?.Code);
    }
}
