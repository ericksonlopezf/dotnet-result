// Copyright © Erickson Lopez. MIT License.
// Attributes removed in favor of MSBuild <InternalsVisibleTo> items.
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics;
using System.Diagnostics.Contracts;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;

namespace EricksonLopez.Result;

/// <summary>
/// Represents a structured, immutable domain error with support for deep equality, metadata, retryability, and distributed tracing.
/// </summary>
/// <remarks>
/// <para>
/// Design — sealed class: <see cref="Error"/> is <see langword="sealed"/> to guarantee correct equality semantics.
/// A non-sealed error class would allow subclasses to add domain-specific fields without overriding
/// <see cref="Equals(Error?)"/> and <see cref="GetHashCode()"/>, which would silently break equality in
/// <see cref="HashSet{T}"/>, <see cref="Dictionary{TKey, TValue}"/>, and <see cref="Result"/> comparisons.
/// </para>
/// <para>
/// Extensibility via composition: Instead of subclassing, attach domain-specific context to an error
/// using <see cref="WithMetadata(string, object)"/> or the fluent <see cref="ErrorBuilder"/> API:
/// <code>
/// // Preferred — composition via metadata:
/// var error = Error.Create("Payment.Declined", "Payment was declined.")
///     .WithType(ErrorType.Domain)
///     .WithMetadata("transactionId", transactionId)
///     .WithMetadata("gatewayCode", gatewayCode)
///     .Build();
///
/// // Or use domain-specific factory methods:
/// public static class PaymentErrors
/// {
///     public static Error Declined(string transactionId) =>
///         Error.Create("Payment.Declined", "Payment was declined.")
///             .WithType(ErrorType.Domain)
///             .WithMetadata("transactionId", transactionId)
///             .Build();
/// }
/// </code>
/// </para>
/// <para>
/// The constructor is <c>public</c> to allow direct construction. Prefer the static factory methods
/// (<see cref="Failure(string, string)"/>, <see cref="Validation(string, string)"/>, etc.) or
/// <see cref="Create(string, string)"/> + <see cref="ErrorBuilder"/> for common patterns.
/// </para>
/// </remarks>
public sealed class Error : IEquatable<Error>
{
    // Single backing field for inner errors — always ImmutableArray<Error>.
    // Previously a dual-field design (_innerErrors: IReadOnlyList + _innerErrorsImmutable: ImmutableArray?)
    // was used because ImmutableArray<T> loses its concrete type when boxed into IReadOnlyList<T>,
    // making ErrorBuilder.FromError() unable to recover it without an O(n) copy.
    // Now we always store ImmutableArray<Error> and convert at construction time,
    // which simplifies the field layout, eliminates the dual-field complexity,
    // and makes InnerErrors return ImmutableArray<Error> directly (stronger type guarantee).
    private readonly ImmutableArray<Error> _innerErrors;
    private readonly ImmutableDictionary<string, object>? _metadata;

    // Single pre-materialized trace identifier reference (either explicit override or
    // ActivityTraceId.ToHexString() which returns the BCL's already-allocated 32-char hex string
    // with zero extra heap allocation, saving 24 bytes per Error instance).
    private readonly string? _traceId;

    internal string? RawTraceId => _traceId;
    internal ImmutableDictionary<string, object>? RawMetadata => _metadata;

    // Direct access to the immutable inner error array for ErrorBuilder.FromError().
    // Now always available (no longer nullable) — simplifies the fast-path in the builder.
    internal ImmutableArray<Error> RawInnerErrors => _innerErrors;

    /// <summary>Gets the unique machine-readable error code.</summary>
    public string Code { get; }

    /// <summary>Gets the technical description of the error for diagnostics and logging.</summary>
    public string Description { get; }

    /// <summary>Gets the descriptive message for the error (alias for <see cref="Description"/>).</summary>
    public string Message => Description;

    /// <summary>Gets the optional localization resource key for the error message.</summary>
    public string? DescriptionKey { get; }

    /// <summary>Gets the classification category of the error.</summary>
    public ErrorType Type { get; }

    /// <summary>Gets the severity level of the error.</summary>
    public ErrorSeverity Severity { get; }

    /// <summary>Gets the retry classification indicating whether the operation may be retried.</summary>
    public ErrorRetryability Retryability { get; }

    /// <summary>
    /// Gets the OpenTelemetry trace identifier associated with this error.
    /// </summary>
    public string? TraceId => _traceId;

    /// <summary>Gets the distributed correlation identifier associated with this error.</summary>
    public string? CorrelationId { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="Error"/> class.
    /// </summary>
    /// <param name="code">The unique machine-readable error code. Must not be <see langword="null"/> or whitespace.</param>
    /// <param name="description">The human-readable description for diagnostic logging. Must not be <see langword="null"/> or whitespace.</param>
    /// <param name="type">The error category type. Defaults to <see cref="ErrorType.Failure"/>.</param>
    /// <param name="severity">The error severity level. Defaults to <see cref="ErrorSeverity.Error"/>.</param>
    /// <param name="retryability">The retry classification. Defaults to <see cref="ErrorRetryability.NotApplicable"/>.</param>
    /// <param name="descriptionKey">The optional resource key for localized messages.</param>
    /// <param name="traceId">The optional distributed trace identifier string.</param>
    /// <param name="correlationId">The optional distributed correlation identifier string.</param>
    /// <param name="innerErrors">The optional collection of child errors composing this error.</param>
    /// <param name="metadata">The optional key-value metadata dictionary.</param>
    /// <exception cref="ArgumentException">
    /// <paramref name="code"/> or <paramref name="description"/> is <see langword="null"/>, empty, or consists only of white-space characters;
    /// <paramref name="innerErrors"/> contains a <see langword="null"/> element; or any key in <paramref name="metadata"/> is <see langword="null"/>, empty, or white-space.
    /// </exception>
    /// <remarks>
    /// <para>
    /// Prefer factory methods over this constructor: use <see cref="Failure(string, string)"/>, <see cref="Validation(string, string)"/>,
    /// <see cref="NotFound(string, string)"/>, or <see cref="Create(string, string)"/> with <see cref="ErrorBuilder"/>
    /// for fluent construction. This 10-parameter constructor is hidden from IntelliSense to avoid confusion,
    /// while remaining public for advanced and serialization scenarios.
    /// </para>
    /// <para>
    /// When <paramref name="traceId"/> is <see langword="null"/> and an ambient <see cref="Activity"/> is active,
    /// the current <see cref="Activity.TraceId"/> is captured eagerly via <see cref="ActivityTraceId.ToHexString"/>.
    /// </para>
    /// </remarks>
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
    public Error(
        string code,
        string description,
        ErrorType type = ErrorType.Failure,
        ErrorSeverity severity = ErrorSeverity.Error,
        ErrorRetryability retryability = ErrorRetryability.NotApplicable,
        string? descriptionKey = null,
        string? traceId = null,
        string? correlationId = null,
        IReadOnlyList<Error>? innerErrors = null,
        IReadOnlyDictionary<string, object>? metadata = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);

        Code = code;
        Description = description;
        Type = type;
        Severity = severity;
        Retryability = retryability;
        DescriptionKey = descriptionKey;
        CorrelationId = correlationId;

        _innerErrors = innerErrors switch
        {
            null or { Count: 0 } => ImmutableArray<Error>.Empty,
            ImmutableArray<Error> arr => arr,
            _ => ImmutableArray.CreateRange(innerErrors)
        };
        for (int i = 0; i < _innerErrors.Length; i++)
        {
            if (_innerErrors[i] is null)
            {
                throw new ArgumentException("Inner errors collection cannot contain null elements.", nameof(innerErrors));
            }
        }
        if (metadata is null || metadata.Count == 0)
        {
            _metadata = null;
        }
        else
        {
            var metaBuilder = ImmutableDictionary.CreateBuilder<string, object>();
            foreach (var kvp in metadata)
            {
                ArgumentException.ThrowIfNullOrWhiteSpace(kvp.Key);
                metaBuilder[kvp.Key] = kvp.Value;
            }
            _metadata = metaBuilder.ToImmutable();
        }

        if (traceId is not null)
        {
            _traceId = traceId;
        }
        else if (Activity.Current is { } act)
        {
            _traceId = act.TraceId.ToHexString();
        }
    }

    // Private constructor used by fluent With* methods and CreateFromBuilder to avoid re-capturing
    // Activity.Current when copying an existing Error — the trace ID is already captured.
    private Error(
        string code,
        string description,
        ErrorType type,
        ErrorSeverity severity,
        ErrorRetryability retryability,
        string? descriptionKey,
        string? traceId,
        string? correlationId,
        ImmutableArray<Error> innerErrors,
        ImmutableDictionary<string, object>? metadata)
    {
        Code = code;
        Description = description;
        Type = type;
        Severity = severity;
        Retryability = retryability;
        DescriptionKey = descriptionKey;
        CorrelationId = correlationId;
        _traceId = traceId;
        _innerErrors = innerErrors;
        _metadata = metadata;
    }

