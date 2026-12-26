// Copyright © Erickson Lopez. MIT License.
using System;
using System.Text;
using System.Text.RegularExpressions;
using Grpc.Core;

namespace EricksonLopez.Result.Grpc;

/// <summary>
/// Provides mapping logic between <see cref="Error"/>, <see cref="ErrorType"/>,
/// and gRPC <see cref="StatusCode"/> and <see cref="RpcException"/>.
/// </summary>
public static class GrpcErrorMapper
{
    private const string EncodedValuePrefix = "%u%";
    private static readonly Regex ValidHeaderKeyRegex = new(@"\A[a-z0-9_.-]+\z", RegexOptions.Compiled, TimeSpan.FromSeconds(1));

    /// <summary>
    /// Maps a domain <see cref="ErrorType"/> to its canonical gRPC <see cref="StatusCode"/>.
    /// </summary>
    /// <param name="errorType">The error type to convert.</param>
    /// <returns>The corresponding gRPC status code.</returns>
    public static StatusCode ToStatusCode(this ErrorType errorType) => errorType switch
    {
        ErrorType.Validation => StatusCode.InvalidArgument,
        ErrorType.NotFound => StatusCode.NotFound,
        ErrorType.Conflict => StatusCode.AlreadyExists,
        ErrorType.Unauthorized => StatusCode.Unauthenticated,
        ErrorType.Forbidden => StatusCode.PermissionDenied,
        ErrorType.Unavailable => StatusCode.Unavailable,
        ErrorType.Domain => StatusCode.FailedPrecondition,
        ErrorType.Infrastructure => StatusCode.DataLoss,
        _ => StatusCode.Internal
    };

    /// <summary>
    /// Converts an <see cref="Error"/> into an <see cref="RpcException"/> with HTTP/2-safe metadata trailers.
    /// </summary>
    /// <param name="error">The error to convert.</param>
    /// <returns>A populated <see cref="RpcException"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="error"/> is <see langword="null"/>.</exception>
    public static RpcException ToRpcException(this Error error)
        => ToRpcException(error, includeMetadata: true);

    /// <summary>
    /// Converts an <see cref="Error"/> into an <see cref="RpcException"/> with HTTP/2-safe metadata trailers.
    /// </summary>
    /// <param name="error">The error to convert.</param>
    /// <param name="includeMetadata">Whether non-sensitive <see cref="Error.Metadata"/> entries are emitted as trailers.</param>
    /// <returns>A populated <see cref="RpcException"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="error"/> is <see langword="null"/>.</exception>
    public static RpcException ToRpcException(this Error error, bool includeMetadata)
    {
        ArgumentNullException.ThrowIfNull(error);

        var statusCode = error.Type.ToStatusCode();
        var trailers = new Metadata
        {
            { "error-code", EncodeTrailerValue(error.Code) },
            { "error-type", ErrorEnumStrings.ErrorTypeToString(error.Type) },
            { "error-severity", ErrorEnumStrings.ErrorSeverityToString(error.Severity) },
            { "error-retryability", ErrorEnumStrings.ErrorRetryabilityToString(error.Retryability) }
        };

        if (!string.IsNullOrEmpty(error.TraceId))
        {
            trailers.Add("error-traceid", EncodeTrailerValue(error.TraceId));
        }

        if (!string.IsNullOrEmpty(error.CorrelationId))
        {
            trailers.Add("error-correlationid", EncodeTrailerValue(error.CorrelationId));
        }

        if (includeMetadata && error.HasMetadata)
        {
            foreach (var kvp in error.Metadata)
            {
                if (kvp.Value is null || IsSensitiveKey(kvp.Key))
                {
                    continue;
                }

                string key = $"error-meta-{kvp.Key.ToLowerInvariant()}";
                if (IsValidAsciiHeaderKey(key))
                {
                    trailers.Add(key, EncodeTrailerValue(kvp.Value.ToString() ?? string.Empty));
                }
            }
        }

        string safeDetail = SanitizeStatusDetail(error.Description);
        var status = new Status(statusCode, safeDetail);
        return new RpcException(status, trailers, safeDetail);
    }

