// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using EricksonLopez.Result;

namespace EricksonLopez.Result.Serialization;

/// <summary>
/// Represents an AOT-compliant <see cref="JsonConverter{T}"/> for <see cref="Error"/>.
/// Uses manual property matching and switch-based enum parsing to avoid reflection in NativeAOT scenarios.
/// </summary>
public sealed class ErrorJsonConverter : JsonConverter<Error>
{
    /// <summary>Represents the maximum allowed recursion depth to prevent stack overflow denial-of-service.</summary>
    public const int MaxAllowedDepth = 32;

    /// <summary>Represents the maximum allowed element count per metadata collection or object to prevent breadth denial-of-service.</summary>
    public const int MaxMetadataBreadth = 1024;

    private readonly bool _strictEnums;

    /// <summary>
    /// Initializes a new instance of the <see cref="ErrorJsonConverter"/> class.
    /// </summary>
    public ErrorJsonConverter()
        : this(strictEnums: false)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ErrorJsonConverter"/> class with configurable enum validation strictness.
    /// </summary>
    /// <param name="strictEnums">
    /// When <see langword="true"/>, unrecognized <c>type</c>, <c>severity</c>, or <c>retryability</c> strings throw <see cref="JsonException"/>
    /// instead of falling back to defaults.
    /// </param>
    public ErrorJsonConverter(bool strictEnums)
    {
        _strictEnums = strictEnums;
    }

    /// <summary>
    /// Reads and converts a JSON object into an <see cref="Error"/> instance within configured depth and breadth limits.
    /// </summary>
    /// <param name="reader">The UTF-8 JSON reader positioned at the start of the object.</param>
    /// <param name="typeToConvert">The target type to convert.</param>
    /// <param name="options">Serializer options controlling depth limits and formatting.</param>
    /// <returns>The deserialized <see cref="Error"/> instance.</returns>
    /// <exception cref="JsonException">The JSON payload is malformed, missing required fields, violates depth or breadth limits, or contains invalid enum values in strict mode.</exception>
    public override Error Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        => ReadCore(ref reader, options, depth: 0, GetEffectiveMaxDepth(options));

    internal static bool TryReadNextSignificantToken(ref Utf8JsonReader reader)
    {
        while (reader.Read())
        {
            if (reader.TokenType != JsonTokenType.Comment)
            {
                return true;
            }
        }

        return false;
    }

    private static int GetEffectiveMaxDepth(JsonSerializerOptions? options)
    {
        int configured = options?.MaxDepth ?? 0;
        return configured > 0 ? Math.Min(MaxAllowedDepth, configured) : MaxAllowedDepth;
    }

