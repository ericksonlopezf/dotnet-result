// Copyright © Erickson Lopez. MIT License.
using System;
using System.Text.Json;
using System.Text.Json.Serialization;
using EricksonLopez.Result;

namespace EricksonLopez.Result.Serialization;

/// <summary>
/// Represents a <see cref="JsonConverter{T}"/> for non-generic <see cref="Result"/> instances.
/// </summary>
public sealed class ResultJsonConverter : JsonConverter<Result>
{
    private static readonly ErrorJsonConverter DefaultErrorConverter = new();

    /// <summary>
    /// Reads and converts a JSON object into a non-generic <see cref="Result"/> instance.
    /// </summary>
    /// <param name="reader">The UTF-8 JSON reader positioned at the start of the object.</param>
    /// <param name="typeToConvert">The target type to convert.</param>
    /// <param name="options">Serializer options passed through when deserializing failure errors.</param>
    /// <returns>The deserialized <see cref="Result"/> instance.</returns>
    /// <exception cref="JsonException">The JSON payload is malformed, contradictory, represents an uninitialized state, or omits required fields.</exception>
    public override Result Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.StartObject)
        {
            throw new JsonException("Expected StartObject token for Result.");
        }

        bool? isSuccess = null;
        bool? isFailure = null;
        bool isUninitialized = false;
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
            throw new JsonException("Unexpected end of JSON while reading Result object.");
        }

        if (isUninitialized)
        {
            throw new JsonException("Uninitialized Result state ('isUninitialized': true) is not valid in JSON payloads.");
        }

        if (isSuccess == true && isFailure == true)
        {
            throw new JsonException("Contradictory 'isSuccess' and 'isFailure' values in Result JSON.");
        }

        if (isSuccess == false && isFailure == false)
        {
            throw new JsonException("Contradictory 'isSuccess' and 'isFailure' values in Result JSON.");
        }

        if (isSuccess is null)
        {
            if (isFailure.HasValue)
            {
                isSuccess = !isFailure.Value;
            }
            else
            {
                throw new JsonException("Missing required property 'isSuccess' in Result JSON.");
            }
        }

        if (isSuccess.Value)
        {
            if (error is not null)
            {
                throw new JsonException("Contradictory Result JSON: 'isSuccess' is true while 'error' is non-null.");
            }

            return Result.Success();
        }

        return Result.Failure(error ?? Error.Failure("Serialization.Error", "Invalid Result JSON structure: failure without error."));
    }

    /// <summary>
    /// Writes a non-generic <see cref="Result"/> instance as JSON.
    /// </summary>
    /// <param name="writer">The UTF-8 JSON writer to emit into.</param>
    /// <param name="value">The <see cref="Result"/> instance to serialize.</param>
    /// <param name="options">Serializer options passed through when serializing failure errors.</param>
    /// <exception cref="JsonException"><paramref name="value"/> is an uninitialized <see langword="default"/> <see cref="Result"/>, or its error exceeds recursion depth limits.</exception>
    public override void Write(Utf8JsonWriter writer, Result value, JsonSerializerOptions options)
    {
        if (value.IsUninitialized)
        {
            throw new JsonException("Cannot serialize an uninitialized Result.");
        }

        writer.WriteStartObject();
        writer.WriteBoolean("isSuccess", value.IsSuccess);
        writer.WriteBoolean("isFailure", value.IsFailure);
        if (value.IsFailure)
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
