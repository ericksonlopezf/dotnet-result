// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics;

namespace EricksonLopez.Result;

/// <summary>
/// Represents a fluent, stack-allocated builder for constructing <see cref="Error"/> instances with multiple optional properties.
/// The builder struct itself incurs no heap allocation; however, <see cref="WithMetadata(string, object)"/> and
/// <see cref="WithInnerError(Error)"/> allocate heap nodes in the backing <see cref="System.Collections.Immutable.ImmutableDictionary{TKey,TValue}"/>
/// and <see cref="System.Collections.Immutable.ImmutableArray{T}"/> respectively (O(log k) per entry for metadata).
/// Prefer this over the <see cref="Error"/> constructor when setting more than two optional fields,
/// or use <see cref="Error.ToBuilder"/> to create a modified copy of an existing <see cref="Error"/>.
/// </summary>
/// <remarks>
/// <para>
/// Value type semantics: <see cref="ErrorBuilder"/> is a <c>readonly struct</c> to avoid heap allocation.
/// Each <c>With*</c> method returns a modified copy of the builder. Always use it in a fluent chain
/// or reassign the return value:
/// <code>
/// var error = Error.Create("Order.Expired", "The order has expired.")
///     .WithType(ErrorType.Domain)
///     .WithSeverity(ErrorSeverity.Warning)
///     .WithRetryability(ErrorRetryability.Permanent)
///     .WithCorrelationId(correlationId)
///     .WithMetadata("orderId", orderId)
///     .Build();
/// </code>
/// </para>
/// <para>
/// Uninitialized default state: Do not construct <see cref="ErrorBuilder"/> via <c>default(ErrorBuilder)</c>.
/// All <c>With*</c> methods and <see cref="Build"/> throw <see cref="InvalidOperationException"/> when called
/// on an uninitialized builder; always initialize via <see cref="Error.Create(string, string)"/> or
/// <see cref="Error.ToBuilder"/>.
/// </para>
/// <para>
/// Copy cost per <c>With*()</c> call: <see cref="ErrorBuilder"/> is 80 bytes on 64-bit runtimes.
/// Each <c>With*()</c> call copies the struct on the stack to produce a new instance. For hot paths where error
/// construction occurs in a tight loop, consider:
/// <list type="bullet">
///   <item><description>Pre-building the <see cref="Error"/> once via <see cref="Error.Sentinel"/> if the error is reused.</description></item>
///   <item><description>Using <see cref="WithMetadata(IEnumerable{KeyValuePair{string, object}})"/>
///   to batch multiple metadata entries in a single call instead of chaining individual
///   <c>WithMetadata(string, object)</c> calls.</description></item>
///   <item><description>Using <see cref="WithInnerErrors(ImmutableArray{Error})"/> or <see cref="WithInnerErrors(IEnumerable{Error})"/> instead of
///   multiple <see cref="WithInnerError(Error)"/> calls to avoid O(n²) <c>ImmutableArray</c> copying.</description></item>
/// </list>
/// </para>
/// <para>
/// Thread safety: Not thread-safe; instances must not be mutated concurrently without external synchronization,
/// although each builder operation produces a distinct copy.
/// </para>
/// </remarks>
public readonly struct ErrorBuilder
{
    private readonly string _code;
    private readonly string _description;
    private readonly ErrorType _type;
    private readonly ErrorSeverity _severity;
    private readonly ErrorRetryability _retryability;
    private readonly string? _descriptionKey;
    private readonly string? _traceId;
    private readonly string? _correlationId;
    // Note: ImmutableArray<Error>.Add copies the underlying array on each call (O(n) per call, O(n^2) if chained).
    // For batch inner error addition, prefer WithInnerErrors(ImmutableArray<Error>) or WithInnerErrors(IEnumerable<Error>).
    private readonly ImmutableArray<Error> _innerErrors;
    private readonly ImmutableDictionary<string, object> _metadata;

    internal ErrorBuilder(string code, string description)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        _code = code;
        _description = description;
        _type = ErrorType.Failure;
        _severity = ErrorSeverity.Error;
        _retryability = ErrorRetryability.NotApplicable;
        _metadata = ImmutableDictionary<string, object>.Empty;
    }

    private ErrorBuilder(
        string code,
        string description,
        ErrorType type,
        ErrorSeverity severity,
        ErrorRetryability retryability,
        string? descriptionKey,
        string? traceId,
        string? correlationId,
        ImmutableArray<Error> innerErrors,
        ImmutableDictionary<string, object> metadata)
    {
        _code = code;
        _description = description;
        _type = type;
        _severity = severity;
        _retryability = retryability;
        _descriptionKey = descriptionKey;
        _traceId = traceId;
        _correlationId = correlationId;
        _innerErrors = innerErrors;
        _metadata = metadata;
    }

    internal static ErrorBuilder FromError(Error source)
    {
        return new ErrorBuilder(
            source.Code,
            source.Description,
            source.Type,
            source.Severity,
            source.Retryability,
            source.DescriptionKey,
            source.RawTraceId,
            source.CorrelationId,
            source.RawInnerErrors,
            source.RawMetadata ?? ImmutableDictionary<string, object>.Empty);
    }

    /// <summary>Sets the category type for the error being built.</summary>
    /// <param name="type">The error category type to assign.</param>
    /// <returns>A new <see cref="ErrorBuilder"/> instance with the specified error type.</returns>
    /// <exception cref="InvalidOperationException">The builder is an uninitialized <c>default(ErrorBuilder)</c> value.</exception>
    public ErrorBuilder WithType(ErrorType type)
    {
        ThrowIfUninitialized();
        return new(_code, _description, type, _severity, _retryability, _descriptionKey, _traceId, _correlationId, _innerErrors, _metadata);
    }

    /// <summary>Sets the severity level for the error being built.</summary>
    /// <param name="severity">The error severity level to assign.</param>
    /// <returns>A new <see cref="ErrorBuilder"/> instance with the specified severity level.</returns>
    /// <exception cref="InvalidOperationException">The builder is an uninitialized <c>default(ErrorBuilder)</c> value.</exception>
    public ErrorBuilder WithSeverity(ErrorSeverity severity)
    {
        ThrowIfUninitialized();
        return new(_code, _description, _type, severity, _retryability, _descriptionKey, _traceId, _correlationId, _innerErrors, _metadata);
    }

    /// <summary>Sets the retry classification for the error being built.</summary>
    /// <param name="retryability">The retry classification to assign.</param>
    /// <returns>A new <see cref="ErrorBuilder"/> instance with the specified retryability.</returns>
    /// <exception cref="InvalidOperationException">The builder is an uninitialized <c>default(ErrorBuilder)</c> value.</exception>
    public ErrorBuilder WithRetryability(ErrorRetryability retryability)
    {
        ThrowIfUninitialized();
        return new(_code, _description, _type, _severity, retryability, _descriptionKey, _traceId, _correlationId, _innerErrors, _metadata);
    }

    /// <summary>Sets an explicit distributed trace identifier string on the error being built.</summary>
    /// <param name="traceId">The distributed trace identifier string, or <see langword="null"/> to clear the override.</param>
    /// <returns>A new <see cref="ErrorBuilder"/> instance with the specified trace identifier.</returns>
    /// <exception cref="InvalidOperationException">The builder is an uninitialized <c>default(ErrorBuilder)</c> value.</exception>
    public ErrorBuilder WithTraceId(string? traceId)
    {
        ThrowIfUninitialized();
        return new(_code, _description, _type, _severity, _retryability, _descriptionKey, traceId, _correlationId, _innerErrors, _metadata);
    }

    /// <summary>
    /// Sets a strongly-typed <see cref="ActivityTraceId"/> on the error being built using its pre-allocated hex string.
    /// </summary>
    /// <param name="traceId">The strongly-typed OpenTelemetry trace identifier.</param>
    /// <returns>A new <see cref="ErrorBuilder"/> instance with the specified trace identifier.</returns>
    /// <exception cref="InvalidOperationException">The builder is an uninitialized <c>default(ErrorBuilder)</c> value.</exception>
    public ErrorBuilder WithTraceId(ActivityTraceId traceId)
    {
        ThrowIfUninitialized();
        return new(_code, _description, _type, _severity, _retryability, _descriptionKey, traceId.ToHexString(), _correlationId, _innerErrors, _metadata);
    }

    /// <summary>Sets the distributed correlation identifier on the error being built.</summary>
    /// <param name="correlationId">The correlation identifier to associate with the error, or <see langword="null"/> to clear it.</param>
    /// <returns>A new <see cref="ErrorBuilder"/> instance with the specified correlation identifier.</returns>
    /// <exception cref="InvalidOperationException">The builder is an uninitialized <c>default(ErrorBuilder)</c> value.</exception>
    public ErrorBuilder WithCorrelationId(string? correlationId)
    {
        ThrowIfUninitialized();
        return new(_code, _description, _type, _severity, _retryability, _descriptionKey, _traceId, correlationId, _innerErrors, _metadata);
    }

    /// <summary>Sets the localization resource key on the error being built.</summary>
    /// <param name="descriptionKey">The localization resource key, or <see langword="null"/> to clear it.</param>
    /// <returns>A new <see cref="ErrorBuilder"/> instance with the specified description key.</returns>
    /// <exception cref="InvalidOperationException">The builder is an uninitialized <c>default(ErrorBuilder)</c> value.</exception>
    public ErrorBuilder WithDescriptionKey(string? descriptionKey)
    {
        ThrowIfUninitialized();
        return new(_code, _description, _type, _severity, _retryability, descriptionKey, _traceId, _correlationId, _innerErrors, _metadata);
    }

    /// <summary>Adds or updates a single metadata key-value pair on the error being built.</summary>
    /// <param name="key">The metadata key to add or update. Must not be <see langword="null"/> or whitespace.</param>
    /// <param name="value">The metadata value to store.</param>
    /// <returns>A new <see cref="ErrorBuilder"/> instance containing the updated metadata.</returns>
    /// <exception cref="ArgumentException"><paramref name="key"/> is <see langword="null"/>, empty, or consists only of white-space characters.</exception>
    /// <exception cref="InvalidOperationException">The builder is an uninitialized <c>default(ErrorBuilder)</c> value.</exception>
    public ErrorBuilder WithMetadata(string key, object value)
    {
        ThrowIfUninitialized();
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        return new(_code, _description, _type, _severity, _retryability, _descriptionKey, _traceId, _correlationId, _innerErrors, _metadata.SetItem(key, value));
    }

    /// <summary>Adds multiple metadata key-value pairs in a single operation, avoiding repeated intermediate allocations.</summary>
    /// <param name="entries">The collection of metadata entries to add.</param>
    /// <returns>A new <see cref="ErrorBuilder"/> instance containing the merged metadata.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="entries"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">Any entry key in <paramref name="entries"/> is <see langword="null"/>, empty, or consists only of white-space characters.</exception>
    /// <exception cref="InvalidOperationException">The builder is an uninitialized <c>default(ErrorBuilder)</c> value.</exception>
    public ErrorBuilder WithMetadata(IEnumerable<KeyValuePair<string, object>> entries)
    {
        ThrowIfUninitialized();
        ArgumentNullException.ThrowIfNull(entries);

        var builder = _metadata.ToBuilder();
        foreach (var kvp in entries)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(kvp.Key);
            builder[kvp.Key] = kvp.Value;
        }

        return new(_code, _description, _type, _severity, _retryability, _descriptionKey, _traceId, _correlationId, _innerErrors, builder.ToImmutable());
    }

    /// <summary>Appends a child error to the error being built.</summary>
    /// <param name="innerError">The child error to add. Cannot be <see langword="null"/>.</param>
    /// <returns>A new <see cref="ErrorBuilder"/> instance containing the added child error.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="innerError"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The builder is an uninitialized <c>default(ErrorBuilder)</c> value.</exception>
    /// <remarks>
    /// Uses <see cref="ImmutableArray{T}.Add"/> which creates a new array of size n+1 and copies
    /// all existing elements — this is O(n) per call, resulting in O(n²) total cost when
    /// chaining multiple <c>WithInnerError</c> calls. For bulk inner error construction, prefer
    /// <see cref="WithInnerErrors(ImmutableArray{Error})"/> or <see cref="WithInnerErrors(IEnumerable{Error})"/>
    /// which append elements in a single copy operation.
    /// </remarks>
    public ErrorBuilder WithInnerError(Error innerError)
    {
        ThrowIfUninitialized();
        ArgumentNullException.ThrowIfNull(innerError);
        var newInnerErrors = _innerErrors.IsDefaultOrEmpty
            ? ImmutableArray.Create(innerError)
            : _innerErrors.Add(innerError);
        return new(_code, _description, _type, _severity, _retryability, _descriptionKey, _traceId, _correlationId, newInnerErrors, _metadata);
    }

    /// <summary>Appends an <see cref="ImmutableArray{T}"/> of child errors without boxing.</summary>
    /// <param name="innerErrors">The immutable array of child errors to add.</param>
    /// <returns>A new <see cref="ErrorBuilder"/> instance containing the added child errors.</returns>
    /// <exception cref="ArgumentException"><paramref name="innerErrors"/> contains a <see langword="null"/> element.</exception>
    /// <exception cref="InvalidOperationException">The builder is an uninitialized <c>default(ErrorBuilder)</c> value.</exception>
    public ErrorBuilder WithInnerErrors(ImmutableArray<Error> innerErrors)
    {
        ThrowIfUninitialized();
        if (innerErrors.IsDefaultOrEmpty)
        {
            return this;
        }

        for (int i = 0; i < innerErrors.Length; i++)
        {
            if (innerErrors[i] is null)
            {
                throw new ArgumentException("Inner errors collection cannot contain null elements.", nameof(innerErrors));
            }
        }

        var newInnerErrors = _innerErrors.IsDefaultOrEmpty
            ? innerErrors
            : _innerErrors.AddRange(innerErrors);
        return new(_code, _description, _type, _severity, _retryability, _descriptionKey, _traceId, _correlationId, newInnerErrors, _metadata);
    }

    /// <summary>Appends a collection of child errors to the error being built.</summary>
    /// <param name="innerErrors">The collection of child errors to add. Cannot be <see langword="null"/> or contain <see langword="null"/> elements.</param>
    /// <returns>A new <see cref="ErrorBuilder"/> instance containing the added child errors.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="innerErrors"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="innerErrors"/> contains a <see langword="null"/> element.</exception>
    /// <exception cref="InvalidOperationException">The builder is an uninitialized <c>default(ErrorBuilder)</c> value.</exception>
    /// <remarks>
    /// Uses <see cref="ImmutableArray{T}.AddRange(IEnumerable{T})"/> to append all elements in a single
    /// structural operation, avoiding repeated intermediate copies.
    /// </remarks>
    public ErrorBuilder WithInnerErrors(IEnumerable<Error> innerErrors)
    {
        ThrowIfUninitialized();
        ArgumentNullException.ThrowIfNull(innerErrors);

        var newInnerErrors = _innerErrors.IsDefaultOrEmpty
            ? ImmutableArray.CreateRange(innerErrors)
            : _innerErrors.AddRange(innerErrors);

        for (int i = 0; i < newInnerErrors.Length; i++)
        {
            if (newInnerErrors[i] is null)
            {
                throw new ArgumentException("Inner errors collection cannot contain null elements.", nameof(innerErrors));
            }
        }

        return new(_code, _description, _type, _severity, _retryability, _descriptionKey, _traceId, _correlationId, newInnerErrors, _metadata);
    }

    /// <summary>
    /// Creates the configured immutable <see cref="Error"/> instance.
    /// </summary>
    /// <returns>A new <see cref="Error"/> instance configured with the builder state.</returns>
    /// <exception cref="InvalidOperationException">The builder is an uninitialized <c>default(ErrorBuilder)</c> value.</exception>
    public Error Build()
    {
        ThrowIfUninitialized();

        return Error.CreateFromBuilder(
            _code,
            _description,
            _type,
            _severity,
            _retryability,
            _descriptionKey,
            _traceId,
            _correlationId,
            _innerErrors,
            _metadata);
    }

    internal void ThrowIfUninitialized()
    {
        if (_code is null)
        {
            throw new InvalidOperationException("Cannot operate on an uninitialized default ErrorBuilder. Always construct ErrorBuilder via Error.Create(code, description) or error.ToBuilder().");
        }
    }

    /// <summary>
    /// Attaches a category string to the error being built.
    /// </summary>
    /// <param name="category">The category name, or <see langword="null"/>/whitespace to leave unchanged.</param>
    /// <returns>A new <see cref="ErrorBuilder"/> with the category metadata when non-empty; otherwise, this instance.</returns>
    /// <exception cref="InvalidOperationException">The builder is an uninitialized <c>default(ErrorBuilder)</c> value.</exception>
    public ErrorBuilder WithCategory(string? category)
    {
        ThrowIfUninitialized();
        return string.IsNullOrWhiteSpace(category) ? this : WithMetadata(Error.CategoryMetadataKey, category!);
    }

    /// <summary>
    /// Configures whether the error being built represents a retryable operation.
    /// </summary>
    /// <param name="isRetryable"><see langword="true"/> to mark the error as transient and retryable; <see langword="false"/> for permanent.</param>
    /// <returns>A new <see cref="ErrorBuilder"/> with updated retryability classification and metadata.</returns>
    /// <exception cref="InvalidOperationException">The builder is an uninitialized <c>default(ErrorBuilder)</c> value.</exception>
    public ErrorBuilder WithIsRetryable(bool isRetryable)
    {
        ThrowIfUninitialized();
        return WithRetryability(isRetryable ? ErrorRetryability.Transient : ErrorRetryability.Permanent)
            .WithMetadata(Error.IsRetryableMetadataKey, isRetryable);
    }

    /// <summary>
    /// Attaches a prescriptive suggested action or remediation instructions to the error being built.
    /// </summary>
    /// <param name="suggestedAction">The suggested remediation text, or <see langword="null"/>/whitespace to leave unchanged.</param>
    /// <returns>A new <see cref="ErrorBuilder"/> with the suggested action metadata when non-empty; otherwise, this instance.</returns>
    /// <exception cref="InvalidOperationException">The builder is an uninitialized <c>default(ErrorBuilder)</c> value.</exception>
    public ErrorBuilder WithSuggestedAction(string? suggestedAction)
    {
        ThrowIfUninitialized();
        return string.IsNullOrWhiteSpace(suggestedAction) ? this : WithMetadata(Error.SuggestedActionMetadataKey, suggestedAction!);
    }

    /// <summary>
    /// Attaches a cooldown retry-after duration to the error being built.
    /// </summary>
    /// <param name="retryAfter">The recommended cooldown duration before retrying, or <see langword="null"/> to leave unchanged.</param>
    /// <returns>A new <see cref="ErrorBuilder"/> with the retry-after metadata when specified; otherwise, this instance.</returns>
    /// <exception cref="InvalidOperationException">The builder is an uninitialized <c>default(ErrorBuilder)</c> value.</exception>
    public ErrorBuilder WithRetryAfter(TimeSpan? retryAfter)
    {
        ThrowIfUninitialized();
        return retryAfter.HasValue ? WithMetadata(Error.RetryAfterMetadataKey, retryAfter.Value) : this;
    }

    /// <summary>
    /// Attaches an official documentation or resolution URL to the error being built.
    /// </summary>
    /// <param name="documentationUrl">The documentation URL string, or <see langword="null"/>/whitespace to leave unchanged.</param>
    /// <returns>A new <see cref="ErrorBuilder"/> with the documentation URL metadata when non-empty; otherwise, this instance.</returns>
    /// <exception cref="InvalidOperationException">The builder is an uninitialized <c>default(ErrorBuilder)</c> value.</exception>
    public ErrorBuilder WithDocumentationUrl(string? documentationUrl)
    {
        ThrowIfUninitialized();
        return string.IsNullOrWhiteSpace(documentationUrl) ? this : WithMetadata(Error.DocumentationUrlMetadataKey, documentationUrl!);
    }

    /// <summary>
    /// Attaches granular field validation errors to the error being built.
    /// </summary>
    /// <param name="validationErrors">The structured validation errors payload, or <see langword="null"/> to leave unchanged.</param>
    /// <returns>A new <see cref="ErrorBuilder"/> with the validation errors metadata when non-null; otherwise, this instance.</returns>
    /// <exception cref="InvalidOperationException">The builder is an uninitialized <c>default(ErrorBuilder)</c> value.</exception>
    public ErrorBuilder WithValidationErrors(object? validationErrors)
    {
        ThrowIfUninitialized();
        return validationErrors is null ? this : WithMetadata(Error.ValidationErrorsMetadataKey, validationErrors);
    }

    /// <summary>
    /// Attaches a request identifier string to the error being built.
    /// </summary>
    /// <param name="requestId">The request identifier string, or <see langword="null"/>/whitespace to leave unchanged.</param>
    /// <returns>A new <see cref="ErrorBuilder"/> with the request ID metadata when non-empty; otherwise, this instance.</returns>
    /// <exception cref="InvalidOperationException">The builder is an uninitialized <c>default(ErrorBuilder)</c> value.</exception>
    public ErrorBuilder WithRequestId(string? requestId)
    {
        ThrowIfUninitialized();
        return string.IsNullOrWhiteSpace(requestId) ? this : WithMetadata(Error.RequestIdMetadataKey, requestId!);
    }

    /// <summary>
    /// Attaches a request identifier GUID to the error being built.
    /// </summary>
    /// <param name="requestId">The request identifier GUID, or <see langword="null"/> to leave unchanged.</param>
    /// <returns>A new <see cref="ErrorBuilder"/> with the request ID metadata when specified; otherwise, this instance.</returns>
    /// <exception cref="InvalidOperationException">The builder is an uninitialized <c>default(ErrorBuilder)</c> value.</exception>
    public ErrorBuilder WithRequestId(Guid? requestId)
    {
        ThrowIfUninitialized();
        return requestId.HasValue ? WithMetadata(Error.RequestIdMetadataKey, requestId.Value.ToString()) : this;
    }

    /// <summary>
    /// Attaches an exact occurrence timestamp to the error being built.
    /// </summary>
    /// <param name="timestamp">The occurrence timestamp, or <see langword="null"/> to leave unchanged.</param>
    /// <returns>A new <see cref="ErrorBuilder"/> with the timestamp metadata when specified; otherwise, this instance.</returns>
    /// <exception cref="InvalidOperationException">The builder is an uninitialized <c>default(ErrorBuilder)</c> value.</exception>
    public ErrorBuilder WithTimestamp(DateTimeOffset? timestamp)
    {
        ThrowIfUninitialized();
        return timestamp.HasValue ? WithMetadata(Error.TimestampMetadataKey, timestamp.Value) : this;
    }

    /// <summary>
    /// Attaches an emitting SDK version to the error being built.
    /// </summary>
    /// <param name="sdkVersion">The SDK version string, or <see langword="null"/>/whitespace to leave unchanged.</param>
    /// <returns>A new <see cref="ErrorBuilder"/> with the SDK version metadata when non-empty; otherwise, this instance.</returns>
    /// <exception cref="InvalidOperationException">The builder is an uninitialized <c>default(ErrorBuilder)</c> value.</exception>
    public ErrorBuilder WithSdkVersion(string? sdkVersion)
    {
        ThrowIfUninitialized();
        return string.IsNullOrWhiteSpace(sdkVersion) ? this : WithMetadata(Error.SdkVersionMetadataKey, sdkVersion!);
    }

    /// <summary>
    /// Attaches semi-structured diagnostic details to the error being built.
    /// </summary>
    /// <param name="details">The diagnostic details payload, or <see langword="null"/> to leave unchanged.</param>
    /// <returns>A new <see cref="ErrorBuilder"/> with the details metadata when non-null; otherwise, this instance.</returns>
    /// <exception cref="InvalidOperationException">The builder is an uninitialized <c>default(ErrorBuilder)</c> value.</exception>
    public ErrorBuilder WithDetails(object? details)
    {
        ThrowIfUninitialized();
        return details is null ? this : WithMetadata(Error.DetailsMetadataKey, details);
    }
}
