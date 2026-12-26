// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.Result;
using Microsoft.AspNetCore.Mvc;

namespace EricksonLopez.Result.AspNetCore;

/// <summary>
/// Provides ASP.NET Core MVC <see cref="IActionResult"/> extensions for <see cref="Result"/> and <see cref="Result{T}"/>.
/// </summary>
public static class ResultMvcExtensions
{
    /// <summary>
    /// Converts a <see cref="Result{T}"/> into an <see cref="IActionResult"/>.
    /// Returns <see cref="OkObjectResult"/> on success or an <see cref="ObjectResult"/> containing RFC 9457 <see cref="ProblemDetails"/> on failure.
    /// </summary>
    /// <typeparam name="T">The result value type.</typeparam>
    /// <param name="result">The result instance passed by readonly reference.</param>
    /// <param name="options">Optional HTTP mapping options.</param>
    /// <returns>An <see cref="IActionResult"/> representing the HTTP response.</returns>
    /// <exception cref="InvalidOperationException"><paramref name="result"/> is an uninitialized <see langword="default"/> value.</exception>
    public static IActionResult ToActionResult<T>(this in Result<T> result, ResultHttpOptions? options = null)
    {
        if (result.IsUninitialized)
        {
            throw new InvalidOperationException("Result<T> is in an uninitialized state. Use Result.Success(value) or Result.Failure<T>(error) instead of default(Result<T>).");
        }

        if (result.IsSuccess)
        {
            return new OkObjectResult(result.Value);
        }

        var problem = ResultHttpExtensions.BuildProblemDetailsObject(result.Error, options, out var statusCode);
        var objectResult = new ObjectResult(problem) { StatusCode = statusCode };
        objectResult.ContentTypes.Add("application/problem+json");
        return objectResult;
    }

    /// <summary>
    /// Converts a non-generic <see cref="Result"/> into an <see cref="IActionResult"/>.
    /// Returns a status-only <see cref="IActionResult"/> (default <see cref="NoContentResult"/>) on success or an <see cref="ObjectResult"/> containing RFC 9457 <see cref="ProblemDetails"/> on failure.
    /// </summary>
    /// <param name="result">The result instance passed by readonly reference.</param>
    /// <param name="options">Optional HTTP mapping options.</param>
    /// <returns>An <see cref="IActionResult"/> representing the HTTP response.</returns>
    /// <exception cref="InvalidOperationException"><paramref name="result"/> is an uninitialized <see langword="default"/> value.</exception>
    public static IActionResult ToActionResult(this in Result result, ResultHttpOptions? options = null)
    {
        if (result.IsUninitialized)
        {
            throw new InvalidOperationException("Result is in an uninitialized state. Use Result.Success() or Result.Failure(error) instead of default(Result).");
        }

        if (result.IsSuccess)
        {
            int successCode = options?.DefaultSuccessStatusCode ?? Microsoft.AspNetCore.Http.StatusCodes.Status204NoContent;
            return successCode switch
            {
                Microsoft.AspNetCore.Http.StatusCodes.Status200OK => new OkResult(),
                Microsoft.AspNetCore.Http.StatusCodes.Status204NoContent => new NoContentResult(),
                _ => new StatusCodeResult(successCode)
            };
        }

        var problem = ResultHttpExtensions.BuildProblemDetailsObject(result.Error, options, out var statusCode);
        var objectResult = new ObjectResult(problem) { StatusCode = statusCode };
        objectResult.ContentTypes.Add("application/problem+json");
        return objectResult;
    }
}