    /// <summary>
    /// Reconstitutes an <see cref="Error"/> from an <see cref="RpcException"/> inspecting its status and trailers.
    /// </summary>
    /// <param name="rpcException">The gRPC exception to map.</param>
    /// <returns>A domain <see cref="Error"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="rpcException"/> is <see langword="null"/>.</exception>
    public static Error ToError(this RpcException rpcException)
    {
        ArgumentNullException.ThrowIfNull(rpcException);

        string? rawCode = GetDecodedTrailerValue(rpcException.Trailers, "error-code");
        string code = string.IsNullOrWhiteSpace(rawCode)
            ? rpcException.Status.StatusCode.ToString()
            : rawCode;

        string description = string.IsNullOrWhiteSpace(rpcException.Status.Detail)
            ? "gRPC call failed."
            : rpcException.Status.Detail;

        ErrorType errorType = TryParseErrorType(GetDecodedTrailerValue(rpcException.Trailers, "error-type"))
            ?? MapStatusCodeToErrorType(rpcException.Status.StatusCode);

        var builder = Error.Create(code, description)
            .WithType(errorType);

        if (TryParseErrorSeverity(GetDecodedTrailerValue(rpcException.Trailers, "error-severity")) is { } parsedSeverity)
        {
            builder = builder.WithSeverity(parsedSeverity);
        }

        if (TryParseErrorRetryability(GetDecodedTrailerValue(rpcException.Trailers, "error-retryability")) is { } parsedRetryability)
        {
            builder = builder.WithRetryability(parsedRetryability);
        }
        else if (rpcException.Status.StatusCode is StatusCode.Unavailable or StatusCode.DeadlineExceeded)
        {
            builder = builder.WithRetryability(ErrorRetryability.Transient);
        }

        if (rpcException.Trailers is not null)
        {
            string? traceId = GetDecodedTrailerValue(rpcException.Trailers, "error-traceid")
                ?? GetDecodedTrailerValue(rpcException.Trailers, "trace-id");
            if (!string.IsNullOrEmpty(traceId))
            {
                builder = builder.WithTraceId(traceId)
                    .WithMetadata("traceId", traceId);
            }

            string? correlationId = GetDecodedTrailerValue(rpcException.Trailers, "error-correlationid");
            if (!string.IsNullOrEmpty(correlationId))
            {
                builder = builder.WithCorrelationId(correlationId);
            }

            foreach (var entry in rpcException.Trailers)
            {
                if (entry.IsBinary)
                {
                    continue;
                }

                if (entry.Key.StartsWith("error-meta-", StringComparison.OrdinalIgnoreCase))
                {
                    string metaKey = entry.Key.Substring("error-meta-".Length);
                    if (!string.IsNullOrWhiteSpace(metaKey))
                    {
                        builder = builder.WithMetadata(metaKey, DecodeTrailerValue(entry.Value));
                    }
                }
            }
        }

        return builder.Build();
    }

    private static ErrorType MapStatusCodeToErrorType(StatusCode statusCode) => statusCode switch
    {
        StatusCode.InvalidArgument => ErrorType.Validation,
        StatusCode.NotFound => ErrorType.NotFound,
        StatusCode.AlreadyExists => ErrorType.Conflict,
        StatusCode.Aborted => ErrorType.Conflict,
        StatusCode.FailedPrecondition => ErrorType.Domain,
        StatusCode.Unauthenticated => ErrorType.Unauthorized,
        StatusCode.PermissionDenied => ErrorType.Forbidden,
        StatusCode.Unavailable => ErrorType.Unavailable,
        StatusCode.DeadlineExceeded => ErrorType.Unavailable,
        StatusCode.DataLoss => ErrorType.Infrastructure,
        _ => ErrorType.Unexpected
    };

    private static ErrorType? TryParseErrorType(string? raw) => raw switch
    {
        "Failure" => ErrorType.Failure,
        "Validation" => ErrorType.Validation,
        "NotFound" => ErrorType.NotFound,
        "Conflict" => ErrorType.Conflict,
        "Unauthorized" => ErrorType.Unauthorized,
        "Forbidden" => ErrorType.Forbidden,
        "Unavailable" => ErrorType.Unavailable,
        "Unexpected" => ErrorType.Unexpected,
        "Domain" => ErrorType.Domain,
        "Infrastructure" => ErrorType.Infrastructure,
        "Custom" => ErrorType.Custom,
        _ => null
    };