    /// <summary>
    /// Creates an <see cref="Error"/> from <see cref="ErrorBuilder"/> state, bypassing argument
    /// validation (already validated by the builder) and avoiding re-capture of
    /// <see cref="Activity.Current"/> (the builder holds an explicit <paramref name="traceId"/> string
    /// if one was needed, or <see langword="null"/> if not set).
    /// </summary>
    /// <param name="code">The unique machine-readable error code.</param>
    /// <param name="description">The human-readable description for diagnostic logging.</param>
    /// <param name="type">The error category type.</param>
    /// <param name="severity">The error severity level.</param>
    /// <param name="retryability">The retry classification.</param>
    /// <param name="descriptionKey">The optional resource key for localized messages.</param>
    /// <param name="traceId">The optional distributed trace identifier string.</param>
    /// <param name="correlationId">The optional distributed correlation identifier string.</param>
    /// <param name="innerErrors">The collection of child errors composing this error.</param>
    /// <param name="metadata">The optional key-value metadata dictionary.</param>
    /// <returns>A new validated <see cref="Error"/> instance constructed from the builder state.</returns>
    /// <remarks>
    /// This is intentionally <see langword="internal"/> — it is only safe to call from
    /// <see cref="ErrorBuilder.Build()"/> where all invariants have already been enforced.
    /// The builder's <see cref="ImmutableArray{T}"/> of inner errors is stored directly.
    /// </remarks>
    internal static Error CreateFromBuilder(
        string code,
        string description,
        ErrorType type,
        ErrorSeverity severity,
        ErrorRetryability retryability,
        string? descriptionKey,
        string? traceId,
        string? correlationId,
        ImmutableArray<Error> innerErrors,
        ImmutableDictionary<string, object>? metadata)
    {
        var normalizedInners = innerErrors.IsDefaultOrEmpty ? ImmutableArray<Error>.Empty : innerErrors;
        for (int i = 0; i < normalizedInners.Length; i++)
        {
            if (normalizedInners[i] is null)
            {
                throw new ArgumentException("Inner errors collection cannot contain null elements.", nameof(innerErrors));
            }
        }

        return new Error(
            code, description, type, severity, retryability,
            descriptionKey,
            traceId,
            correlationId,
            normalizedInners,
            metadata switch
            {
                null or { Count: 0 } => null,
                _ => metadata
            });
    }

    /// <summary>
    /// Gets the immutable list of inner errors composing this error.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Returns <see cref="ImmutableArray{T}.Empty"/> when there are no inner errors — never <see langword="null"/>.
    /// </para>
    /// <para>
    /// Common usage patterns:
    /// <list type="bullet">
    ///   <item><description>Check for inner errors: <c>if (error.HasInnerErrors)</c> (preferred) or <c>if (!error.InnerErrors.IsEmpty)</c>.</description></item>
    ///   <item><description>Iterate: <c>foreach (var inner in error.InnerErrors)</c>.</description></item>
    ///   <item><description>Query with LINQ: <c>error.InnerErrors.Any(e => e.Code == "...")</c> (requires <c>using System.Linq</c>).</description></item>
    /// </list>
    /// </para>
    /// <para>
    /// Note that this property exposes <see cref="ImmutableArray{T}"/> directly rather than <see cref="IReadOnlyList{T}"/> to avoid boxing.
    /// </para>
    /// </remarks>
    public ImmutableArray<Error> InnerErrors => _innerErrors;

    /// <summary>Gets the immutable key-value metadata dictionary associated with this error.</summary>
    /// <remarks>
    /// <para>
    /// Metadata values accept any <see langword="object"/> and are stored as-is in memory.
    /// Prefer simple, serializable types (<see langword="string"/>, <see langword="int"/>,
    /// <see langword="bool"/>, <see cref="Guid"/>) for values you intend to serialize.
    /// </para>
    /// <para>
    /// Serialization type-loss warning: When this error is serialized and deserialized
    /// using the <c>EricksonLopez.Result.Serialization</c> package (<c>ErrorJsonConverter</c>),
    /// metadata values undergo type narrowing:
    /// <list type="bullet">
    ///   <item><description>JSON numbers are deserialized as <see langword="long"/> or <see langword="double"/> —
    ///         casting <c>(int)error.Metadata["orderId"]</c> throws <see cref="InvalidCastException"/>.</description></item>
    ///   <item><description><see cref="Guid"/>, <see cref="DateTime"/>, and other complex types
    ///         are serialized as strings and deserialized as <see langword="string"/> —
    ///         casting back to the original type throws <see cref="InvalidCastException"/>.</description></item>
    ///   <item><description>Only <see langword="bool"/>, <see langword="long"/>, <see langword="double"/>,
    ///         and <see langword="string"/> round-trip without loss.</description></item>
    /// </list>
    /// Design metadata with this constraint in mind, or avoid relying on type-specific casts
    /// after deserialization.
    /// </para>
    /// </remarks>
    public IReadOnlyDictionary<string, object> Metadata => _metadata ?? ImmutableDictionary<string, object>.Empty;

    /// <summary>Gets a value indicating whether this error contains one or more child errors.</summary>
    public bool HasInnerErrors => !_innerErrors.IsDefaultOrEmpty;

    /// <summary>Gets a value indicating whether this error contains metadata entries.</summary>
    public bool HasMetadata => _metadata is not null;

    /// <summary>
    /// Attempts to retrieve a metadata value by key and cast it to the specified type.
    /// </summary>
    /// <typeparam name="T">The expected type of the metadata value.</typeparam>
    /// <param name="key">The metadata key to look up. Must not be <see langword="null"/> or whitespace.</param>
    /// <param name="value">
    /// When this method returns, contains the metadata value cast to <typeparamref name="T"/> if found and valid;
    /// otherwise, the default value for the type.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if the key exists and its value can be cast to <typeparamref name="T"/>;
    /// otherwise, <see langword="false"/> if the key is not found or its value is <see langword="null"/>.
    /// </returns>
    /// <exception cref="ArgumentException"><paramref name="key"/> is <see langword="null"/>, empty, or consists only of white-space characters.</exception>
    /// <exception cref="InvalidCastException">The metadata key exists but the stored value cannot be cast to <typeparamref name="T"/>.</exception>
    /// <remarks>
    /// <para>
    /// Post-deserialization type narrowing: JSON deserialization via
    /// <c>EricksonLopez.Result.Serialization</c> narrows metadata types:
    /// <list type="bullet">
    ///   <item><description>JSON integers narrow to <see langword="long"/> (not <see langword="int"/>).</description></item>
    ///   <item><description><see cref="Guid"/> and <see cref="DateTime"/> narrow to <see langword="string"/>.</description></item>
    ///   <item><description>Only <see langword="bool"/>, <see langword="long"/>, <see langword="double"/>,
    ///         and <see langword="string"/> survive a JSON round-trip without type loss.</description></item>
    /// </list>
    /// </para>
    /// </remarks>
    /// <example>
    /// <code>
    /// // After JSON round-trip, int is stored as long:
    /// if (error.TryGetMetadata&lt;long&gt;("orderId", out var id))
    ///     Console.WriteLine(id);
    ///
    /// // In-memory (no round-trip), original types are preserved:
    /// if (error.TryGetMetadata&lt;Guid&gt;("correlationId", out var guid))
    ///     Console.WriteLine(guid);
    /// </code>
    /// </example>
    [System.Diagnostics.Contracts.Pure]
    public bool TryGetMetadata<T>(string key, out T? value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        if (_metadata is null || !_metadata.TryGetValue(key, out var raw) || raw is null)
        {
            value = default;
            return false;
        }

        if (raw is T typed)
        {
            value = typed;
            return true;
        }

        throw new InvalidCastException(
            $"Metadata key '{key}' has value of type '{raw.GetType().FullName}' which cannot be cast to '{typeof(T).FullName}'. " +
            "If this Error was deserialized from JSON, numeric types are narrowed to 'long'/'double' and " +
            "complex types (Guid, DateTime) are narrowed to 'string'. " +
            "Use the narrowed type in TryGetMetadata<T>, or avoid type-specific casts after deserialization.");
    }

    /// <summary>
    /// Retrieves a metadata value by key and casts it to the specified type.
    /// </summary>
    /// <typeparam name="T">The expected type of the metadata value.</typeparam>
    /// <param name="key">The metadata key to look up. Must not be <see langword="null"/> or whitespace.</param>
    /// <returns>The metadata value cast to <typeparamref name="T"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="key"/> is <see langword="null"/>, empty, or consists only of white-space characters.</exception>
    /// <exception cref="KeyNotFoundException">The metadata key does not exist in this error.</exception>
    /// <exception cref="InvalidCastException">The metadata key exists but the stored value is <see langword="null"/> or cannot be cast to <typeparamref name="T"/>.</exception>
    [System.Diagnostics.Contracts.Pure]
    public T GetMetadata<T>(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        if (_metadata is null || !_metadata.TryGetValue(key, out var raw))
            throw new KeyNotFoundException($"Metadata key '{key}' was not found in this Error.");

        if (raw is T typed)
            return typed;

        if (raw is null)
            throw new InvalidCastException(
                $"Metadata key '{key}' has a null value which cannot be cast to '{typeof(T).FullName}'.");

        throw new InvalidCastException(
            $"Metadata key '{key}' has value of type '{raw.GetType().FullName}' which cannot be cast to '{typeof(T).FullName}'. " +
            "If this Error was deserialized from JSON, numeric types are narrowed to 'long'/'double' and " +
            "complex types (Guid, DateTime) are narrowed to 'string'. " +
            "Use the narrowed type in GetMetadata<T>, or avoid type-specific casts after deserialization.");
    }

