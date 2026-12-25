// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using EricksonLopez.Result;

namespace EricksonLopez.Result.Serialization;

/// <summary>
/// Represents a <see cref="JsonConverter{T}"/> for generic <see cref="Result{T}"/> instances.
/// </summary>
/// <typeparam name="T">The result value type.</typeparam>
public sealed class ResultOfTJsonConverter<T> : JsonConverter<Result<T>>
{
    private static readonly ErrorJsonConverter DefaultErrorConverter = new();
    private readonly JsonTypeInfo<T>? _typeInfo;

    /// <summary>
    /// Initializes a new instance of the <see cref="ResultOfTJsonConverter{T}"/> class using reflection-based serialization.
    /// </summary>
    /// <remarks>
    /// This parameterless constructor is incompatible with trimming and Native AOT because deserializing
    /// and serializing <typeparamref name="T"/> falls back to reflection. Prefer
    /// <see cref="ResultOfTJsonConverter{T}(JsonTypeInfo{T})"/> or the source-generated converter extensions
    /// in Native AOT and trimmed applications.
    /// </remarks>
    [RequiresUnreferencedCode(
        "ResultOfTJsonConverter<T>() uses reflection-based JSON serialization which is not trim-safe. " +
        "For NativeAOT or trimmed apps, use ResultOfTJsonConverter<T>(JsonTypeInfo<T>) instead.")]
    [RequiresDynamicCode(
        "ResultOfTJsonConverter<T>() uses reflection-based JSON serialization which may require " +
        "runtime code generation. For NativeAOT, use ResultOfTJsonConverter<T>(JsonTypeInfo<T>) instead.")]
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
    public ResultOfTJsonConverter() { }

    /// <summary>
    /// Initializes a new instance of the <see cref="ResultOfTJsonConverter{T}"/> class using the specified <see cref="JsonTypeInfo{T}"/>.
    /// </summary>
    /// <param name="typeInfo">The compile-time generated type info for <typeparamref name="T"/>.</param>
    /// <exception cref="ArgumentNullException"><paramref name="typeInfo"/> is <see langword="null"/>.</exception>
    public ResultOfTJsonConverter(JsonTypeInfo<T> typeInfo)
    {
        ArgumentNullException.ThrowIfNull(typeInfo);

        _typeInfo = typeInfo;
    }

