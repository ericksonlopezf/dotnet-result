// Copyright © Erickson Lopez. MIT License.
using System.Collections.Generic;
using System.Text.Json.Serialization;
using EricksonLopez.Result;

namespace EricksonLopez.Result.Serialization;

/// <summary>
/// Provides a source-generated, Native AOT-compatible JSON serialization context for <see cref="Result"/> and <see cref="Error"/> types.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
[JsonSourceGenerationOptions(
    Converters = new[]
    {
        typeof(ResultJsonConverter),
        typeof(ErrorJsonConverter)
    })]
#pragma warning disable RESULT_GEN_001
[JsonSerializable(typeof(Result))]
#pragma warning restore RESULT_GEN_001
[JsonSerializable(typeof(Error))]
[JsonSerializable(typeof(ErrorType))]
[JsonSerializable(typeof(ErrorSeverity))]
[JsonSerializable(typeof(ErrorRetryability))]
[JsonSerializable(typeof(IReadOnlyList<Error>))]
[JsonSerializable(typeof(IReadOnlyDictionary<string, object>))]
public partial class ResultJsonSerializerContext : JsonSerializerContext
{
}
