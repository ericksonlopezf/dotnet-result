// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EricksonLopez.Result.AspNetCore;

/// <summary>
/// Hardened, NativeAOT-compatible RFC 9457 <see cref="IExceptionHandler"/> combining resilience status mapping
/// (<c>503 Service Unavailable</c> + <c>Retry-After</c> on circuit breaker / timeout trips, <c>413</c>/<c>400</c> on Kestrel bad requests,
/// <c>499</c> on client-aborted requests) with strict <c>IsDevelopment()</c> / <see cref="ResultHttpOptions"/> error message redaction and <c>Response.HasStarted</c> safety.
/// </summary>
public sealed partial class ProblemDetailsExceptionHandler : IExceptionHandler
{
    private const int Status499ClientClosedRequest = 499;
    private const string CorrelationIdHeader = "X-Correlation-ID";
    private static readonly ResultHttpOptions DefaultOptions = new();

    private readonly IHostEnvironment _environment;
    private readonly ILogger<ProblemDetailsExceptionHandler> _logger;
    private readonly ResultHttpOptions _options;

    /// <summary>
    /// Initializes a new instance of the <see cref="ProblemDetailsExceptionHandler"/> class.
    /// </summary>
    /// <param name="environment">The hosting environment used to gate exception detail exposure strictly to Development.</param>
    /// <param name="logger">The structured logger.</param>
    /// <exception cref="ArgumentNullException"><paramref name="environment"/> or <paramref name="logger"/> is <see langword="null"/>.</exception>
    public ProblemDetailsExceptionHandler(
        IHostEnvironment environment,
        ILogger<ProblemDetailsExceptionHandler> logger)
        : this(environment, logger, options: null)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ProblemDetailsExceptionHandler"/> class using configured <see cref="ResultHttpOptions"/>.
    /// </summary>
    /// <param name="environment">The hosting environment used to gate exception detail exposure.</param>
    /// <param name="logger">The structured logger.</param>
    /// <param name="options">Optional configured HTTP mapping options.</param>
    /// <exception cref="ArgumentNullException"><paramref name="environment"/> or <paramref name="logger"/> is <see langword="null"/>.</exception>
    [ActivatorUtilitiesConstructor]
    public ProblemDetailsExceptionHandler(
        IHostEnvironment environment,
        ILogger<ProblemDetailsExceptionHandler> logger,
        IOptions<ResultHttpOptions>? options)
    {
        ArgumentNullException.ThrowIfNull(environment);
        ArgumentNullException.ThrowIfNull(logger);
        _environment = environment;
        _logger = logger;
        _options = options?.Value ?? DefaultOptions;
    }

    /// <summary>
    /// Attempts to handle an unhandled request exception by writing an RFC 9457 <see cref="ProblemDetails"/>
    /// JSON response or status <c>499</c> for client-aborted cancellations.
    /// </summary>
    /// <param name="httpContext">The current HTTP context.</param>
    /// <param name="exception">The unhandled exception raised during request processing.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests during response writing.</param>
    /// <returns>
    /// A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation.
    /// The result is <see langword="true"/> if the exception was handled and a response status was written;
    /// <see langword="false"/> if the response had already started.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="httpContext"/> or <paramref name="exception"/> is <see langword="null"/>.</exception>
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(httpContext);
        ArgumentNullException.ThrowIfNull(exception);

        string safeMethod = SanitizeSingleLine(httpContext.Request.Method);
        string safePath = SanitizeSingleLine(httpContext.Request.Path.ToUriComponent());

        if (httpContext.Response.HasStarted)
        {
            LogResponseAlreadyStarted(_logger, safeMethod, safePath, exception);
            return false;
        }

        if (exception is OperationCanceledException && httpContext.RequestAborted.IsCancellationRequested)
        {
            httpContext.Response.StatusCode = Status499ClientClosedRequest;
            return true;
        }

        (int statusCode, string title, string detail, bool addRetryAfter) = ClassifyException(exception);

