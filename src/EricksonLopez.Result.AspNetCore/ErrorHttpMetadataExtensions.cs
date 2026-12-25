// Copyright © Erickson Lopez. MIT License.
using System;
using System.Globalization;

namespace EricksonLopez.Result.AspNetCore;

/// <summary>
/// Provides HTTP-specific metadata extension methods for <see cref="Error"/> and <see cref="ErrorBuilder"/>,
/// keeping HTTP transport concerns decoupled from the L0 domain core.
/// </summary>
public static class ErrorHttpMetadataExtensions
{
    /// <summary>
    /// Represents the canonical metadata key storing an explicit HTTP status code override on an <see cref="Error"/>.
    /// </summary>
    public const string HttpStatusMetadataKey = "httpStatus";

    /// <summary>
    /// Gets the explicit HTTP status code attached to this <see cref="Error"/>, if specified.
    /// Supports both in-memory <see cref="int"/> values and post-JSON round-trip <see cref="long"/> or string values.
    /// </summary>
    /// <param name="error">The error instance to inspect.</param>
    /// <returns>The HTTP status code if present and valid; otherwise <see langword="null"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="error"/> is <see langword="null"/>.</exception>
    public static int? GetHttpStatus(this Error error)
    {
        ArgumentNullException.ThrowIfNull(error);
        if (!error.HasMetadata || !error.Metadata.TryGetValue(HttpStatusMetadataKey, out var value) || value is null)
        {
            return null;
        }

        return value switch
        {
            int status => status,
            long statusLong when statusLong >= int.MinValue && statusLong <= int.MaxValue => (int)statusLong,
            string text when int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed) => parsed,
            _ => null
        };
    }

    /// <summary>
    /// Creates a new <see cref="Error"/> copy with the specified HTTP status code metadata attached.
    /// </summary>
    /// <param name="error">The source error instance.</param>
    /// <param name="httpStatus">The HTTP status code (e.g. 400, 401, 404, 422, 429).</param>
    /// <returns>A new <see cref="Error"/> instance with the HTTP status metadata attached.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="error"/> is <see langword="null"/>.</exception>
    public static Error WithHttpStatus(this Error error, int? httpStatus)
    {
        ArgumentNullException.ThrowIfNull(error);
        return httpStatus.HasValue ? error.WithMetadata(HttpStatusMetadataKey, httpStatus.Value) : error;
    }

    /// <summary>
    /// Attaches an HTTP status code metadata entry to the <see cref="ErrorBuilder"/> being built.
    /// </summary>
    /// <param name="builder">The error builder instance.</param>
    /// <param name="httpStatus">The HTTP status code (e.g. 400, 401, 404, 422, 429).</param>
    /// <returns>A new <see cref="ErrorBuilder"/> instance with the HTTP status metadata attached.</returns>
    /// <exception cref="InvalidOperationException"><paramref name="builder"/> is an uninitialized <c>default(ErrorBuilder)</c> value.</exception>
    public static ErrorBuilder WithHttpStatus(this ErrorBuilder builder, int? httpStatus)
    {
        return httpStatus.HasValue
            ? builder.WithMetadata(HttpStatusMetadataKey, httpStatus.Value)
            : builder;
    }
}
