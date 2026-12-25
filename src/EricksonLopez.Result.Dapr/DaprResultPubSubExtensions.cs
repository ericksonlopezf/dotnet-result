// Copyright © Erickson Lopez. MIT License.
using System;
using System.Text.Json.Serialization.Metadata;
using Microsoft.AspNetCore.Http;

namespace EricksonLopez.Result.Dapr;

/// <summary>
/// Provides extension methods for mapping <see cref="Result"/> and <see cref="Result{TValue}"/>
/// outcomes to Dapr Pub/Sub HTTP endpoint results based on <see cref="ErrorRetryability"/>.
/// </summary>
public static class DaprResultPubSubExtensions
{
    /// <summary>
    /// Translates a <see cref="Result"/> outcome into an HTTP <see cref="IResult"/> configured for Dapr Pub/Sub topic endpoints.
    /// </summary>
    /// <param name="result">The outcome to translate.</param>
    /// <returns>
    /// Returns HTTP 200 OK on success (ACK), HTTP 503 Service Unavailable for transient errors (triggers Dapr RETRY),
    /// or HTTP 200 OK with <c>{"status":"DROP"}</c> payload for permanent errors per the Dapr Pub/Sub HTTP app callback specification.
    /// </returns>
    /// <exception cref="InvalidOperationException"><paramref name="result"/> is an uninitialized <c>default(Result)</c>.</exception>
    public static IResult ToDaprTopicResult(this Result result)
        => ToDaprTopicResult(result, includeDescription: false);

    /// <summary>
    /// Translates a <see cref="Result"/> outcome into an HTTP <see cref="IResult"/> configured for Dapr Pub/Sub topic endpoints.
    /// </summary>
    /// <param name="result">The outcome to translate.</param>
    /// <param name="includeDescription">Whether to include <see cref="Error.Description"/> in the Dapr response body. Defaults to <see langword="false"/>.</param>
    /// <returns>An AOT-safe HTTP <see cref="IResult"/> implementing the Dapr Pub/Sub callback contract.</returns>
    /// <exception cref="InvalidOperationException"><paramref name="result"/> is an uninitialized <c>default(Result)</c>.</exception>
    public static IResult ToDaprTopicResult(this Result result, bool includeDescription)
    {
        if (result.IsUninitialized)
        {
            throw new InvalidOperationException("Cannot translate an uninitialized default Result into a Dapr Pub/Sub topic response.");
        }

        if (result.IsSuccess)
        {
            return Results.Ok();
        }

        return CreateFailureTopicResult(result.Error, includeDescription);
    }

    /// <summary>
    /// Translates a <see cref="Result{TValue}"/> outcome into an HTTP <see cref="IResult"/> configured for Dapr Pub/Sub topic endpoints.
    /// </summary>
    /// <typeparam name="T">The result value type.</typeparam>
    /// <param name="result">The outcome to translate.</param>
    /// <returns>
    /// Returns HTTP 200 OK on success (ACK), HTTP 503 Service Unavailable for transient errors (triggers Dapr RETRY),
    /// or HTTP 200 OK with <c>{"status":"DROP"}</c> payload for permanent errors per the Dapr Pub/Sub HTTP app callback specification.
    /// </returns>
    /// <exception cref="InvalidOperationException"><paramref name="result"/> is an uninitialized <c>default(Result&lt;T&gt;)</c>.</exception>
    /// <remarks>
    /// Uses reflection-based JSON serialization for <typeparamref name="T"/> unless <typeparamref name="T"/> is registered
    /// in HTTP JSON options. In Native AOT or trimmed applications, prefer
    /// <see cref="ToDaprTopicResult{T}(Result{T}, JsonTypeInfo{T}, bool)"/>.
    /// </remarks>
    [System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Results.Ok<T>(T) uses reflection-based JSON serialization unless T is registered in HttpJsonOptions. Under Native AOT, prefer ToDaprTopicResult(result, jsonTypeInfo) or non-generic Result.ToDaprTopicResult().")]
    [System.Diagnostics.CodeAnalysis.RequiresDynamicCode("Results.Ok<T>(T) may require dynamic code generation unless T is registered in HttpJsonOptions. Under Native AOT, prefer ToDaprTopicResult(result, jsonTypeInfo) or non-generic Result.ToDaprTopicResult().")]
    public static IResult ToDaprTopicResult<T>(this Result<T> result)
    {
        if (result.IsUninitialized)
        {
            throw new InvalidOperationException("Cannot translate an uninitialized default Result<T> into a Dapr Pub/Sub topic response.");
        }

        if (result.IsSuccess)
        {
            return Results.Ok(result.Value);
        }

        return CreateFailureTopicResult(result.Error, includeDescription: false);
    }

    /// <summary>
    /// Translates a <see cref="Result{TValue}"/> outcome into a Native AOT-safe HTTP <see cref="IResult"/> using source-generated <see cref="JsonTypeInfo{T}"/>.
    /// </summary>
    /// <typeparam name="T">The result value type.</typeparam>
    /// <param name="result">The outcome to translate.</param>
    /// <param name="jsonTypeInfo">The source-generated <see cref="JsonTypeInfo{T}"/> for serializing <typeparamref name="T"/> on success.</param>
    /// <param name="includeDescription">Whether to include <see cref="Error.Description"/> in the Dapr response body. Defaults to <see langword="false"/>.</param>
    /// <returns>A 100% Native AOT-compatible HTTP <see cref="IResult"/> implementing the Dapr Pub/Sub callback contract.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="jsonTypeInfo"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="result"/> is an uninitialized <c>default(Result&lt;T&gt;)</c>.</exception>
    public static IResult ToDaprTopicResult<T>(this Result<T> result, JsonTypeInfo<T> jsonTypeInfo, bool includeDescription = false)
    {
        ArgumentNullException.ThrowIfNull(jsonTypeInfo);
        if (result.IsUninitialized)
        {
            throw new InvalidOperationException("Cannot translate an uninitialized default Result<T> into a Dapr Pub/Sub topic response.");
        }

        if (result.IsSuccess)
        {
            return Results.Json(result.Value, jsonTypeInfo, statusCode: StatusCodes.Status200OK);
        }

        return CreateFailureTopicResult(result.Error, includeDescription);
    }

    private static IResult CreateFailureTopicResult(Error error, bool includeDescription)
    {
        if (error.IsRetryable || error.Retryability == ErrorRetryability.Transient)
        {
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        var payload = new DaprErrorResponse(
            Status: "DROP",
            Code: error.Code,
            Description: includeDescription ? error.Description : string.Empty);

        return Results.Json(
            payload,
            DaprJsonSerializerContext.Default.DaprErrorResponse,
            statusCode: StatusCodes.Status200OK);
    }
}