        if (statusCode >= StatusCodes.Status500InternalServerError)
        {
            LogUnhandledServerException(_logger, statusCode, safeMethod, safePath, exception);
        }
        else
        {
            LogMappedRequestException(_logger, statusCode, safeMethod, safePath, exception);
        }

        if (addRetryAfter)
        {
            httpContext.Response.Headers["Retry-After"] = "30";
        }

        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Type = ResolveTypeUri(statusCode),
            Instance = string.IsNullOrEmpty(safePath) ? safeMethod : $"{safeMethod} {safePath}"
        };

        if (_options.IncludeTraceId)
        {
            string traceId = Activity.Current?.Id ?? httpContext.TraceIdentifier;
            if (!string.IsNullOrWhiteSpace(traceId))
            {
                problemDetails.Extensions["traceId"] = traceId;
            }
        }

        if (_options.IncludeCorrelationId &&
            httpContext.Request.Headers.TryGetValue(CorrelationIdHeader, out var correlationValues) &&
            correlationValues.Count == 1)
        {
            string? correlationId = correlationValues[0];
            if (ResultHttpOptions.IsSafeCorrelationId(correlationId))
            {
                problemDetails.Extensions["correlationId"] = correlationId;
            }
        }

        try
        {
            httpContext.Response.StatusCode = statusCode;
            httpContext.Response.ContentType = "application/problem+json";
            await JsonSerializer.SerializeAsync(
                httpContext.Response.Body,
                problemDetails,
                AspNetCoreJsonSerializerContext.Default.ProblemDetails,
                cancellationToken).ConfigureAwait(false);
        }
        catch (ObjectDisposedException)
        {
            // Client connection or test stream closed concurrently while flushing response.
        }
        catch (OperationCanceledException) when (httpContext.RequestAborted.IsCancellationRequested)
        {
            // Client aborted while writing response body.
        }

        return true;
    }

    private (int StatusCode, string Title, string Detail, bool AddRetryAfter) ClassifyException(Exception exception)
    {
        if (ContainsResilienceTripInChain(exception) || exception is TimeoutException)
        {
            return (
                StatusCodes.Status503ServiceUnavailable,
                "Service Unavailable",
                "The service is temporarily unavailable due to an upstream timeout or open circuit breaker. Please retry after the indicated interval.",
                true);
        }

        bool exposeDetails = _options.IncludeDescription || _environment.IsDevelopment();

        if (exception is BadHttpRequestException badHttp)
        {
            int status = badHttp.StatusCode is >= 400 and < 500
                ? badHttp.StatusCode
                : StatusCodes.Status400BadRequest;

            if (status == StatusCodes.Status413RequestEntityTooLarge)
            {
                return (
                    StatusCodes.Status413RequestEntityTooLarge,
                    "Payload Too Large",
                    "The request payload exceeds the maximum configured size limit.",
                    false);
            }

            return (
                status,
                "Bad Request",
                exposeDetails ? SanitizeSingleLine(badHttp.Message) : "The HTTP request was malformed or invalid.",
                false);
        }

        if (exception is UnauthorizedAccessException)
        {
            return (
                StatusCodes.Status401Unauthorized,
                "Unauthorized",
                exposeDetails ? SanitizeSingleLine(exception.Message) : "Authentication is required to access this resource.",
                false);
        }

        return (
            StatusCodes.Status500InternalServerError,
            "Internal Server Error",
            exposeDetails
                ? SanitizeSingleLine(exception.Message)
                : "An unexpected error occurred. Please try again later.",
            false);
    }

    private static bool ContainsResilienceTripInChain(Exception root)
    {
        Exception? current = root;
        int depth = 0;
        while (current is not null && depth++ < 32)
        {
            string? typeName = current.GetType().FullName;
            if (typeName is "Polly.CircuitBreaker.BrokenCircuitException"
                or "Polly.CircuitBreaker.IsolatedCircuitException"
                or "Polly.Timeout.TimeoutRejectedException")
            {
                return true;
            }

            current = current.InnerException;
        }

        return false;
    }

    private string ResolveTypeUri(int statusCode)
    {
        if (string.Equals(_options.TypeUriBase, "about:blank", StringComparison.Ordinal))
        {
            return GetRfc9110TypeUri(statusCode);
        }

        return $"{_options.TypeUriBase}{GetRfcSection(statusCode)}";
    }

    private static string SanitizeSingleLine(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        for (int i = 0; i < value.Length; i++)
        {
            if (char.IsControl(value[i]))
            {
                var sb = new StringBuilder(value.Length);
                foreach (char ch in value)
                {
                    if (!char.IsControl(ch))
                    {
                        sb.Append(ch);
                    }
                }
                return sb.ToString();
            }
        }

        return value;
    }

    private static string GetRfcSection(int statusCode) => statusCode switch
    {
        StatusCodes.Status400BadRequest => "15.5.1",
        StatusCodes.Status401Unauthorized => "15.5.2",
        StatusCodes.Status403Forbidden => "15.5.4",
        StatusCodes.Status404NotFound => "15.5.5",
        StatusCodes.Status409Conflict => "15.5.10",
        StatusCodes.Status413RequestEntityTooLarge => "15.5.14",
        StatusCodes.Status422UnprocessableEntity => "15.5.21",
        StatusCodes.Status429TooManyRequests => "15.5.26",
        StatusCodes.Status503ServiceUnavailable => "15.6.4",
        _ => "15.6.1"
    };

    private static string GetRfc9110TypeUri(int statusCode) => statusCode switch
    {
        StatusCodes.Status400BadRequest => "https://datatracker.ietf.org/doc/html/rfc9110#section-15.5.1",
        StatusCodes.Status401Unauthorized => "https://datatracker.ietf.org/doc/html/rfc9110#section-15.5.2",
        StatusCodes.Status403Forbidden => "https://datatracker.ietf.org/doc/html/rfc9110#section-15.5.4",
        StatusCodes.Status404NotFound => "https://datatracker.ietf.org/doc/html/rfc9110#section-15.5.5",
        StatusCodes.Status409Conflict => "https://datatracker.ietf.org/doc/html/rfc9110#section-15.5.10",
        StatusCodes.Status413RequestEntityTooLarge => "https://datatracker.ietf.org/doc/html/rfc9110#section-15.5.14",
        StatusCodes.Status422UnprocessableEntity => "https://datatracker.ietf.org/doc/html/rfc9110#section-15.5.21",
        StatusCodes.Status429TooManyRequests => "https://datatracker.ietf.org/doc/html/rfc6585#section-4",
        StatusCodes.Status503ServiceUnavailable => "https://datatracker.ietf.org/doc/html/rfc9110#section-15.6.4",
        _ => "https://datatracker.ietf.org/doc/html/rfc9110#section-15.6.1"
    };

    [LoggerMessage(
        EventId = 1,
        Level = LogLevel.Warning,
        Message = "Response has already started for {Method} {Path}; ProblemDetailsExceptionHandler cannot write an error payload.")]
    private static partial void LogResponseAlreadyStarted(
        ILogger logger,
        string method,
        string path,
        Exception exception);

    [LoggerMessage(
        EventId = 2,
        Level = LogLevel.Error,
        Message = "Unhandled exception mapped to HTTP {StatusCode} for {Method} {Path}.")]
    private static partial void LogUnhandledServerException(
        ILogger logger,
        int statusCode,
        string method,
        string path,
        Exception exception);

    [LoggerMessage(
        EventId = 3,
        Level = LogLevel.Warning,
        Message = "Request exception mapped to HTTP {StatusCode} for {Method} {Path}.")]
    private static partial void LogMappedRequestException(
        ILogger logger,
        int statusCode,
        string method,
        string path,
        Exception exception);
}