    /// <summary>
    /// Reads and converts a JSON object into a <see cref="Result{T}"/> instance.
    /// </summary>
    /// <param name="reader">The UTF-8 JSON reader positioned at the start of the object.</param>
    /// <param name="typeToConvert">The target type to convert.</param>
    /// <param name="options">Serializer options used when <see cref="JsonTypeInfo{T}"/> was not supplied and for error deserialization.</param>
    /// <returns>The deserialized <see cref="Result{T}"/> instance.</returns>
    /// <exception cref="JsonException">The JSON payload is malformed, contradictory, represents an uninitialized state, or omits required fields.</exception>
    [UnconditionalSuppressMessage("ReflectionAnalysis", "IL2026",
        Justification = "Reflection path is only reachable when constructed via the [RequiresUnreferencedCode]-annotated parameterless constructor; " +
                        "when constructed via ResultOfTJsonConverter<T>(JsonTypeInfo<T>), _typeInfo is guaranteed non-null.")]
    [UnconditionalSuppressMessage("AOT", "IL3050",
        Justification = "Reflection path is only reachable when constructed via the [RequiresDynamicCode]-annotated parameterless constructor; " +
                        "when constructed via ResultOfTJsonConverter<T>(JsonTypeInfo<T>), _typeInfo is guaranteed non-null.")]
    public override Result<T> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.StartObject)
        {
            throw new JsonException("Expected StartObject token for Result<T>.");
        }

        bool? isSuccess = null;
        bool? isFailure = null;
        bool isUninitialized = false;
        T? value = default;
        bool hasValue = false;
        Error? error = null;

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
                if (!ErrorJsonConverter.TryReadNextSignificantToken(ref reader))
                {
                    throw new JsonException($"Unexpected end of JSON while reading property '{propertyName}'.");
                }

                if (string.Equals(propertyName, "isUninitialized", StringComparison.OrdinalIgnoreCase))
                {
                    isUninitialized = ReadBoolean(ref reader, "isUninitialized");
                }
                else if (string.Equals(propertyName, "isSuccess", StringComparison.OrdinalIgnoreCase))
                {
                    isSuccess = ReadBoolean(ref reader, "isSuccess");
                }
                else if (string.Equals(propertyName, "isFailure", StringComparison.OrdinalIgnoreCase))
                {
                    isFailure = ReadBoolean(ref reader, "isFailure");
                }
                else if (string.Equals(propertyName, "value", StringComparison.OrdinalIgnoreCase))
                {
                    value = _typeInfo is not null
                        ? JsonSerializer.Deserialize<T>(ref reader, _typeInfo)
                        : JsonSerializer.Deserialize<T>(ref reader, options);
                    hasValue = true;
                }
                else if (string.Equals(propertyName, "error", StringComparison.OrdinalIgnoreCase))
                {
                    if (reader.TokenType != JsonTokenType.Null)
                    {
                        error = DefaultErrorConverter.Read(ref reader, typeof(Error), options);
                    }
                }
                else if (!reader.TrySkip())
                {
                    throw new JsonException($"Unexpected end of JSON while skipping property '{propertyName}'.");
                }
            }
        }

        if (!closedObject)
        {
            throw new JsonException("Unexpected end of JSON while reading Result<T> object.");
        }

        if (isUninitialized)
        {
            throw new JsonException("Uninitialized Result<T> state ('isUninitialized': true) is not valid in JSON payloads.");
        }

        if (isSuccess == true && isFailure == true)
        {
            throw new JsonException("Contradictory 'isSuccess' and 'isFailure' values in Result<T> JSON.");
        }

        if (isSuccess == false && isFailure == false)
        {
            throw new JsonException("Contradictory 'isSuccess' and 'isFailure' values in Result<T> JSON.");
        }

        if (isSuccess is null)
        {
            if (isFailure.HasValue)
            {
                isSuccess = !isFailure.Value;
            }
            else
            {
                throw new JsonException("Missing required property 'isSuccess' in Result<T> JSON.");
            }
        }

        if (isSuccess.Value)
        {
            if (error is not null)
            {
                throw new JsonException("Contradictory Result<T> JSON: 'isSuccess' is true while 'error' is non-null.");
            }

            if (!hasValue)
            {
                throw new JsonException("Missing required property 'value' in successful Result<T> JSON.");
            }

            return Result.Success(value!);
        }

        if (hasValue && value is not null)
        {
            throw new JsonException("Contradictory Result<T> JSON: 'isSuccess' is false while 'value' is non-null.");
        }

        return Result.Failure<T>(error ?? Error.Failure("Serialization.Error", "Invalid Result<T> JSON structure: failure without error."));
    }

    /// <summary>
    /// Writes a <see cref="Result{T}"/> instance as JSON.
    /// </summary>
    /// <param name="writer">The UTF-8 JSON writer to emit into.</param>
    /// <param name="value">The <see cref="Result{T}"/> instance to serialize.</param>
    /// <param name="options">Serializer options used when <see cref="JsonTypeInfo{T}"/> was not supplied and for error serialization.</param>
    /// <exception cref="JsonException"><paramref name="value"/> is an uninitialized <see langword="default"/> <see cref="Result{T}"/>, or its error exceeds recursion depth limits.</exception>
    [UnconditionalSuppressMessage("ReflectionAnalysis", "IL2026",
        Justification = "Reflection path is only reachable when constructed via the [RequiresUnreferencedCode]-annotated parameterless constructor; " +
                        "when constructed via ResultOfTJsonConverter<T>(JsonTypeInfo<T>), _typeInfo is guaranteed non-null.")]
    [UnconditionalSuppressMessage("AOT", "IL3050",
        Justification = "Reflection path is only reachable when constructed via the [RequiresDynamicCode]-annotated parameterless constructor; " +
                        "when constructed via ResultOfTJsonConverter<T>(JsonTypeInfo<T>), _typeInfo is guaranteed non-null.")]
    public override void Write(Utf8JsonWriter writer, Result<T> value, JsonSerializerOptions options)
    {
        if (value.IsUninitialized)
        {
            throw new JsonException("Cannot serialize an uninitialized Result<T>.");
        }

        writer.WriteStartObject();
        writer.WriteBoolean("isSuccess", value.IsSuccess);
        writer.WriteBoolean("isFailure", value.IsFailure);
        if (value.IsSuccess)
        {
            writer.WritePropertyName("value");
            if (_typeInfo is not null)
            {
                JsonSerializer.Serialize(writer, value.Value, _typeInfo);
            }
            else
            {
                JsonSerializer.Serialize(writer, value.Value, options);
            }
        }
        else if (value.IsFailure)
        {
            writer.WritePropertyName("error");
            DefaultErrorConverter.Write(writer, value.Error, options);
        }
        writer.WriteEndObject();
    }

    private static bool ReadBoolean(ref Utf8JsonReader reader, string propertyName)
    {
        if (reader.TokenType != JsonTokenType.True && reader.TokenType != JsonTokenType.False)
        {
            throw new JsonException($"Expected boolean token for property '{propertyName}', but found {reader.TokenType}.");
        }

        return reader.GetBoolean();
    }
}
