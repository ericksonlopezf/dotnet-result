// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using EricksonLopez.Result;
using EricksonLopez.Result.AspNetCore;
using EricksonLopez.Result.OpenApi;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using MsOptions = Microsoft.Extensions.Options.Options;

namespace EricksonLopez.Result.Sample.Examples;

public record OrderSummary(Guid Id, string CustomerName, decimal Total);

public static class AspNetCoreAndOpenApiShowcase
{
    public static void Run()
    {
        Console.WriteLine("\n========================================================");
        Console.WriteLine(" 29. ASP.NET CORE & OPENAPI INTEGRATION SHOWCASE");
        Console.WriteLine("========================================================");

        // 1. ResultHttpOptions configuration
        Console.WriteLine("\n[1] ResultHttpOptions — custom status code and title configuration:");
        var options = new ResultHttpOptions()
            .ConfigureStatusCode(ErrorType.Validation, StatusCodes.Status400BadRequest)
            .ConfigureStatusCode(ErrorType.Conflict, StatusCodes.Status409Conflict)
            .ConfigureStatusCode(ErrorType.NotFound, StatusCodes.Status404NotFound)
            .ConfigureTitleOverride(ErrorType.Validation, "Domain Input Validation Failed");

        options.DefaultSuccessStatusCode = StatusCodes.Status200OK;
        options.IncludeTraceId = true;
        options.IncludeCorrelationId = true;
        options.IncludeMetadata = true;
        options.DefaultFallbackDescription = "An error occurred while processing your request.";
        options.TypeUriBase = "https://errors.example.com/";
        options.ConfigureAllowedMetadataKey("requestTrace");
        var builderEnv = WebApplication.CreateBuilder().Environment;
        if (builderEnv.IsDevelopment())
        {
            options.IncludeDescription = true;
        }

        Console.WriteLine($"  Validation status code: {options.StatusCodeMap[ErrorType.Validation]}");
        Console.WriteLine($"  Conflict status code:   {options.StatusCodeMap[ErrorType.Conflict]}");
        Console.WriteLine($"  Validation title:       {options.TitleOverrides[ErrorType.Validation]}");

        // 2. ToHttpResult, ToActionResult & ErrorHttpMetadataExtensions
        Console.WriteLine("\n[2] ToHttpResult, ToActionResult & ErrorHttpMetadataExtensions:");
        var order = new OrderSummary(Guid.NewGuid(), "Jane Doe", 299.95m);
        Result<OrderSummary> successResult = Result.Success(order);

        IResult httpSuccess = successResult.ToHttpResult(options);
        IActionResult mvcSuccess = successResult.ToActionResult(options);
        IActionResult mvcNonGen = Result.Success().ToActionResult(options);
        Console.WriteLine($"  Success IResult={httpSuccess.GetType().Name}, MvcGeneric={mvcSuccess.GetType().Name}, MvcNonGen={mvcNonGen.GetType().Name}");

        Error customStatusError = Error.Create("Order.NotFound", "Order with specified ID does not exist.")
            .WithType(ErrorType.NotFound)
            .WithTraceId("trace-w3c-778899")
            .WithHttpStatus(StatusCodes.Status422UnprocessableEntity)
            .WithMetadata("requestTrace", "allowed-trace-001")
            .Build()
            .WithHttpStatus(StatusCodes.Status404NotFound);
        int? overrideHttpStatus = customStatusError.GetHttpStatus();
        Result<OrderSummary> failureResult = Result.Failure<OrderSummary>(customStatusError);

        IResult httpFailure = failureResult.ToHttpResult(options);
        Console.WriteLine($"  Failure IResult={httpFailure.GetType().Name}, GetHttpStatus={overrideHttpStatus}");

        // 3. ToProblemDetails, ProblemDetailsExceptionHandler & AspNetCoreJsonSerializerContext
        Console.WriteLine("\n[3] ToProblemDetails, ProblemDetailsExceptionHandler & AOT Context:");
        IResult problemResult = failureResult.ToProblemDetails(options);
        var exHandler = new ProblemDetailsExceptionHandler(
            builderEnv,
            NullLogger<ProblemDetailsExceptionHandler>.Instance,
            MsOptions.Create(options));
        var exHttpCtx = new DefaultHttpContext();
        bool handled = exHandler.TryHandleAsync(exHttpCtx, new InvalidOperationException("Simulated unhandled error"), CancellationToken.None)
            .AsTask().GetAwaiter().GetResult();
        string detailDtoJson = System.Text.Json.JsonSerializer.Serialize(
            new ErrorDetailDto("Order.NotFound", "Order missing", "NotFound", "Warning", "Permanent", null, "trace-w3c-778899"),
            AspNetCoreJsonSerializerContext.Default.ErrorDetailDto);
        Console.WriteLine($"  ProblemDetails={problemResult.GetType().Name}, ExceptionHandled={handled}, DetailDtoJsonLen={detailDtoJson.Length}");

        // 4. DI Registration: AddResultHttpOptions, AddResultProblemDetails & AddResultExceptionHandler
        Console.WriteLine("\n[4] AddResultHttpOptions, AddResultProblemDetails & AddResultExceptionHandler:");
        var services = new ServiceCollection();
        services.AddResultHttpOptions(opts =>
        {
            opts.DefaultSuccessStatusCode = StatusCodes.Status201Created;
            opts.IncludeTraceId = true;
        });
        services.AddResultProblemDetails(opts =>
        {
            opts.DefaultSuccessStatusCode = StatusCodes.Status200OK;
            opts.IncludeTraceId = true;
        });
        services.AddResultExceptionHandler(opts =>
        {
            opts.IncludeTraceId = true;
        });

        using var provider = services.BuildServiceProvider();
        Console.WriteLine("  AddResultHttpOptions, AddResultProblemDetails, and AddResultExceptionHandler registered successfully.");

        // 5. Minimal APIs OpenAPI RouteHandlerBuilder extension methods
        Console.WriteLine("\n[5] OpenAPI / Minimal API route builder extensions:");
        var builder = WebApplication.CreateBuilder();
        var app = builder.Build();

        RouteHandlerBuilder route = app.MapGet("/api/orders/{id}", () => Result.Success(order));

        // Fluent invocation of official extensions (no CS0121 ambiguity when both namespaces are imported)
        route.AddResultEndpointFilter()
             .ProducesResult<OrderSummary>(StatusCodes.Status200OK)
             .ProducesResultProblemDetails();

        Console.WriteLine("  Configured endpoint with ProducesResult<T>, ProducesResultProblemDetails, and AddResultEndpointFilter.");
    }
}