    private static ErrorSeverity? TryParseErrorSeverity(string? raw) => raw switch
    {
        "Info" => ErrorSeverity.Info,
        "Warning" => ErrorSeverity.Warning,
        "Error" => ErrorSeverity.Error,
        "Critical" => ErrorSeverity.Critical,
        _ => null
    };

    private static ErrorRetryability? TryParseErrorRetryability(string? raw) => raw switch
    {
        "NotApplicable" => ErrorRetryability.NotApplicable,
        "Transient" => ErrorRetryability.Transient,
        "Permanent" => ErrorRetryability.Permanent,
        _ => null
    };

    private static bool IsValidAsciiHeaderKey(string key)
    {
        if (string.IsNullOrEmpty(key) || key.EndsWith("-bin", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return ValidHeaderKeyRegex.IsMatch(key);
    }

    private static bool IsSensitiveKey(string key)
    {
        if (string.IsNullOrEmpty(key)) return false;
        return key.Contains("password", StringComparison.OrdinalIgnoreCase)
            || key.Contains("passwd", StringComparison.OrdinalIgnoreCase)
            || string.Equals(key, "pwd", StringComparison.OrdinalIgnoreCase)
            || key.Contains("secret", StringComparison.OrdinalIgnoreCase)
            || key.Contains("token", StringComparison.OrdinalIgnoreCase)
            || key.Contains("apikey", StringComparison.OrdinalIgnoreCase)
            || key.Contains("api_key", StringComparison.OrdinalIgnoreCase)
            || key.Contains("api-key", StringComparison.OrdinalIgnoreCase)
            || key.Contains("authorization", StringComparison.OrdinalIgnoreCase)
            || key.Contains("connectionstring", StringComparison.OrdinalIgnoreCase)
            || key.Contains("connection_string", StringComparison.OrdinalIgnoreCase)
            || key.Contains("credential", StringComparison.OrdinalIgnoreCase)
            || key.Contains("privatekey", StringComparison.OrdinalIgnoreCase)
            || key.Contains("private_key", StringComparison.OrdinalIgnoreCase);
    }

    private static string EncodeTrailerValue(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        bool needsEncoding = value.StartsWith(EncodedValuePrefix, StringComparison.Ordinal);
        if (!needsEncoding)
        {
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (c < 0x20 || c > 0x7E)
                {
                    needsEncoding = true;
                    break;
                }
            }
        }

        return needsEncoding
            ? EncodedValuePrefix + Uri.EscapeDataString(value)
            : value;
    }

    private static string DecodeTrailerValue(string value)
    {
        if (string.IsNullOrEmpty(value) || !value.StartsWith(EncodedValuePrefix, StringComparison.Ordinal))
        {
            return value ?? string.Empty;
        }

        try
        {
            return Uri.UnescapeDataString(value.AsSpan(EncodedValuePrefix.Length));
        }
        catch (UriFormatException)
        {
            return value;
        }
    }

    private static string? GetDecodedTrailerValue(Metadata? trailers, string key)
    {
        if (trailers is null)
        {
            return null;
        }

        for (int i = 0; i < trailers.Count; i++)
        {
            var entry = trailers[i];
            if (!entry.IsBinary && string.Equals(entry.Key, key, StringComparison.OrdinalIgnoreCase))
            {
                return DecodeTrailerValue(entry.Value);
            }
        }

        return null;
    }

    private static string SanitizeStatusDetail(string detail)
    {
        for (int i = 0; i < detail.Length; i++)
        {
            char c = detail[i];
            if (c == '\r' || c == '\n' || c == '\0')
            {
                var sb = new StringBuilder(detail.Length);
                foreach (char ch in detail)
                {
                    sb.Append(ch is '\r' or '\n' or '\0' ? ' ' : ch);
                }
                return sb.ToString();
            }
        }

        return detail;
    }
}