    /// <summary>
    /// Creates an immutable sentinel <see cref="Error"/> for use in <c>static readonly</c> error fields and catalogs.
    /// Unlike per-request error factory methods, <see cref="Sentinel"/> explicitly sets <see cref="TraceId"/> to
    /// <see langword="null"/> and never captures ambient <see cref="Activity.Current"/> context at static initialization time.
    /// </summary>
    /// <param name="code">The unique machine-readable error code.</param>
    /// <param name="description">The human-readable technical description.</param>
    /// <param name="type">The error category type. Defaults to <see cref="ErrorType.Failure"/>.</param>
    /// <param name="severity">The error severity level. Defaults to <see cref="ErrorSeverity.Error"/>.</param>
    /// <param name="retryability">The retry classification. Defaults to <see cref="ErrorRetryability.NotApplicable"/>.</param>
    /// <returns>A context-free sentinel <see cref="Error"/> instance safe for static caching across requests and tenants.</returns>
    /// <exception cref="ArgumentException"><paramref name="code"/> or <paramref name="description"/> is <see langword="null"/>, empty, or consists only of white-space characters.</exception>
    [Pure]
    public static Error Sentinel(
        string code,
        string description,
        ErrorType type = ErrorType.Failure,
        ErrorSeverity severity = ErrorSeverity.Error,
        ErrorRetryability retryability = ErrorRetryability.NotApplicable)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        return new Error(
            code,
            description,
            type,
            severity,
            retryability,
            descriptionKey: null,
            traceId: null,
            correlationId: null,
            innerErrors: ImmutableArray<Error>.Empty,
            metadata: null);
    }

    internal static Error CreateSentinel(
        string code,
        string description,
        ErrorType type,
        ErrorSeverity severity,
        ErrorRetryability retryability)
        => Sentinel(code, description, type, severity, retryability);

    /// <summary>Represents a sentinel non-error or empty error instance.</summary>
    public static readonly Error None = CreateSentinel("Error.None", "No error.", ErrorType.Failure, ErrorSeverity.Info, ErrorRetryability.NotApplicable);

    /// <summary>Represents a <see langword="null"/> value error instance.</summary>
    public static readonly Error NullValue = CreateSentinel("Error.NullValue", "A null value was provided.", ErrorType.Failure, ErrorSeverity.Error, ErrorRetryability.NotApplicable);

    /// <summary>Represents a standard validation error instance.</summary>
    public static readonly Error ValidationError = CreateSentinel("Error.Validation", "A validation error occurred.", ErrorType.Validation, ErrorSeverity.Warning, ErrorRetryability.NotApplicable);


    /// <summary>
    /// Creates an <see cref="ErrorBuilder"/> initialized with the specified error code and description.
    /// </summary>
    /// <param name="code">The unique machine-readable error code. Must not be <see langword="null"/> or whitespace.</param>
    /// <param name="description">The human-readable technical description. Must not be <see langword="null"/> or whitespace.</param>
    /// <returns>An <see cref="ErrorBuilder"/> pre-seeded with the specified code and description.</returns>
    /// <exception cref="ArgumentException"><paramref name="code"/> or <paramref name="description"/> is <see langword="null"/>, empty, or consists only of white-space characters.</exception>
    /// <example>
    /// <code>
    /// var error = Error.Create("Order.Expired", "The order has expired.")
    ///     .WithType(ErrorType.Domain)
    ///     .WithSeverity(ErrorSeverity.Warning)
    ///     .WithRetryability(ErrorRetryability.Permanent)
    ///     .WithCorrelationId(correlationId)
    ///     .WithMetadata("orderId", orderId)
    ///     .Build();
    /// </code>
    /// </example>
    [Pure]
    public static ErrorBuilder Create(string code, string description)
        => new(code, description);

    /// <summary>Creates a custom error with explicit classification, severity, retryability, tracing, and metadata.</summary>
    /// <param name="code">Non-empty machine-readable error code; cannot be <see langword="null"/> or whitespace.</param>
    /// <param name="description">Non-empty diagnostic description; cannot be <see langword="null"/> or whitespace.</param>
    /// <param name="type">Domain classification assigned to <see cref="Type"/>.</param>
    /// <param name="severity">Log/alert severity assigned to <see cref="Severity"/>. Defaults to <see cref="ErrorSeverity.Error"/>.</param>
    /// <param name="retryability">Transient retry policy assigned to <see cref="Retryability"/>. Defaults to <see cref="ErrorRetryability.NotApplicable"/>.</param>
    /// <param name="descriptionKey">Optional localization resource key, or <see langword="null"/>.</param>
    /// <param name="traceId">Optional trace identifier; when <see langword="null"/>, captures the ambient <see cref="Activity.TraceId"/> if active.</param>
    /// <param name="correlationId">Optional correlation identifier, or <see langword="null"/>.</param>
    /// <param name="innerErrors">Optional child errors (must contain no <see langword="null"/> elements), or <see langword="null"/> for empty.</param>
    /// <param name="metadata">Optional metadata dictionary (keys must be non-empty non-whitespace), or <see langword="null"/>.</param>
    /// <returns>A new immutable <see cref="Error"/> instance configured with the supplied attributes.</returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="code"/> or <paramref name="description"/> is <see langword="null"/>, empty, or consists only of white-space characters;
    /// <paramref name="innerErrors"/> contains a <see langword="null"/> element; or any key in <paramref name="metadata"/> is <see langword="null"/>, empty, or white-space.
    /// </exception>
    /// <remarks>
    /// For most use cases, prefer <see cref="Create(string, string)"/> with the fluent <see cref="ErrorBuilder"/> pattern.
    /// </remarks>
    [Pure]
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Advanced)]
    public static Error Custom(
        string code,
        string description,
        ErrorType type,
        ErrorSeverity severity = ErrorSeverity.Error,
        ErrorRetryability retryability = ErrorRetryability.NotApplicable,
        string? descriptionKey = null,
        string? traceId = null,
        string? correlationId = null,
        IReadOnlyList<Error>? innerErrors = null,
        IReadOnlyDictionary<string, object>? metadata = null)
        => new(code, description, type, severity, retryability, descriptionKey, traceId, correlationId, innerErrors, metadata);

    /// <summary>Creates a custom error with explicit classification, metadata, and child errors.</summary>
    /// <param name="code">Non-empty machine-readable error code; cannot be <see langword="null"/> or whitespace.</param>
    /// <param name="description">Non-empty diagnostic description; cannot be <see langword="null"/> or whitespace.</param>
    /// <param name="type">Domain classification assigned to <see cref="Type"/>.</param>
    /// <param name="severity">Log/alert severity assigned to <see cref="Severity"/>.</param>
    /// <param name="retryability">Transient retry policy assigned to <see cref="Retryability"/>.</param>
    /// <param name="metadata">Optional metadata dictionary (keys must be non-empty non-whitespace), or <see langword="null"/>.</param>
    /// <param name="innerErrors">Child errors composing this error; none may be <see langword="null"/>.</param>
    /// <returns>A new immutable <see cref="Error"/> instance configured with the supplied attributes.</returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="code"/> or <paramref name="description"/> is <see langword="null"/>, empty, or consists only of white-space characters;
    /// <paramref name="innerErrors"/> contains a <see langword="null"/> element; or any key in <paramref name="metadata"/> is <see langword="null"/>, empty, or white-space.
    /// </exception>
    /// <remarks>
    /// For most use cases, prefer <see cref="Create(string, string)"/> with the fluent <see cref="ErrorBuilder"/> pattern.
    /// </remarks>
    [Pure]
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Advanced)]
    public static Error Custom(
        string code,
        string description,
        ErrorType type,
        ErrorSeverity severity,
        ErrorRetryability retryability,
        IReadOnlyDictionary<string, object>? metadata,
        params Error[] innerErrors)
        => new(code, description, type, severity, retryability, metadata: metadata, innerErrors: innerErrors);

    /// <summary>Creates a new <see cref="Error"/> representing a general failure.</summary>
    /// <param name="code">The unique machine-readable error code.</param>
    /// <param name="description">The human-readable technical description.</param>
    /// <returns>A new <see cref="Error"/> instance with <see cref="ErrorType.Failure"/> type and <see cref="ErrorSeverity.Error"/> severity.</returns>
    /// <exception cref="ArgumentException"><paramref name="code"/> or <paramref name="description"/> is <see langword="null"/>, empty, or consists only of white-space characters.</exception>
    [Pure]
    public static Error Failure(string code, string description)
        => new(code, description, ErrorType.Failure, ErrorSeverity.Error);

    /// <summary>Creates a new <see cref="Error"/> representing a general failure wrapping child errors.</summary>
    /// <param name="code">The unique machine-readable error code.</param>
    /// <param name="description">The human-readable technical description.</param>
    /// <param name="innerErrors">The child errors caused by or contributing to this failure.</param>
    /// <returns>A new <see cref="Error"/> instance containing the specified child errors.</returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="code"/> or <paramref name="description"/> is <see langword="null"/>, empty, or consists only of white-space characters;
    /// or <paramref name="innerErrors"/> contains a <see langword="null"/> element.
    /// </exception>
    [Pure]
    public static Error Failure(string code, string description, params Error[] innerErrors)
        => new(code, description, ErrorType.Failure, ErrorSeverity.Error, innerErrors: innerErrors);

    /// <summary>Creates a new <see cref="Error"/> representing an input validation failure.</summary>
    /// <param name="code">The unique machine-readable error code.</param>
    /// <param name="description">The human-readable technical description.</param>
    /// <returns>A new <see cref="Error"/> instance with <see cref="ErrorType.Validation"/> type and <see cref="ErrorSeverity.Warning"/> severity.</returns>
    /// <exception cref="ArgumentException"><paramref name="code"/> or <paramref name="description"/> is <see langword="null"/>, empty, or consists only of white-space characters.</exception>
    [Pure]
    public static Error Validation(string code, string description)
        => new(code, description, ErrorType.Validation, ErrorSeverity.Warning);

    /// <summary>Creates a new <see cref="Error"/> representing an input validation failure wrapping child errors.</summary>
    /// <param name="code">Non-empty machine-readable error code; cannot be <see langword="null"/> or whitespace.</param>
    /// <param name="description">Non-empty diagnostic description; cannot be <see langword="null"/> or whitespace.</param>
    /// <param name="innerErrors">Child validation errors to attach; none may be <see langword="null"/>.</param>
    /// <returns>A new <see cref="Error"/> instance with <see cref="ErrorType.Validation"/>, <see cref="ErrorSeverity.Warning"/>, and the specified child errors.</returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="code"/> or <paramref name="description"/> is <see langword="null"/>, empty, or consists only of white-space characters;
    /// or <paramref name="innerErrors"/> contains a <see langword="null"/> element.
    /// </exception>
    [Pure]
    public static Error Validation(string code, string description, params Error[] innerErrors)
        => new(code, description, ErrorType.Validation, ErrorSeverity.Warning, innerErrors: innerErrors);

    /// <summary>Creates a new <see cref="Error"/> representing an input validation failure with metadata.</summary>
    /// <param name="code">The unique machine-readable error code.</param>
    /// <param name="description">The human-readable technical description.</param>
    /// <param name="metadata">Structured key-value metadata associated with the error.</param>
    /// <returns>A new <see cref="Error"/> instance with <see cref="ErrorType.Validation"/> type.</returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="code"/> or <paramref name="description"/> is <see langword="null"/>, empty, or consists only of white-space characters;
    /// or any key in <paramref name="metadata"/> is <see langword="null"/>, empty, or white-space.
    /// </exception>
    [Pure]
    public static Error Validation(string code, string description, IReadOnlyDictionary<string, object> metadata)
        => new(code, description, ErrorType.Validation, ErrorSeverity.Warning, metadata: metadata);

    /// <summary>Creates a new <see cref="Error"/> representing a missing or nonexistent resource.</summary>
    /// <param name="code">The unique machine-readable error code.</param>
    /// <param name="description">The human-readable technical description.</param>
    /// <returns>A new <see cref="Error"/> instance with <see cref="ErrorType.NotFound"/> type and <see cref="ErrorSeverity.Warning"/> severity.</returns>
    /// <exception cref="ArgumentException"><paramref name="code"/> or <paramref name="description"/> is <see langword="null"/>, empty, or consists only of white-space characters.</exception>
    [Pure]
    public static Error NotFound(string code, string description)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        if (!code.Contains('.'))
        {
            return NotFound($"{code}.NotFound", $"{code} with key '{description}' was not found.");
        }
        return new(code, description, ErrorType.NotFound, ErrorSeverity.Warning);
    }

    /// <summary>Creates a new <see cref="Error"/> representing a missing entity identified by name and key without heuristic code rewriting.</summary>
    /// <typeparam name="TKey">The entity identifier type.</typeparam>
    /// <param name="entityName">The domain entity name. Must not be <see langword="null"/> or whitespace.</param>
    /// <param name="key">The missing entity identifier value.</param>
    /// <returns>A new <see cref="Error"/> instance with code <c>{entityName}.NotFound</c> and <see cref="ErrorType.NotFound"/> type.</returns>
    /// <exception cref="ArgumentException"><paramref name="entityName"/> is <see langword="null"/>, empty, or consists only of white-space characters.</exception>
    [Pure]
    public static Error EntityNotFound<TKey>(string entityName, TKey key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(entityName);
        return new($"{entityName}.NotFound", $"{entityName} with key '{key}' was not found.", ErrorType.NotFound, ErrorSeverity.Warning);
    }

    /// <summary>Creates a new <see cref="Error"/> representing a missing entity identified by a strongly-typed ID.</summary>
    /// <typeparam name="TId">The strongly-typed identifier value type.</typeparam>
    /// <param name="entity">Domain entity name used to form <c>{entity}.NotFound</c>. Must not be <see langword="null"/> or whitespace.</param>
    /// <param name="id">Strongly-typed identifier value formatted into the error description.</param>
    /// <returns>A new <see cref="Error"/> instance with code <c>{entity}.NotFound</c>, <see cref="ErrorType.NotFound"/>, and <see cref="ErrorSeverity.Warning"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="entity"/> is <see langword="null"/>, empty, or consists only of white-space characters.</exception>
    [Pure]
    public static Error NotFound<TId>(string entity, TId id) where TId : struct
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(entity);
        return NotFound($"{entity}.NotFound", $"{entity} with Id '{id}' was not found.");
    }

    /// <summary>Creates a new <see cref="Error"/> representing a missing entity identified by a key.</summary>
    /// <param name="entityName">Domain entity name used to form <c>{entityName}.NotFound</c>. Must not be <see langword="null"/> or whitespace.</param>
    /// <param name="key">Identifier value formatted into the error description.</param>
    /// <returns>A new <see cref="Error"/> instance with code <c>{entityName}.NotFound</c>, <see cref="ErrorType.NotFound"/>, and <see cref="ErrorSeverity.Warning"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="entityName"/> is <see langword="null"/>, empty, or consists only of white-space characters.</exception>
    [Pure]
    public static Error NotFound(string entityName, object key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(entityName);
        return NotFound($"{entityName}.NotFound", $"{entityName} with key '{key}' was not found.");
    }

    /// <summary>Creates a new <see cref="Error"/> representing a state conflict with existing resources.</summary>
    /// <param name="code">The unique machine-readable error code.</param>
    /// <param name="description">The human-readable technical description.</param>
    /// <returns>A new <see cref="Error"/> instance with <see cref="ErrorType.Conflict"/> type and <see cref="ErrorSeverity.Warning"/> severity.</returns>
    /// <exception cref="ArgumentException"><paramref name="code"/> or <paramref name="description"/> is <see langword="null"/>, empty, or consists only of white-space characters.</exception>
    [Pure]
    public static Error Conflict(string code, string description)
        => new(code, description, ErrorType.Conflict, ErrorSeverity.Warning);

    /// <summary>Creates a new <see cref="Error"/> representing a conflict with metadata.</summary>
    /// <param name="code">The unique machine-readable error code.</param>
    /// <param name="description">The human-readable technical description.</param>
    /// <param name="metadata">Structured key-value metadata associated with the error.</param>
    /// <returns>A new <see cref="Error"/> instance with <see cref="ErrorType.Conflict"/> type.</returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="code"/> or <paramref name="description"/> is <see langword="null"/>, empty, or consists only of white-space characters;
    /// or any key in <paramref name="metadata"/> is <see langword="null"/>, empty, or white-space.
    /// </exception>
    [Pure]
    public static Error Conflict(string code, string description, IReadOnlyDictionary<string, object> metadata)
        => new(code, description, ErrorType.Conflict, ErrorSeverity.Warning, metadata: metadata);

    /// <summary>Creates a new <see cref="Error"/> representing an unauthenticated request requiring authentication.</summary>
    /// <param name="code">The unique machine-readable error code.</param>
    /// <param name="description">The human-readable technical description.</param>
    /// <returns>A new <see cref="Error"/> instance with <see cref="ErrorType.Unauthorized"/> type and <see cref="ErrorSeverity.Error"/> severity.</returns>
    /// <exception cref="ArgumentException"><paramref name="code"/> or <paramref name="description"/> is <see langword="null"/>, empty, or consists only of white-space characters.</exception>
    [Pure]
    public static Error Unauthorized(string code, string description)
        => new(code, description, ErrorType.Unauthorized, ErrorSeverity.Error);

    /// <summary>Creates a new <see cref="Error"/> representing an unauthenticated request requiring authentication.</summary>
    /// <param name="description">The human-readable technical description.</param>
    /// <returns>A new <see cref="Error"/> instance with <see cref="ErrorType.Unauthorized"/> type and <see cref="ErrorSeverity.Error"/> severity.</returns>
    /// <exception cref="ArgumentException"><paramref name="description"/> is <see langword="null"/>, empty, or consists only of white-space characters.</exception>
    [Pure]
    public static Error Unauthorized(string description)
        => Unauthorized("Error.Unauthorized", description);

    /// <summary>Creates a new <see cref="Error"/> representing an authorization or permission denial failure.</summary>
    /// <param name="code">The unique machine-readable error code.</param>
    /// <param name="description">The human-readable technical description.</param>
    /// <returns>A new <see cref="Error"/> instance with <see cref="ErrorType.Forbidden"/> type and <see cref="ErrorSeverity.Error"/> severity.</returns>
    /// <exception cref="ArgumentException"><paramref name="code"/> or <paramref name="description"/> is <see langword="null"/>, empty, or consists only of white-space characters.</exception>
    [Pure]
    public static Error Forbidden(string code, string description)
        => new(code, description, ErrorType.Forbidden, ErrorSeverity.Error);

    /// <summary>Creates a new <see cref="Error"/> representing a transient external service unavailability failure.</summary>
    /// <param name="code">The unique machine-readable error code.</param>
    /// <param name="description">The human-readable technical description.</param>
    /// <returns>A new <see cref="Error"/> instance with <see cref="ErrorType.Unavailable"/> type, <see cref="ErrorSeverity.Error"/> severity, and <see cref="ErrorRetryability.Transient"/> retryability.</returns>
    /// <exception cref="ArgumentException"><paramref name="code"/> or <paramref name="description"/> is <see langword="null"/>, empty, or consists only of white-space characters.</exception>
    [Pure]
    public static Error Unavailable(string code, string description)
        => new(code, description, ErrorType.Unavailable, ErrorSeverity.Error, retryability: ErrorRetryability.Transient);

    /// <summary>Creates a new <see cref="Error"/> representing an unexpected critical system failure.</summary>
    /// <param name="code">The unique machine-readable error code.</param>
    /// <param name="description">The human-readable technical description.</param>
    /// <returns>A new <see cref="Error"/> instance with <see cref="ErrorType.Unexpected"/> type and <see cref="ErrorSeverity.Critical"/> severity.</returns>
    /// <exception cref="ArgumentException"><paramref name="code"/> or <paramref name="description"/> is <see langword="null"/>, empty, or consists only of white-space characters.</exception>
    [Pure]
    public static Error Unexpected(string code, string description)
        => new(code, description, ErrorType.Unexpected, ErrorSeverity.Critical);

    /// <summary>Creates a new <see cref="Error"/> representing a business rule or domain invariant violation.</summary>
    /// <param name="code">The unique machine-readable error code.</param>
    /// <param name="description">The human-readable technical description.</param>
    /// <returns>A new <see cref="Error"/> instance with <see cref="ErrorType.Domain"/> type and <see cref="ErrorSeverity.Error"/> severity.</returns>
    /// <exception cref="ArgumentException"><paramref name="code"/> or <paramref name="description"/> is <see langword="null"/>, empty, or consists only of white-space characters.</exception>
    [Pure]
    public static Error Domain(string code, string description)
        => new(code, description, ErrorType.Domain, ErrorSeverity.Error);

    /// <summary>Creates a new <see cref="Error"/> representing a business rule or domain invariant violation (alias for <see cref="Domain(string, string)"/>).</summary>
    /// <param name="code">The unique machine-readable error code.</param>
    /// <param name="description">The human-readable technical description.</param>
    /// <returns>A new <see cref="Error"/> instance with <see cref="ErrorType.Domain"/> type and <see cref="ErrorSeverity.Error"/> severity.</returns>
    /// <exception cref="ArgumentException"><paramref name="code"/> or <paramref name="description"/> is <see langword="null"/>, empty, or consists only of white-space characters.</exception>
    [Pure]
    public static Error Business(string code, string description)
        => Domain(code, description);

    /// <summary>Creates a new <see cref="Error"/> representing an infrastructure, network, or database connectivity failure.</summary>
    /// <param name="code">The unique machine-readable error code.</param>
    /// <param name="description">The human-readable technical description.</param>
    /// <returns>A new <see cref="Error"/> instance with <see cref="ErrorType.Infrastructure"/> type, <see cref="ErrorSeverity.Error"/> severity, and <see cref="ErrorRetryability.Transient"/> retryability.</returns>
    /// <exception cref="ArgumentException"><paramref name="code"/> or <paramref name="description"/> is <see langword="null"/>, empty, or consists only of white-space characters.</exception>
    [Pure]
    public static Error Infrastructure(string code, string description)
        => new(code, description, ErrorType.Infrastructure, ErrorSeverity.Error, retryability: ErrorRetryability.Transient);


    /// <summary>Creates a new <see cref="Error"/> copy containing the specified metadata entry.</summary>
    /// <param name="key">The metadata key to add or update. Must not be <see langword="null"/> or whitespace.</param>
    /// <param name="value">The metadata value to associate with the key.</param>
    /// <returns>A new <see cref="Error"/> instance with the added or updated metadata entry.</returns>
    /// <exception cref="ArgumentException"><paramref name="key"/> is <see langword="null"/>, empty, or consists only of white-space characters.</exception>
    /// <remarks>
    /// <para>
    /// Performance warning: Each call to <c>WithMetadata</c> creates a new <see cref="Error"/>
    /// instance and a new <see cref="ImmutableDictionary{TKey, TValue}"/> snapshot.
    /// Internally, this uses <c>ImmutableDictionary.Builder</c>: the add operation is O(log k) and
    /// <c>ToImmutable()</c> is O(k) where k is the current metadata count. Additionally, each call
    /// copies the fields of <see cref="Error"/>. Chaining n calls (for example,
    /// <c>.WithMetadata("a", 1).WithMetadata("b", 2).WithMetadata("c", 3)</c>) creates n intermediate
    /// Error copies — O(n·k) total cost, not O(n²) in the dictionary.
    /// For multiple metadata entries, use one of these alternatives:
    /// </para>
    /// <list type="bullet">
    ///   <item><description><see cref="WithMetadata(IReadOnlyDictionary{string, object})"/> — batch overload producing a single <see cref="Error"/> copy.</description></item>
    ///   <item><description><see cref="WithMetadata(IEnumerable{KeyValuePair{string, object}})"/> — enumerable overload producing a single <see cref="Error"/> copy.</description></item>
    ///   <item><description><see cref="ToBuilder"/> to <see cref="ErrorBuilder.WithMetadata(string, object)"/> to <see cref="ErrorBuilder.Build"/> — zero intermediate <see cref="Error"/> copies.</description></item>
    /// </list>
    /// </remarks>
    public Error WithMetadata(string key, object value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        // Use direct ToBuilder() on the ImmutableDictionary field to avoid intermediate allocation
        var builder = _metadata is not null
            ? _metadata.ToBuilder()
            : ImmutableDictionary.CreateBuilder<string, object>();
        builder[key] = value;
        return new Error(Code, Description, Type, Severity, Retryability, DescriptionKey, _traceId, CorrelationId, _innerErrors, builder.ToImmutable());
    }

    /// <summary>Creates a new <see cref="Error"/> copy containing the specified metadata entries.</summary>
    /// <param name="metadata">The dictionary of metadata entries to add. Cannot be <see langword="null"/>.</param>
    /// <returns>A new <see cref="Error"/> instance containing the merged metadata entries.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="metadata"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">Any key in <paramref name="metadata"/> is <see langword="null"/>, empty, or consists only of white-space characters.</exception>
    /// <remarks>
    /// This overload adds all entries in a single Error copy, using <c>ImmutableDictionary.Builder</c>
    /// to batch all additions before calling <c>ToImmutable()</c> once. Prefer this over chaining
    /// individual <see cref="WithMetadata(string, object)"/> calls when adding multiple entries.
    /// </remarks>
    public Error WithMetadata(IReadOnlyDictionary<string, object> metadata)
    {
        ArgumentNullException.ThrowIfNull(metadata);
        if (metadata.Count == 0) return this;
        var builder = _metadata is not null
            ? _metadata.ToBuilder()
            : ImmutableDictionary.CreateBuilder<string, object>();

        foreach (var kvp in metadata)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(kvp.Key);
            builder[kvp.Key] = kvp.Value;
        }

        return new Error(Code, Description, Type, Severity, Retryability, DescriptionKey, _traceId, CorrelationId, _innerErrors, builder.ToImmutable());
    }

    /// <summary>Creates a new <see cref="Error"/> copy containing the specified metadata entries from an enumerable source.</summary>
    /// <param name="metadata">The sequence of metadata entries to add. Cannot be <see langword="null"/>.</param>
    /// <returns>A new <see cref="Error"/> instance containing the merged metadata entries.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="metadata"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">Any key in <paramref name="metadata"/> is <see langword="null"/>, empty, or consists only of white-space characters.</exception>
    /// <remarks>
    /// This overload adds all entries in a single Error copy, using <c>ImmutableDictionary.Builder</c>
    /// to batch all additions before calling <c>ToImmutable()</c> once. Prefer this over chaining
    /// individual <see cref="WithMetadata(string, object)"/> calls when adding multiple entries.
    /// </remarks>
    public Error WithMetadata(IEnumerable<KeyValuePair<string, object>> metadata)
    {
        ArgumentNullException.ThrowIfNull(metadata);
        var builder = _metadata is not null
            ? _metadata.ToBuilder()
            : ImmutableDictionary.CreateBuilder<string, object>();
        bool added = false;
        foreach (var kvp in metadata)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(kvp.Key);
            builder[kvp.Key] = kvp.Value;
            added = true;
        }
        if (!added) return this;
        return new Error(Code, Description, Type, Severity, Retryability, DescriptionKey, _traceId, CorrelationId, _innerErrors, builder.ToImmutable());
    }

    /// <summary>
    /// Creates a new <see cref="Error"/> copy with the specified OpenTelemetry trace identifier string.
    /// This overrides both the ambient <see cref="Activity"/> trace ID and any previously captured value.
    /// </summary>
    /// <param name="traceId">The distributed trace identifier string, or <see langword="null"/> to clear the override.</param>
    /// <returns>A new <see cref="Error"/> instance with the updated trace identifier.</returns>
    /// <remarks>
    /// <para>
    /// Passing <see langword="null"/> clears the trace ID, removing it from
    /// serialized output. To explicitly clear the trace ID with a more intention-revealing call, use <see cref="ClearTraceId()"/>.
    /// </para>
    /// <para>
    /// To set a strongly-typed <see cref="ActivityTraceId"/> directly without extra string allocation, use
    /// <see cref="WithTraceId(ActivityTraceId)"/>.
    /// </para>
    /// </remarks>
    public Error WithTraceId(string? traceId)
        => new(Code, Description, Type, Severity, Retryability, DescriptionKey, traceId, CorrelationId, _innerErrors, _metadata);

    /// <summary>
    /// Creates a new <see cref="Error"/> copy with the specified strongly-typed <see cref="ActivityTraceId"/>.
    /// Reuses the underlying pre-allocated hex string via <see cref="ActivityTraceId.ToHexString"/>.
    /// </summary>
    /// <param name="traceId">The strongly-typed OpenTelemetry trace identifier.</param>
    /// <returns>A new <see cref="Error"/> instance with the updated trace identifier.</returns>
    public Error WithTraceId(ActivityTraceId traceId)
        => new(Code, Description, Type, Severity, Retryability, DescriptionKey, traceId.ToHexString(), CorrelationId, _innerErrors, _metadata);

    /// <summary>
    /// Creates a new <see cref="Error"/> copy with the trace ID cleared to <see langword="null"/>.
    /// </summary>
    /// <returns>A new <see cref="Error"/> instance without a trace identifier.</returns>
    /// <remarks>
    /// This is a more intention-revealing alternative to <c>WithTraceId((string?)null)</c>.
    /// </remarks>
    public Error ClearTraceId()
        => new(Code, Description, Type, Severity, Retryability, DescriptionKey, null, CorrelationId, _innerErrors, _metadata);

    /// <summary>Creates a new <see cref="Error"/> copy with the specified correlation identifier.</summary>
    /// <param name="correlationId">The correlation identifier to associate with the error, or <see langword="null"/> to clear it.</param>
    /// <returns>A new <see cref="Error"/> instance with the updated correlation identifier.</returns>
    public Error WithCorrelationId(string? correlationId)
        => new(Code, Description, Type, Severity, Retryability, DescriptionKey, _traceId, correlationId, _innerErrors, _metadata);

    /// <summary>Creates a new <see cref="Error"/> copy with the specified localization description key.</summary>
    /// <param name="descriptionKey">The localization resource key, or <see langword="null"/> to clear it.</param>
    /// <returns>A new <see cref="Error"/> instance with the updated description key.</returns>
    public Error WithDescriptionKey(string? descriptionKey)
        => new(Code, Description, Type, Severity, Retryability, descriptionKey, _traceId, CorrelationId, _innerErrors, _metadata);

    /// <summary>Creates a new <see cref="Error"/> copy with the specified retryability classification.</summary>
    /// <param name="retryability">The retry classification to apply.</param>
    /// <returns>A new <see cref="Error"/> instance with the updated retryability classification.</returns>
    public Error WithRetryability(ErrorRetryability retryability)
        => new(Code, Description, Type, Severity, retryability, DescriptionKey, _traceId, CorrelationId, _innerErrors, _metadata);

    /// <summary>
    /// Creates an <see cref="ErrorBuilder"/> pre-seeded with all fields of this <see cref="Error"/>,
    /// allowing efficient construction of a modified copy without chaining multiple <c>With*</c> calls
    /// (which each copy the full Error state).
    /// </summary>
    /// <returns>An <see cref="ErrorBuilder"/> configured with this error's state.</returns>
    /// <example>
    /// <code>
    /// var enriched = existingError.ToBuilder()
    ///     .WithMetadata("requestId", requestId)
    ///     .WithMetadata("userId", userId)
    ///     .Build();
    /// </code>
    /// </example>
    [Pure]
    public ErrorBuilder ToBuilder() => ErrorBuilder.FromError(this);


    internal const int MaxRecursionDepth = 32;

    /// <summary>
    /// Determines whether this error is semantically equal to another <see cref="Error"/> based on
    /// <see cref="Code"/>, <see cref="Description"/>, <see cref="Type"/>, <see cref="Severity"/>,
    /// <see cref="Retryability"/>, and constituent <see cref="InnerErrors"/>.
    /// </summary>
    /// <param name="other">The other <see cref="Error"/> to compare with this instance.</param>
    /// <returns><see langword="true"/> if both errors share the same semantic values; otherwise, <see langword="false"/>.</returns>
    /// <remarks>
    /// <para>
    /// This is a semantic equality check. Per-request diagnostic and contextual fields are
    /// intentionally excluded because they vary per request and do not determine whether two errors
    /// represent the same logical failure:
    /// <see cref="TraceId"/>, <see cref="CorrelationId"/>,
    /// <see cref="DescriptionKey"/>, and <see cref="Metadata"/>.
    /// </para>
    /// <para>
    /// <see cref="Retryability"/> and <see cref="InnerErrors"/> ARE included because they define
    /// the logical failure semantics (preventing unrelated composite errors produced by
    /// <see cref="Result.Combine(ReadOnlySpan{Result})"/> from colliding or silently deduplicating
    /// in <see cref="HashSet{T}"/>).
    /// </para>
    /// <para>
    /// Use <see cref="StrictEquals(Error?)"/> for deep structural equality that includes all fields
    /// including <see cref="TraceId"/>, <see cref="CorrelationId"/>, <see cref="Metadata"/>, and
    /// <see cref="InnerErrors"/>.
    /// </para>
    /// </remarks>
    public bool Equals(Error? other) => EqualsCore(this, other, depth: 0);

    private static bool EqualsCore(Error a, Error? b, int depth)
    {
        if (b is null) return false;
        if (ReferenceEquals(a, b)) return true;

        if (depth >= MaxRecursionDepth)
        {
            return EqualsIterative(a, b);
        }

        if (!ShallowFieldsEqual(a, b) || a.HasInnerErrors != b.HasInnerErrors)
            return false;

        if (a.HasInnerErrors)
        {
            var aInners = a.InnerErrors;
            var bInners = b.InnerErrors;
            if (aInners.Length != bInners.Length) return false;
            for (int i = 0; i < aInners.Length; i++)
            {
                if (!EqualsCore(aInners[i], bInners[i], depth + 1)) return false;
            }
        }

        return true;
    }

    private static bool EqualsIterative(Error rootA, Error rootB)
    {
        var stack = new Stack<(Error Left, Error Right)>();
        stack.Push((rootA, rootB));

        while (stack.Count > 0)
        {
            var (a, b) = stack.Pop();
            if (ReferenceEquals(a, b)) continue;
            if (!ShallowFieldsEqual(a, b) || a.HasInnerErrors != b.HasInnerErrors)
                return false;

            if (a.HasInnerErrors)
            {
                var aInners = a.InnerErrors;
                var bInners = b.InnerErrors;
                if (aInners.Length != bInners.Length) return false;
                for (int i = aInners.Length - 1; i >= 0; i--)
                {
                    stack.Push((aInners[i], bInners[i]));
                }
            }
        }

        return true;
    }

    private static bool ShallowFieldsEqual(Error a, Error b)
        => string.Equals(a.Code, b.Code, StringComparison.Ordinal)
           && string.Equals(a.Description, b.Description, StringComparison.Ordinal)
           && a.Type == b.Type
           && a.Severity == b.Severity
           && a.Retryability == b.Retryability;

    /// <inheritdoc/>
    public override bool Equals(object? obj) => Equals(obj as Error);

    /// <inheritdoc/>
    /// <remarks>
    /// <para>
    /// <see cref="GetHashCode"/> is computed from <see cref="Code"/>, <see cref="Description"/>,
    /// <see cref="Type"/>, <see cref="Severity"/>, <see cref="Retryability"/>, and when present,
    /// the constituent semantic fields of <see cref="InnerErrors"/> (bounded to <c>32</c> levels) so that
    /// composite errors with distinct constituent failures produce distinct hash codes.
    /// Per-request fields (<see cref="TraceId"/>, <see cref="CorrelationId"/>,
    /// <see cref="DescriptionKey"/>, <see cref="Metadata"/>) are excluded to match <see cref="Equals(Error?)"/>.
    /// </para>
    /// <para>
    /// Use <see cref="ErrorEqualityComparer"/> with <see cref="ErrorEqualityComparer.Strict"/> for
    /// deep structural equality (including trace IDs and metadata) in collections, or use
    /// <see cref="StrictEquals(Error?)"/> when comparing individual error instances.
    /// </para>
    /// </remarks>
    public override int GetHashCode()
    {
        if (!HasInnerErrors)
            return HashCode.Combine(Code, Description, Type, Severity, Retryability);

        var hash = new HashCode();
        AddSemanticHash(ref hash, this, depth: 0);
        return hash.ToHashCode();
    }

    private static void AddSemanticHash(ref HashCode hash, Error error, int depth)
    {
        hash.Add(error.Code, StringComparer.Ordinal);
        hash.Add(error.Description, StringComparer.Ordinal);
        hash.Add(error.Type);
        hash.Add(error.Severity);
        hash.Add(error.Retryability);

        if (error.HasInnerErrors)
        {
            var inners = error.InnerErrors;
            hash.Add(inners.Length);
            if (depth < MaxRecursionDepth)
            {
                for (int i = 0; i < inners.Length; i++)
                {
                    AddSemanticHash(ref hash, inners[i], depth + 1);
                }
            }
        }
    }

    /// <summary>
    /// Performs deep structural equality checking including all fields:
    /// <see cref="Code"/>, <see cref="Description"/>, <see cref="Type"/>, <see cref="Severity"/>,
    /// <see cref="Retryability"/>, <see cref="TraceId"/>, <see cref="CorrelationId"/>,
    /// <see cref="DescriptionKey"/>, <see cref="InnerErrors"/>, and <see cref="Metadata"/>.
    /// </summary>
    /// <param name="other">The other <see cref="Error"/> to compare with this instance.</param>
    /// <returns><see langword="true"/> if all fields and metadata match exactly; otherwise, <see langword="false"/>.</returns>
    [Pure]
    public bool StrictEquals(Error? other) => StrictEqualsCore(this, other, depth: 0);

    private static bool StrictEqualsCore(Error a, Error? b, int depth)
    {
        if (b is null) return false;
        if (ReferenceEquals(a, b)) return true;

        if (depth >= MaxRecursionDepth)
        {
            return StrictEqualsIterative(a, b);
        }

        if (!StrictNodeEqualsWithoutInners(a, b))
            return false;

        if (a.HasInnerErrors)
        {
            var aInners = a.InnerErrors;
            var bInners = b.InnerErrors;
            if (aInners.Length != bInners.Length) return false;
            for (int i = 0; i < aInners.Length; i++)
            {
                if (!StrictEqualsCore(aInners[i], bInners[i], depth + 1)) return false;
            }
        }

        return true;
    }

    private static bool StrictEqualsIterative(Error rootA, Error rootB)
    {
        var stack = new Stack<(Error Left, Error Right)>();
        stack.Push((rootA, rootB));

        while (stack.Count > 0)
        {
            var (a, b) = stack.Pop();
            if (ReferenceEquals(a, b)) continue;
            if (!StrictNodeEqualsWithoutInners(a, b))
                return false;

            if (a.HasInnerErrors)
            {
                var aInners = a.InnerErrors;
                var bInners = b.InnerErrors;
                if (aInners.Length != bInners.Length) return false;
                for (int i = aInners.Length - 1; i >= 0; i--)
                {
                    stack.Push((aInners[i], bInners[i]));
                }
            }
        }

        return true;
    }

    private static bool StrictNodeEqualsWithoutInners(Error a, Error b)
    {
        if (!ShallowFieldsEqual(a, b)) return false;
        if (a.IsStrictContextDifferent(b)) return false;
        if (a.HasInnerErrors != b.HasInnerErrors || a.HasMetadata != b.HasMetadata)
            return false;

        if (a.HasMetadata)
        {
            var aMeta = a.Metadata;
            var bMeta = b.Metadata;
            if (aMeta.Count != bMeta.Count) return false;
            foreach (var kvp in aMeta)
            {
                if (!bMeta.TryGetValue(kvp.Key, out var bVal) || !Equals(kvp.Value, bVal))
                    return false;
            }
        }

        return true;
    }

    /// <summary>Determines whether two <see cref="Error"/> instances are semantically equal.</summary>
    /// <param name="left">The first error to compare.</param>
    /// <param name="right">The second error to compare.</param>
    /// <returns><see langword="true"/> if both instances are equal; otherwise, <see langword="false"/>.</returns>
    /// <remarks>
    /// Checks <c>ReferenceEquals</c> first (fast path for same-instance comparisons),
    /// then delegates to <see cref="Equals(Error?)"/> for semantic equality.
    /// </remarks>
    public static bool operator ==(Error? left, Error? right)
    {
        if (ReferenceEquals(left, right)) return true;
        if (left is null || right is null) return false;
        return left.Equals(right);
    }

    /// <summary>Determines whether two <see cref="Error"/> instances are not equal.</summary>
    /// <param name="left">The first error to compare.</param>
    /// <param name="right">The second error to compare.</param>
    /// <returns><see langword="true"/> if the instances are not equal; otherwise, <see langword="false"/>.</returns>
    public static bool operator !=(Error? left, Error? right)
    {
        if (ReferenceEquals(left, right)) return false;
        if (left is null || right is null) return true;
        return !left.Equals(right);
    }

    /// <summary>Converts an <see cref="Error"/> implicitly to its <see cref="Code"/> string.</summary>
    /// <param name="error">The error instance to convert, or <see langword="null"/>.</param>
    /// <returns>The <see cref="Code"/> of <paramref name="error"/>, or <see cref="string.Empty"/> if <paramref name="error"/> is <see langword="null"/>.</returns>
    public static implicit operator string(Error error) => error?.Code ?? string.Empty;

    /// <inheritdoc/>
    public override string ToString() => ToStringCore(depth: 0, includeMetadata: true, redactSensitive: true);

    /// <summary>
    /// Formats a detailed diagnostic string representation of this <see cref="Error"/> with explicit control over metadata emission.
    /// </summary>
    /// <param name="includeMetadata">Whether to include <see cref="Metadata"/> entries (with sensitive keys redacted).</param>
    /// <returns>A single-line sanitized diagnostic representation of this error.</returns>
    [Pure]
    public string ToDetailedString(bool includeMetadata = false)
        => ToStringCore(depth: 0, includeMetadata: includeMetadata, redactSensitive: true);

    private string ToStringCore(int depth, bool includeMetadata, bool redactSensitive)
    {
        string? traceId = TraceId;
        string safeCode = SanitizeSingleLine(Code);
        string safeDesc = SanitizeSingleLine(Description);
        if (traceId is null && CorrelationId is null && (!includeMetadata || !HasMetadata) && !HasInnerErrors)
            return $"[{Type}] {safeCode}: {safeDesc}";

        var sb = new System.Text.StringBuilder();
        sb.Append('[').Append(Type).Append("] ").Append(safeCode).Append(": ").Append(safeDesc);

        if (traceId is not null)
            sb.Append(" | TraceId=").Append(SanitizeSingleLine(traceId));

        if (CorrelationId is not null)
            sb.Append(" | CorrelationId=").Append(SanitizeSingleLine(CorrelationId));

        if (includeMetadata && HasMetadata)
        {
            sb.Append(" | Metadata={");
            var metadata = Metadata;
            int count = metadata.Count;
            string[] rentedKeys = System.Buffers.ArrayPool<string>.Shared.Rent(count);
            try
            {
                int idx = 0;
                foreach (var key in metadata.Keys)
                    rentedKeys[idx++] = key;

                Array.Sort(rentedKeys, 0, count, StringComparer.Ordinal);
                for (int i = 0; i < count; i++)
                {
                    if (i > 0) sb.Append(", ");
                    string key = rentedKeys[i];
                    sb.Append(SanitizeSingleLine(key)).Append('=');
                    if (redactSensitive && IsSensitiveMetadataKey(key))
                    {
                        sb.Append("[REDACTED]");
                    }
                    else
                    {
                        string renderedVal = metadata[key]?.ToString() ?? string.Empty;
                        sb.Append(SanitizeSingleLine(renderedVal));
                    }
                }
            }
            finally
            {
                System.Buffers.ArrayPool<string>.Shared.Return(rentedKeys, clearArray: true);
            }

            sb.Append('}');
        }

        if (HasInnerErrors)
        {
            var inners = InnerErrors;
            if (depth >= 4)
            {
                sb.Append(" | InnerErrors=[").Append(inners.Length).Append(" nested]");
            }
            else
            {
                sb.Append(" | InnerErrors=[");
                for (int i = 0; i < inners.Length; i++)
                {
                    if (i > 0) sb.Append("; ");
                    sb.Append(inners[i].ToStringCore(depth + 1, includeMetadata, redactSensitive));
                }

                sb.Append(']');
            }
        }

        return sb.ToString();
    }

    internal static bool IsSensitiveMetadataKey(string key)
    {
        if (string.IsNullOrEmpty(key)) return false;
        return ContainsIgnoreCase(key, "password")
            || ContainsIgnoreCase(key, "passwd")
            || string.Equals(key, "pwd", StringComparison.OrdinalIgnoreCase)
            || ContainsIgnoreCase(key, "secret")
            || ContainsIgnoreCase(key, "token")
            || ContainsIgnoreCase(key, "apikey")
            || ContainsIgnoreCase(key, "api_key")
            || ContainsIgnoreCase(key, "api-key")
            || ContainsIgnoreCase(key, "authorization")
            || ContainsIgnoreCase(key, "connectionstring")
            || ContainsIgnoreCase(key, "connection_string")
            || ContainsIgnoreCase(key, "credential")
            || ContainsIgnoreCase(key, "privatekey")
            || ContainsIgnoreCase(key, "private_key")
            || string.Equals(key, "attemptedValue", StringComparison.OrdinalIgnoreCase)
            || string.Equals(key, "comparisonValue", StringComparison.OrdinalIgnoreCase);
    }

    private static bool ContainsIgnoreCase(string source, string value)
    {
        return source.Contains(value, StringComparison.OrdinalIgnoreCase);
    }

    private static string SanitizeSingleLine(string value)
    {
        for (int i = 0; i < value.Length; i++)
        {
            char c = value[i];
            if (c == '\r' || c == '\n' || c == '\0')
            {
                var sb = new System.Text.StringBuilder(value.Length);
                foreach (char ch in value)
                {
                    sb.Append(ch == '\r' || ch == '\n' || ch == '\0' ? ' ' : ch);
                }
                return sb.ToString();
            }
        }

        return value;
    }

    private bool IsStrictContextDifferent(Error other)
    {
        return !string.Equals(DescriptionKey, other.DescriptionKey, StringComparison.Ordinal)
            || !string.Equals(CorrelationId, other.CorrelationId, StringComparison.Ordinal)
            || !string.Equals(_traceId, other._traceId, StringComparison.Ordinal);
    }

    internal const string CategoryMetadataKey = "category";
    internal const string IsRetryableMetadataKey = "isRetryable";
    internal const string SuggestedActionMetadataKey = "suggestedAction";
    internal const string RetryAfterMetadataKey = "retryAfter";
    internal const string DocumentationUrlMetadataKey = "documentationUrl";
    internal const string ValidationErrorsMetadataKey = "validationErrors";
    internal const string RequestIdMetadataKey = "requestId";
    internal const string TimestampMetadataKey = "timestamp";
    internal const string SdkVersionMetadataKey = "sdkVersion";
    internal const string DetailsMetadataKey = "details";

    /// <summary>
    /// Gets the prescriptive suggested action or remediation instructions for this error, if specified.
    /// </summary>
    public string? SuggestedAction =>
        HasMetadata && Metadata.TryGetValue(SuggestedActionMetadataKey, out var value) ? value as string : null;

    /// <summary>
    /// Gets the cooldown duration before the operation may be retried, if specified.
    /// Supports both in-memory <see cref="TimeSpan"/> values and post-JSON round-trip string or numeric-second values.
    /// </summary>
    public TimeSpan? RetryAfter
    {
        get
        {
            if (!HasMetadata || !Metadata.TryGetValue(RetryAfterMetadataKey, out var value) || value is null)
            {
                return null;
            }

            return value switch
            {
                TimeSpan duration => duration,
                string text when TimeSpan.TryParse(text, CultureInfo.InvariantCulture, out var parsed) => parsed,
                int seconds => TimeSpan.FromSeconds(seconds),
                long seconds => TimeSpan.FromSeconds(seconds),
                double seconds when !double.IsNaN(seconds) && !double.IsInfinity(seconds) => TimeSpan.FromSeconds(seconds),
                _ => null
            };
        }
    }

    /// <summary>
    /// Gets the official documentation or resolution URL for this error, if specified.
    /// </summary>
    public string? DocumentationUrl =>
        HasMetadata && Metadata.TryGetValue(DocumentationUrlMetadataKey, out var value) ? value as string : null;

    /// <summary>
    /// Gets the granular field-level validation errors object or collection, if specified.
    /// </summary>
    public object? ValidationErrors =>
        HasMetadata && Metadata.TryGetValue(ValidationErrorsMetadataKey, out var value) ? value : null;

    /// <summary>
    /// Gets the distributed request identifier associated with this error, if specified.
    /// </summary>
    public string? RequestId =>
        HasMetadata && Metadata.TryGetValue(RequestIdMetadataKey, out var value) ? value?.ToString() : null;

    /// <summary>
    /// Gets the exact timestamp when this error occurred, if specified.
    /// Supports both in-memory <see cref="DateTimeOffset"/> values and post-JSON round-trip ISO-8601 strings.
    /// </summary>
    public DateTimeOffset? Timestamp
    {
        get
        {
            if (!HasMetadata || !Metadata.TryGetValue(TimestampMetadataKey, out var value) || value is null)
            {
                return null;
            }

            return value switch
            {
                DateTimeOffset ts => ts,
                DateTime dt => new DateTimeOffset(dt),
                string text when DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var parsed) => parsed,
                _ => null
            };
        }
    }

    /// <summary>
    /// Gets the immutable SDK version that generated this error, if specified.
    /// </summary>
    public string? SdkVersion =>
        HasMetadata && Metadata.TryGetValue(SdkVersionMetadataKey, out var value) ? value as string : null;

    /// <summary>
    /// Gets the semi-structured additional diagnostic details dictionary, if specified.
    /// </summary>
    public object? Details =>
        HasMetadata && Metadata.TryGetValue(DetailsMetadataKey, out var value) ? value : null;

    /// <summary>
    /// Gets the domain or regulatory error category string, if specified in metadata, or falls back to <see cref="Type"/> name.
    /// </summary>
    public string Category =>
        HasMetadata && Metadata.TryGetValue(CategoryMetadataKey, out var value) && value is string cat && !string.IsNullOrWhiteSpace(cat)
            ? cat
            : ErrorEnumStrings.ErrorTypeToString(Type);

    /// <summary>
    /// Gets a value indicating whether the operation that caused this error is retryable.
    /// Evaluates explicit metadata if present, or derives from <see cref="Retryability"/>.
    /// </summary>
    public bool IsRetryable =>
        HasMetadata && Metadata.TryGetValue(IsRetryableMetadataKey, out var value) && value is bool flag
            ? flag
            : Retryability == ErrorRetryability.Transient;

    /// <summary>
    /// Gets the primary inner causal <see cref="Error"/> if any inner errors are attached; otherwise <see langword="null"/>.
    /// </summary>
    public Error? InnerError => HasInnerErrors ? InnerErrors[0] : null;

    /// <summary>
    /// Creates a new <see cref="Error"/> copy with the specified category metadata.
    /// </summary>
    /// <param name="category">The category name, or <see langword="null"/>/whitespace to return this instance unchanged.</param>
    /// <returns>A new <see cref="Error"/> with the category metadata when non-empty; otherwise, this instance.</returns>
    public Error WithCategory(string? category) =>
        string.IsNullOrWhiteSpace(category) ? this : WithMetadata(CategoryMetadataKey, category!);

    /// <summary>
    /// Creates a new <see cref="Error"/> copy with the specified boolean retryability flag and corresponding <see cref="ErrorRetryability"/>.
    /// </summary>
    /// <param name="isRetryable"><see langword="true"/> to mark the error as transient and retryable; <see langword="false"/> for permanent.</param>
    /// <returns>A new <see cref="Error"/> with updated retryability classification and metadata.</returns>
    public Error WithIsRetryable(bool isRetryable) =>
        ToBuilder().WithIsRetryable(isRetryable).Build();

    /// <summary>
    /// Creates a new <see cref="Error"/> copy with the specified suggested action or user remediation instruction.
    /// </summary>
    /// <param name="suggestedAction">The suggested remediation text, or <see langword="null"/>/whitespace to return this instance unchanged.</param>
    /// <returns>A new <see cref="Error"/> with the suggested action metadata when non-empty; otherwise, this instance.</returns>
    public Error WithSuggestedAction(string? suggestedAction) =>
        string.IsNullOrWhiteSpace(suggestedAction) ? this : WithMetadata(SuggestedActionMetadataKey, suggestedAction!);

    /// <summary>
    /// Creates a new <see cref="Error"/> copy with the specified retry-after duration.
    /// </summary>
    /// <param name="retryAfter">The recommended cooldown duration before retrying, or <see langword="null"/> to return this instance unchanged.</param>
    /// <returns>A new <see cref="Error"/> with the retry-after metadata when specified; otherwise, this instance.</returns>
    public Error WithRetryAfter(TimeSpan? retryAfter) =>
        retryAfter.HasValue ? WithMetadata(RetryAfterMetadataKey, retryAfter.Value) : this;

    /// <summary>
    /// Creates a new <see cref="Error"/> copy with the specified documentation URL.
    /// </summary>
    /// <param name="documentationUrl">The documentation URL string, or <see langword="null"/>/whitespace to return this instance unchanged.</param>
    /// <returns>A new <see cref="Error"/> with the documentation URL metadata when non-empty; otherwise, this instance.</returns>
    public Error WithDocumentationUrl(string? documentationUrl) =>
        string.IsNullOrWhiteSpace(documentationUrl) ? this : WithMetadata(DocumentationUrlMetadataKey, documentationUrl!);

    /// <summary>
    /// Creates a new <see cref="Error"/> copy with the specified granular field validation errors.
    /// </summary>
    /// <param name="validationErrors">The structured validation errors payload, or <see langword="null"/> to return this instance unchanged.</param>
    /// <returns>A new <see cref="Error"/> with the validation errors metadata when non-null; otherwise, this instance.</returns>
    public Error WithValidationErrors(object? validationErrors) =>
        validationErrors is null ? this : WithMetadata(ValidationErrorsMetadataKey, validationErrors);

    /// <summary>
    /// Creates a new <see cref="Error"/> copy with the specified request identifier.
    /// </summary>
    /// <param name="requestId">The request identifier string, or <see langword="null"/>/whitespace to return this instance unchanged.</param>
    /// <returns>A new <see cref="Error"/> with the request ID metadata when non-empty; otherwise, this instance.</returns>
    public Error WithRequestId(string? requestId) =>
        string.IsNullOrWhiteSpace(requestId) ? this : WithMetadata(RequestIdMetadataKey, requestId!);

    /// <summary>
    /// Creates a new <see cref="Error"/> copy with the specified request identifier GUID.
    /// </summary>
    /// <param name="requestId">The request identifier GUID, or <see langword="null"/> to return this instance unchanged.</param>
    /// <returns>A new <see cref="Error"/> with the request ID metadata when specified; otherwise, this instance.</returns>
    public Error WithRequestId(Guid? requestId) =>
        requestId.HasValue ? WithMetadata(RequestIdMetadataKey, requestId.Value.ToString()) : this;

    /// <summary>
    /// Creates a new <see cref="Error"/> copy with the specified timestamp.
    /// </summary>
    /// <param name="timestamp">The occurrence timestamp, or <see langword="null"/> to return this instance unchanged.</param>
    /// <returns>A new <see cref="Error"/> with the timestamp metadata when specified; otherwise, this instance.</returns>
    public Error WithTimestamp(DateTimeOffset? timestamp) =>
        timestamp.HasValue ? WithMetadata(TimestampMetadataKey, timestamp.Value) : this;

    /// <summary>
    /// Creates a new <see cref="Error"/> copy with the specified SDK version.
    /// </summary>
    /// <param name="sdkVersion">The SDK version string, or <see langword="null"/>/whitespace to return this instance unchanged.</param>
    /// <returns>A new <see cref="Error"/> with the SDK version metadata when non-empty; otherwise, this instance.</returns>
    public Error WithSdkVersion(string? sdkVersion) =>
        string.IsNullOrWhiteSpace(sdkVersion) ? this : WithMetadata(SdkVersionMetadataKey, sdkVersion!);

    /// <summary>
    /// Creates a new <see cref="Error"/> copy with the specified additional diagnostic details.
    /// </summary>
    /// <param name="details">The diagnostic details payload, or <see langword="null"/> to return this instance unchanged.</param>
    /// <returns>A new <see cref="Error"/> with the details metadata when non-null; otherwise, this instance.</returns>
    public Error WithDetails(object? details) =>
        details is null ? this : WithMetadata(DetailsMetadataKey, details);

    /// <summary>
    /// Creates a new <see cref="Error"/> copy with the specified inner causal error attached.
    /// </summary>
    /// <param name="innerError">The inner causal error to append, or <see langword="null"/> to return this instance unchanged.</param>
    /// <returns>A new <see cref="Error"/> with <paramref name="innerError"/> appended when non-null; otherwise, this instance.</returns>
    public Error WithInnerError(Error? innerError) =>
        innerError is null ? this : ToBuilder().WithInnerError(innerError).Build();
}
