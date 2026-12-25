// Copyright © Erickson Lopez. MIT License.
using System.Text.Json.Serialization;

namespace EricksonLopez.Result.AotSmokeTest;

[JsonSerializable(typeof(int))]
internal sealed partial class AotSmokeJsonContext : JsonSerializerContext
{
}
