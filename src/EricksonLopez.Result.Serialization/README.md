# EricksonLopez.Result.Serialization

Native AOT-compatible `System.Text.Json` serialization converters and `JsonSerializerContext` definitions for `EricksonLopez.Result` (`Result`, `Result<T>`, and `Error`), bundling the `EricksonLopez.Result.Serialization.Generators` incremental Roslyn source generator.

> **Full Ecosystem Documentation:** [Repository README](https://github.com/ericksonlopezf/dotnet-result#readme) | [Official Docs](https://github.com/ericksonlopezf/dotnet-result/tree/main/docs) | [Web Portal](https://ericksonlopez.dev/result)

## Installation

```bash
dotnet add package EricksonLopez.Result.Serialization
```

## Quick Start

Declare your `Result<T>` types on a partial `JsonSerializerContext`. The bundled `ResultJsonConverterGenerator` automatically emits `Add{ContextName}ResultConverters()` and `AddResultConverters()` on `JsonSerializerOptions` (omit `[JsonSerializable(typeof(Result))]` to avoid `RESULT_GEN_001`, because `ResultJsonConverter` is registered automatically):

```csharp
using System.Text.Json;
using System.Text.Json.Serialization;
using EricksonLopez.Result;
using EricksonLopez.Result.Serialization;

var options = new JsonSerializerOptions();
options.AddAppJsonContextResultConverters();

string json = JsonSerializer.Serialize(Result.Success(new OrderDto(42)), options);
Result<OrderDto> roundTripped = JsonSerializer.Deserialize<Result<OrderDto>>(json, options);

// Non-generic Result and Error can use ResultJsonSerializerContext.Default directly:
string resultJson = JsonSerializer.Serialize(Result.Success(), ResultJsonSerializerContext.Default.Result);
Result restored = JsonSerializer.Deserialize(resultJson, ResultJsonSerializerContext.Default.Result);

public sealed record OrderDto(int Id);

[JsonSerializable(typeof(OrderDto))]
[JsonSerializable(typeof(Result<OrderDto>))]
[JsonSerializable(typeof(Error))]
public partial class AppJsonContext : JsonSerializerContext { }
```

> [!WARNING]
> Untyped primitive values in `Error.Metadata` follow standard JSON number/string representations on round-trip (`int` deserializes as `long`; `Guid`, `DateTimeOffset`, and `TimeSpan` deserialize as ISO strings). Built-in helpers (`error.RetryAfter`, `error.Timestamp`) handle both in-memory CLR types and round-tripped representations.

## Key Types & Capabilities

| Type / Extension | Responsibility | Native AOT |
|---|---|:---:|
| `ResultJsonSerializerContext` | Pre-compiled `JsonSerializerContext` (`ResultJsonSerializerContext.Default`) for `Result` and `Error` | ✅ |
| `ResultJsonConverter` | Direct `Utf8JsonReader`/`Utf8JsonWriter` converter for non-generic `Result` | ✅ |
| `ErrorJsonConverter` | Direct `Utf8JsonReader`/`Utf8JsonWriter` converter for `Error` (cumulative `MaxDepth <= 32`) | ✅ |
| `ResultOfTJsonConverter<T>` | Converter for `Result<T>` accepting `JsonTypeInfo<T>` for zero-reflection Native AOT serialization (`[RequiresDynamicCode]` on parameterless fallback) | ✅ (`JsonTypeInfo<T>`) / ⚠️ (parameterless) |
| `Add{Context}ResultConverters()` / `AddResultConverters()` | Source-generated `JsonSerializerOptions` extension methods emitted by bundled `EricksonLopez.Result.Serialization.Generators` | ✅ |
