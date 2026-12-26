// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.Result;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace EricksonLopez.Result.AspNetCore;

/// <summary>
/// Provides extension methods for configuring Result endpoints on route builders.
/// </summary>
public static class ResultEndpointRouteBuilderExtensions
{
    /// <summary>
    /// Adds the <see cref="ResultEndpointFilter"/> to the route handler.
    /// This filter automatically converts returned <see cref="Result"/> and <see cref="Result{T}"/> instances
    /// into appropriate HTTP responses, including RFC 9457 Problem Details for failures.
    /// </summary>
    /// <remarks>
    /// <para>
    /// OpenAPI and Swagger schema: The filter returns <c>Ok&lt;object?&gt;</c> internally because it
    /// accesses the success value via the <c>IResultOutcome.RawValue</c> covariant property.
    /// OpenAPI tooling (Swashbuckle, NSwag, Scalar) cannot infer the concrete response schema automatically.
    /// Add <c>.Produces&lt;T&gt;(StatusCodes.Status200OK)</c> to your endpoint to emit an
    /// accurate OpenAPI schema. The Roslyn analyzer <c>RESULT008</c> (<c>EndpointFilterOpenApiAnalyzer</c>)
    /// warns at compile time if <c>.Produces&lt;T&gt;()</c> is missing.
    /// </para>
    /// <para>
    /// Boxing tradeoff: <see cref="Result{T}"/> is a struct. The filter detects it via
    /// <c>result is IResultOutcome</c>, which boxes the struct on every request (one heap allocation).
    /// If <c>T</c> is also a value type, the success value is additionally boxed via <c>RawValue</c>
    /// (two allocations total per request). This is acceptable for most endpoints. For high-throughput
    /// paths (&gt; 10k req/s) where zero allocation on the success path is required, call
    /// <c>result.ToHttpResult()</c> directly from the handler:
    /// <code>
    /// app.MapGet("/orders/{id}", async (Guid id, IOrderService svc) =>
    /// {
    ///     var result = await svc.GetOrderAsync(id);
    ///     return result.ToHttpResult(); // typed Ok&lt;OrderDto&gt;, zero boxing, full OpenAPI
    /// });
    /// </code>
    /// </para>
    /// <para>
    /// Uninitialized result protection: If the handler returns a <c>default(Result&lt;T&gt;)</c>
    /// (an uninitialized struct), the filter detects this via <c>IResultOutcome.IsUninitialized</c>
    /// and throws <see cref="InvalidOperationException"/> rather than producing a silent <c>200 OK</c>
    /// response with a <c>null</c> body.
    /// </para>
    /// </remarks>
    /// <param name="builder">The route handler builder to add the filter to.</param>
    /// <returns>The <paramref name="builder"/> for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <see langword="null"/>.</exception>
    public static RouteHandlerBuilder AddResultEndpointFilter(this RouteHandlerBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.AddEndpointFilter<ResultEndpointFilter>();
        return builder;
    }

    /// <summary>
    /// Adds the <see cref="ResultEndpointFilter"/> to the route group.
    /// This filter automatically converts returned <see cref="Result"/> and <see cref="Result{T}"/> instances
    /// into appropriate HTTP responses, including RFC 9457 Problem Details for failures.
    /// </summary>
    /// <remarks>
    /// <para>
    /// When added at the route group level, all endpoints in the group have their <see cref="Result"/>
    /// and <see cref="Result{T}"/> return values automatically unwrapped. See the <see cref="AddResultEndpointFilter(RouteHandlerBuilder)"/>
    /// overload for important notes on OpenAPI schema requirements and boxing tradeoffs.
    /// </para>
    /// </remarks>
    /// <param name="builder">The route group builder.</param>
    /// <returns>A <see cref="RouteGroupBuilder"/> that can be used to further customize the endpoint.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <see langword="null"/>.</exception>
    public static RouteGroupBuilder AddResultEndpointFilter(this RouteGroupBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.AddEndpointFilter<ResultEndpointFilter>();
        return builder;
    }

