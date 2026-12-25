// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;

namespace EricksonLopez.Result.OpenApi;

/// <summary>
/// Provides OpenAPI extensions for annotating Minimal API endpoints that return <see cref="Result"/> or <see cref="Result{T}"/>.
/// </summary>
public static class ResultOpenApiExtensions
{
    /// <summary>
    /// Adds standard RFC 9457 ProblemDetails failure response metadata (400, 401, 403, 404, 409, 422, 500, 503) to the endpoint.
    /// </summary>
    /// <param name="builder">The route handler builder.</param>
    /// <returns>The builder for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <see langword="null"/>.</exception>
    public static RouteHandlerBuilder ProducesResultProblemDetails(this RouteHandlerBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ProducesProblem(StatusCodes.Status400BadRequest);
        builder.ProducesProblem(StatusCodes.Status401Unauthorized);
        builder.ProducesProblem(StatusCodes.Status403Forbidden);
        builder.ProducesProblem(StatusCodes.Status404NotFound);
        builder.ProducesProblem(StatusCodes.Status409Conflict);
        builder.ProducesProblem(StatusCodes.Status422UnprocessableEntity);
        builder.ProducesProblem(StatusCodes.Status500InternalServerError);
        builder.ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        return builder;
    }

    /// <summary>
    /// Adds success and RFC 9457 ProblemDetails failure metadata for a <see cref="Result{T}"/>,
    /// replacing any auto-inferred <see cref="Result{T}"/> response schema metadata.
    /// </summary>
    /// <typeparam name="TResponse">The success payload type.</typeparam>
    /// <param name="builder">The route handler builder.</param>
    /// <param name="statusCode">The success HTTP status code (default: 200 OK).</param>
    /// <returns>The route handler builder for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <see langword="null"/>.</exception>
    public static RouteHandlerBuilder ProducesResult<TResponse>(
        this RouteHandlerBuilder builder,
        int statusCode = StatusCodes.Status200OK)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.Add(static endpointBuilder => RemoveInferredResultMetadata(endpointBuilder.Metadata));
        builder.Produces<TResponse>(statusCode);
        builder.ProducesResultProblemDetails();
        builder.Finally(static endpointBuilder => RemoveInferredResultMetadata(endpointBuilder.Metadata));

        return builder;
    }

    /// <summary>
    /// Adds success and RFC 9457 ProblemDetails failure metadata for a non-generic <see cref="Result"/>,
    /// replacing any auto-inferred <see cref="Result"/> response schema metadata.
    /// </summary>
    /// <param name="builder">The route handler builder.</param>
    /// <param name="statusCode">The success HTTP status code (default: 204 NoContent).</param>
    /// <returns>The route handler builder for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <see langword="null"/>.</exception>
    public static RouteHandlerBuilder ProducesResult(
        this RouteHandlerBuilder builder,
        int statusCode = StatusCodes.Status204NoContent)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.Add(static endpointBuilder => RemoveInferredResultMetadata(endpointBuilder.Metadata));
        builder.Produces(statusCode);
        builder.ProducesResultProblemDetails();
        builder.Finally(static endpointBuilder => RemoveInferredResultMetadata(endpointBuilder.Metadata));

        return builder;
    }

    private static void RemoveInferredResultMetadata(IList<object> metadata)
    {
        for (int i = metadata.Count - 1; i >= 0; i--)
        {
            if (metadata[i] is IProducesResponseTypeMetadata produces &&
                produces.Type is { } responseType &&
                (responseType == typeof(Result) ||
                 (responseType.IsGenericType && responseType.GetGenericTypeDefinition() == typeof(Result<>))))
            {
                metadata.RemoveAt(i);
            }
        }
    }
}
