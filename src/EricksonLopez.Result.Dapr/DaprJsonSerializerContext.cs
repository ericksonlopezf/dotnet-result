// Copyright © Erickson Lopez. MIT License.
using System.Text.Json.Serialization;

namespace EricksonLopez.Result.Dapr;

/// <summary>
/// Source-generated JSON serialization context for Dapr Pub/Sub disposition responses,
/// guaranteeing zero-reflection execution under Native AOT (<c>PublishAot=true</c>).
/// </summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(DaprErrorResponse))]
internal sealed partial class DaprJsonSerializerContext : JsonSerializerContext
{
}
