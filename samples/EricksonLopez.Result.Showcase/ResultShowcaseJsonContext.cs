// Copyright © Erickson Lopez. MIT License.
using System.Text.Json.Serialization;
using EricksonLopez.Result;
using EricksonLopez.Result.Sample.Examples;
using EricksonLopez.Result.Serialization;

namespace EricksonLopez.Result.Showcase;

/// <summary>
/// Source-generated JsonSerializerContext providing Native AOT-safe compile-time serialization for Result Showcase.
/// </summary>
[JsonSourceGenerationOptions(
    WriteIndented = false,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    Converters = [typeof(ResultJsonConverter), typeof(ErrorJsonConverter), typeof(ResultOfTJsonConverter<ProductDto>)])]
[JsonSerializable(typeof(ProductDto))]
#pragma warning disable RESULT_GEN_001 // ResultJsonConverter is explicitly registered in JsonSourceGenerationOptions.Converters above
[JsonSerializable(typeof(Result))]
#pragma warning restore RESULT_GEN_001
[JsonSerializable(typeof(Result<ProductDto>))]
[JsonSerializable(typeof(Error))]
internal sealed partial class ResultShowcaseJsonContext : JsonSerializerContext
{
}