    /// <summary>
    /// Configures the route handler to produce a strongly typed <typeparamref name="T"/> on success (default 200 OK)
    /// and RFC 9457 <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/> on failure, replacing any auto-inferred <see cref="Result{T}"/> schema.
    /// Preserves binary ABI compatibility with <c>v3.0.0</c> callers while avoiding <c>CS0121</c> extension ambiguity when <c>EricksonLopez.Result.OpenApi</c> is also imported.
    /// </summary>
    /// <typeparam name="T">The success response type.</typeparam>
    /// <param name="builder">The route handler builder.</param>
    /// <param name="statusCode">The HTTP status code for success (defaults to 200 OK).</param>
    /// <returns>The <paramref name="builder"/> for fluent chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <see langword="null"/>.</exception>
    public static RouteHandlerBuilder ProducesResult<T>(RouteHandlerBuilder builder, int statusCode = StatusCodes.Status200OK)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.Add(static endpointBuilder => RemoveInferredResultMetadata(endpointBuilder.Metadata));
        builder.Produces<T>(statusCode);
        builder.Produces<Microsoft.AspNetCore.Mvc.ProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json");
        builder.Finally(static endpointBuilder => RemoveInferredResultMetadata(endpointBuilder.Metadata));
        return builder;
    }

    /// <summary>
    /// Configures the route group to produce a strongly typed <typeparamref name="T"/> on success (default 200 OK)
    /// and RFC 9457 <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/> on failure, replacing any auto-inferred <see cref="Result{T}"/> schema.
    /// </summary>
    /// <typeparam name="T">The success response type.</typeparam>
    /// <param name="builder">The route group builder.</param>
    /// <param name="statusCode">The HTTP status code for success (defaults to 200 OK).</param>
    /// <returns>The <paramref name="builder"/> for fluent chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <see langword="null"/>.</exception>
    public static RouteGroupBuilder ProducesResult<T>(this RouteGroupBuilder builder, int statusCode = StatusCodes.Status200OK)
    {
        ArgumentNullException.ThrowIfNull(builder);

        AddProducesResultConvention<T>(builder, statusCode);
        ((IEndpointConventionBuilder)builder).Finally(static endpointBuilder => RemoveInferredResultMetadata(endpointBuilder.Metadata));
        return builder;
    }

    /// <summary>
    /// Configures the endpoint convention builder to produce a strongly typed <typeparamref name="T"/> on success (default 200 OK)
    /// and RFC 9457 <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/> on failure.
    /// </summary>
    /// <typeparam name="T">The success response type.</typeparam>
    /// <param name="builder">The endpoint convention builder.</param>
    /// <param name="statusCode">The HTTP status code for success (defaults to 200 OK).</param>
    /// <returns>The <paramref name="builder"/> for fluent chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <see langword="null"/>.</exception>
    public static IEndpointConventionBuilder ProducesResult<T>(this IEndpointConventionBuilder builder, int statusCode = StatusCodes.Status200OK)
    {
        ArgumentNullException.ThrowIfNull(builder);

        if (builder is RouteHandlerBuilder routeHandlerBuilder)
        {
            return ProducesResult<T>(routeHandlerBuilder, statusCode);
        }

        if (builder is RouteGroupBuilder routeGroupBuilder)
        {
            return ProducesResult<T>(routeGroupBuilder, statusCode);
        }

        AddProducesResultConvention<T>(builder, statusCode);
        return builder;
    }

    private static void AddProducesResultConvention<T>(IEndpointConventionBuilder builder, int statusCode)
    {
        builder.Add(endpointBuilder =>
        {
            RemoveInferredResultMetadata(endpointBuilder.Metadata);
            endpointBuilder.Metadata.Add(new ProducesResponseTypeMetadata(statusCode, typeof(T), ["application/json"]));
            endpointBuilder.Metadata.Add(new ProducesResponseTypeMetadata(StatusCodes.Status400BadRequest, typeof(Microsoft.AspNetCore.Mvc.ProblemDetails), ["application/problem+json"]));
        });
    }

    private static void RemoveInferredResultMetadata(System.Collections.Generic.IList<object> metadata)
    {
        for (int i = metadata.Count - 1; i >= 0; i--)
        {
            if (metadata[i] is Microsoft.AspNetCore.Http.Metadata.IProducesResponseTypeMetadata produces &&
                produces.Type is { } responseType &&
                (responseType == typeof(Result) ||
                 (responseType.IsGenericType && responseType.GetGenericTypeDefinition() == typeof(Result<>))))
            {
                metadata.RemoveAt(i);
            }
        }
    }
}