    private Error ReadCore(ref Utf8JsonReader reader, JsonSerializerOptions options, int depth, int maxDepth)
    {
        if (depth > maxDepth)
        {
            throw new JsonException($"Maximum Error nesting depth of {maxDepth} exceeded.");
        }

        if (reader.TokenType != JsonTokenType.StartObject)
        {
            throw new JsonException("Expected StartObject token.");
        }

        string? code = null;
        string? description = null;
        string? descriptionKey = null;
        string? traceId = null;
        string? correlationId = null;
        ErrorType type = ErrorType.Failure;
        ErrorSeverity severity = ErrorSeverity.Error;
        ErrorRetryability retryability = ErrorRetryability.NotApplicable;
        List<Error>? innerErrors = null;
        Dictionary<string, object>? metadata = null;

        bool closedObject = false;
        while (reader.Read())
        {
            if (reader.TokenType == JsonTokenType.EndObject)
            {
                closedObject = true;
                break;
            }

            if (reader.TokenType == JsonTokenType.Comment)
            {
                continue;
            }

            if (reader.TokenType == JsonTokenType.PropertyName)
            {
                var propertyName = reader.GetString();
                if (!TryReadNextSignificantToken(ref reader))
                {
                    throw new JsonException($"Unexpected end of JSON while reading property '{propertyName}'.");
                }

                switch (propertyName?.ToLowerInvariant())
                {
                    case "code":
                        code = ReadNullableString(ref reader, "code");
                        break;
                    case "description":
                        description = ReadNullableString(ref reader, "description");
                        break;
                    case "descriptionkey":
                        descriptionKey = ReadNullableString(ref reader, "descriptionKey");
                        break;
                    case "type":
                        type = ParseErrorType(ReadNullableString(ref reader, "type"), _strictEnums);
                        break;
                    case "severity":
                        severity = ParseErrorSeverity(ReadNullableString(ref reader, "severity"), _strictEnums);
                        break;
                    case "retryability":
                        retryability = ParseErrorRetryability(ReadNullableString(ref reader, "retryability"), _strictEnums);
                        break;
                    case "traceid":
                        traceId = ReadNullableString(ref reader, "traceId");
                        break;
                    case "correlationid":
                        correlationId = ReadNullableString(ref reader, "correlationId");
                        break;
                    case "innererrors":
                        innerErrors = ReadInnerErrors(ref reader, options, depth, maxDepth);
                        break;
                    case "metadata":
                        if (reader.TokenType == JsonTokenType.StartObject)
                        {
                            metadata = ReadMetadataObject(ref reader, depth + 1, maxDepth);
                        }
                        else if (!reader.TrySkip())
                        {
                            throw new JsonException("Unexpected end of JSON while skipping 'metadata' property.");
                        }
                        break;
                    default:
                        if (!reader.TrySkip())
                        {
                            throw new JsonException($"Unexpected end of JSON while skipping property '{propertyName}'.");
                        }
                        break;
                }
            }
        }

        if (!closedObject)
        {
            throw new JsonException("Unexpected end of JSON while reading Error object.");
        }

        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(description))
        {
            throw new JsonException("Missing required fields 'code' or 'description'.");
        }

        var builder = Error.Create(code!, description!)
            .WithType(type)
            .WithSeverity(severity)
            .WithRetryability(retryability)
            .WithTraceId(traceId)
            .WithCorrelationId(correlationId);

        if (descriptionKey is not null)
        {
            builder = builder.WithDescriptionKey(descriptionKey);
        }

        if (innerErrors is { Count: > 0 })
        {
            builder = builder.WithInnerErrors(innerErrors);
        }

        if (metadata is { Count: > 0 })
        {
            builder = builder.WithMetadata(metadata);
        }

        return builder.Build();
    }

    private static string? ReadNullableString(ref Utf8JsonReader reader, string propertyName) => reader.TokenType switch
    {
        JsonTokenType.String => reader.GetString(),
        JsonTokenType.Null => null,
        _ => throw new JsonException($"Expected string or null token for property '{propertyName}', but found {reader.TokenType}.")
    };

    private List<Error>? ReadInnerErrors(ref Utf8JsonReader reader, JsonSerializerOptions options, int depth, int maxDepth)
    {
        if (reader.TokenType != JsonTokenType.StartArray)
        {
            if (!reader.TrySkip())
            {
                throw new JsonException("Unexpected end of JSON while skipping 'innerErrors' property.");
            }
            return null;
        }

        var innerErrors = new List<Error>();
        while (true)
        {
            if (!reader.Read())
            {
                throw new JsonException("Unexpected end of JSON while reading 'innerErrors' array.");
            }

            if (reader.TokenType == JsonTokenType.EndArray)
            {
                break;
            }

            if (reader.TokenType == JsonTokenType.Comment)
            {
                continue;
            }

            if (innerErrors.Count >= MaxMetadataBreadth)
            {
                throw new JsonException($"Maximum InnerErrors count of {MaxMetadataBreadth} exceeded.");
            }

            var innerError = ReadCore(ref reader, options, depth + 1, maxDepth);
            if (innerError is not null)
            {
                innerErrors.Add(innerError);
            }
        }

        return innerErrors;
    }

    /// <summary>
    /// Writes an <see cref="Error"/> instance (including inner errors and metadata) as JSON.
    /// </summary>
    /// <param name="writer">The UTF-8 JSON writer to emit into.</param>
    /// <param name="value">The <see cref="Error"/> instance to serialize, or <see langword="null"/> to write a JSON null token.</param>
    /// <param name="options">Serializer options controlling depth limits and formatting.</param>
    /// <exception cref="JsonException">The error graph exceeds the maximum allowed recursion depth.</exception>
    public override void Write(Utf8JsonWriter writer, Error value, JsonSerializerOptions options)
    {
        if (value is null)
        {
            writer.WriteNullValue();
            return;
        }

        WriteCore(writer, value, options, depth: 0, GetEffectiveMaxDepth(options));
    }

    private static void WriteCore(Utf8JsonWriter writer, Error value, JsonSerializerOptions options, int depth, int maxDepth)
    {
        if (depth > maxDepth)
        {
            throw new JsonException($"Maximum Error nesting depth of {maxDepth} exceeded.");
        }

        writer.WriteStartObject();
        writer.WriteString("code", value.Code);
        writer.WriteString("description", value.Description);
        writer.WriteString("type", ErrorTypeToString(value.Type));
        writer.WriteString("severity", ErrorSeverityToString(value.Severity));
        writer.WriteString("retryability", ErrorRetryabilityToString(value.Retryability));
        if (value.DescriptionKey is not null) writer.WriteString("descriptionKey", value.DescriptionKey);
        if (value.TraceId is not null) writer.WriteString("traceId", value.TraceId);
        if (value.CorrelationId is not null) writer.WriteString("correlationId", value.CorrelationId);

        if (value.HasInnerErrors)
        {
            writer.WritePropertyName("innerErrors");
            writer.WriteStartArray();
            foreach (var inner in value.InnerErrors)
            {
                WriteCore(writer, inner, options, depth + 1, maxDepth);
            }
            writer.WriteEndArray();
        }

        if (value.HasMetadata)
        {
            writer.WritePropertyName("metadata");
            writer.WriteStartObject();
            foreach (var kvp in value.Metadata)
            {
                writer.WritePropertyName(kvp.Key);
                WriteMetadataValue(writer, kvp.Value, depth + 1, maxDepth);
            }
            writer.WriteEndObject();
        }

        writer.WriteEndObject();
    }

    private static Dictionary<string, object> ReadMetadataObject(ref Utf8JsonReader reader, int valueDepth, int maxDepth)
    {
        var dict = new Dictionary<string, object>(StringComparer.Ordinal);
        while (true)
        {
            if (!reader.Read())
            {
                throw new JsonException("Unexpected end of JSON while reading Error metadata object.");
            }

            if (reader.TokenType == JsonTokenType.EndObject)
            {
                break;
            }

            if (reader.TokenType == JsonTokenType.Comment)
            {
                continue;
            }

            if (reader.TokenType == JsonTokenType.PropertyName)
            {
                var key = reader.GetString()!;
                if (string.IsNullOrWhiteSpace(key))
                {
                    throw new JsonException("Error metadata keys cannot be empty or whitespace.");
                }

                if (dict.Count >= MaxMetadataBreadth && !dict.ContainsKey(key))
                {
                    throw new JsonException($"Maximum Error metadata key count of {MaxMetadataBreadth} exceeded.");
                }

                if (!TryReadNextSignificantToken(ref reader))
                {
                    throw new JsonException($"Unexpected end of JSON while reading value for metadata key '{key}'.");
                }

                var value = ReadMetadataValue(ref reader, valueDepth, maxDepth);
                if (value is not null)
                {
                    dict[key] = value;
                }
            }
        }

        return dict;
    }

    private static object? ReadMetadataValue(ref Utf8JsonReader reader, int depth, int maxDepth)
    {
        if (depth > maxDepth)
        {
            throw new JsonException($"Maximum Error nesting depth of {maxDepth} exceeded.");
        }

        return reader.TokenType switch
        {
            JsonTokenType.String => reader.GetString(),
            JsonTokenType.Number => reader.TryGetInt64(out var l)
                ? (object)l
                : reader.TryGetUInt64(out var ul)
                    ? (object)ul
                    : (object)reader.GetDouble(),
            JsonTokenType.True => true,
            JsonTokenType.False => false,
            JsonTokenType.Null => null,
            JsonTokenType.StartArray => ReadMetadataArray(ref reader, depth, maxDepth),
            JsonTokenType.StartObject => ReadMetadataNestedObject(ref reader, depth, maxDepth),
            _ => null
        };
    }

    private static List<object?> ReadMetadataArray(ref Utf8JsonReader reader, int depth, int maxDepth)
    {
        var list = new List<object?>();
        while (true)
        {
            if (!reader.Read())
            {
                throw new JsonException("Unexpected end of JSON while reading Error metadata array.");
            }

            if (reader.TokenType == JsonTokenType.EndArray)
            {
                break;
            }

            if (reader.TokenType == JsonTokenType.Comment)
            {
                continue;
            }

            if (list.Count >= MaxMetadataBreadth)
            {
                throw new JsonException($"Maximum Error metadata array length of {MaxMetadataBreadth} exceeded.");
            }

            list.Add(ReadMetadataValue(ref reader, depth + 1, maxDepth));
        }

        return list;
    }

    private static Dictionary<string, object?> ReadMetadataNestedObject(ref Utf8JsonReader reader, int depth, int maxDepth)
    {
        var dict = new Dictionary<string, object?>(StringComparer.Ordinal);
        while (true)
        {
            if (!reader.Read())
            {
                throw new JsonException("Unexpected end of JSON while reading nested Error metadata object.");
            }

            if (reader.TokenType == JsonTokenType.EndObject)
            {
                break;
            }

            if (reader.TokenType == JsonTokenType.Comment)
            {
                continue;
            }

            if (reader.TokenType == JsonTokenType.PropertyName)
            {
                var key = reader.GetString()!;
                if (dict.Count >= MaxMetadataBreadth && !dict.ContainsKey(key))
                {
                    throw new JsonException($"Maximum Error metadata nested object key count of {MaxMetadataBreadth} exceeded.");
                }

                if (!TryReadNextSignificantToken(ref reader))
                {
                    throw new JsonException($"Unexpected end of JSON while reading value for nested metadata key '{key}'.");
                }

                dict[key] = ReadMetadataValue(ref reader, depth + 1, maxDepth);
            }
        }

        return dict;
    }

    private static void WriteMetadataValue(Utf8JsonWriter writer, object? value, int depth, int maxDepth)
    {
        if (depth > maxDepth)
        {
            throw new JsonException($"Maximum Error nesting depth of {maxDepth} exceeded.");
        }

        switch (value)
        {
            case null:
                writer.WriteNullValue();
                break;
            case string s:
                writer.WriteStringValue(s);
                break;
            case bool b:
                writer.WriteBooleanValue(b);
                break;
            case int i:
                writer.WriteNumberValue(i);
                break;
            case long l:
                writer.WriteNumberValue(l);
                break;
            case double d:
                writer.WriteNumberValue(d);
                break;
            case float f:
                writer.WriteNumberValue(f);
                break;
            case decimal m:
                writer.WriteNumberValue(m);
                break;
            case short sh:
                writer.WriteNumberValue(sh);
                break;
            case byte by:
                writer.WriteNumberValue(by);
                break;
            case uint ui:
                writer.WriteNumberValue(ui);
                break;
            case ulong ul:
                writer.WriteNumberValue(ul);
                break;
            case ushort us:
                writer.WriteNumberValue(us);
                break;
            case sbyte sb:
                writer.WriteNumberValue(sb);
                break;
            case DateTime dt:
                writer.WriteStringValue(dt.ToString("O", System.Globalization.CultureInfo.InvariantCulture));
                break;
            case DateTimeOffset dto:
                writer.WriteStringValue(dto.ToString("O", System.Globalization.CultureInfo.InvariantCulture));
                break;
            case Guid g:
                writer.WriteStringValue(g.ToString());
                break;
            case TimeSpan ts:
                writer.WriteStringValue(ts.ToString("c", System.Globalization.CultureInfo.InvariantCulture));
                break;
            case System.Collections.IDictionary dictionary:
                writer.WriteStartObject();
                foreach (System.Collections.DictionaryEntry entry in dictionary)
                {
                    writer.WritePropertyName(Convert.ToString(entry.Key, System.Globalization.CultureInfo.InvariantCulture)!);
                    WriteMetadataValue(writer, entry.Value, depth + 1, maxDepth);
                }
                writer.WriteEndObject();
                break;
            case System.Collections.IEnumerable enumerable:
                writer.WriteStartArray();
                foreach (var item in enumerable)
                {
                    WriteMetadataValue(writer, item, depth + 1, maxDepth);
                }
                writer.WriteEndArray();
                break;
            case IFormattable formattable:
                writer.WriteStringValue(formattable.ToString(null, System.Globalization.CultureInfo.InvariantCulture));
                break;
            default:
                writer.WriteStringValue(value.ToString() ?? string.Empty);
                break;
        }
    }

    private static ErrorType ParseErrorType(string? value, bool strict)
    {
        if (value is null || string.Equals(value, "Failure", StringComparison.OrdinalIgnoreCase)) return ErrorType.Failure;
        if (string.Equals(value, "Validation", StringComparison.OrdinalIgnoreCase)) return ErrorType.Validation;
        if (string.Equals(value, "NotFound", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(value, "not_found", StringComparison.OrdinalIgnoreCase)) return ErrorType.NotFound;
        if (string.Equals(value, "Conflict", StringComparison.OrdinalIgnoreCase)) return ErrorType.Conflict;
        if (string.Equals(value, "Unauthorized", StringComparison.OrdinalIgnoreCase)) return ErrorType.Unauthorized;
        if (string.Equals(value, "Forbidden", StringComparison.OrdinalIgnoreCase)) return ErrorType.Forbidden;
        if (string.Equals(value, "Unavailable", StringComparison.OrdinalIgnoreCase)) return ErrorType.Unavailable;
        if (string.Equals(value, "Unexpected", StringComparison.OrdinalIgnoreCase)) return ErrorType.Unexpected;
        if (string.Equals(value, "Domain", StringComparison.OrdinalIgnoreCase)) return ErrorType.Domain;
        if (string.Equals(value, "Infrastructure", StringComparison.OrdinalIgnoreCase)) return ErrorType.Infrastructure;
        if (string.Equals(value, "Custom", StringComparison.OrdinalIgnoreCase)) return ErrorType.Custom;
        if (strict)
        {
            throw new JsonException($"Unrecognized ErrorType value '{value}'.");
        }
        return ErrorType.Failure;
    }

    private static ErrorSeverity ParseErrorSeverity(string? value, bool strict)
    {
        if (value is null || string.Equals(value, "Error", StringComparison.OrdinalIgnoreCase)) return ErrorSeverity.Error;
        if (string.Equals(value, "Info", StringComparison.OrdinalIgnoreCase)) return ErrorSeverity.Info;
        if (string.Equals(value, "Warning", StringComparison.OrdinalIgnoreCase)) return ErrorSeverity.Warning;
        if (string.Equals(value, "Critical", StringComparison.OrdinalIgnoreCase)) return ErrorSeverity.Critical;
        if (strict)
        {
            throw new JsonException($"Unrecognized ErrorSeverity value '{value}'.");
        }
        return ErrorSeverity.Error;
    }

    private static ErrorRetryability ParseErrorRetryability(string? value, bool strict)
    {
        if (value is null ||
            string.Equals(value, "NotApplicable", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(value, "not_applicable", StringComparison.OrdinalIgnoreCase))
        {
            return ErrorRetryability.NotApplicable;
        }
        if (string.Equals(value, "Transient", StringComparison.OrdinalIgnoreCase)) return ErrorRetryability.Transient;
        if (string.Equals(value, "Permanent", StringComparison.OrdinalIgnoreCase)) return ErrorRetryability.Permanent;
        if (strict)
        {
            throw new JsonException($"Unrecognized ErrorRetryability value '{value}'.");
        }
        return ErrorRetryability.NotApplicable;
    }

    private static string ErrorTypeToString(ErrorType type)
        => ErrorEnumStrings.ErrorTypeToString(type);

    private static string ErrorSeverityToString(ErrorSeverity severity)
        => ErrorEnumStrings.ErrorSeverityToString(severity);

    private static string ErrorRetryabilityToString(ErrorRetryability retryability)
        => ErrorEnumStrings.ErrorRetryabilityToString(retryability);
}
