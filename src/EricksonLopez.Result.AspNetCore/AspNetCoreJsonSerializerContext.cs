// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;
using EricksonLopez.Result;
using Microsoft.AspNetCore.Mvc;

namespace EricksonLopez.Result.AspNetCore;

/// <summary>
/// Provides a source-generated JSON serializer context for Native AOT-compatible serialization of RFC 9457
/// <see cref="ProblemDetails"/> responses and <see cref="ErrorDetailDto"/> extension payloads.
/// </summary>
[JsonSerializable(typeof(ProblemDetails))]
[JsonSerializable(typeof(ErrorDetailDto))]
[JsonSerializable(typeof(List<ErrorDetailDto>))]
[JsonSerializable(typeof(Dictionary<string, object?>))]
[JsonSerializable(typeof(List<object?>))]
[JsonSerializable(typeof(string))]
[JsonSerializable(typeof(bool))]
[JsonSerializable(typeof(int))]
[JsonSerializable(typeof(long))]
[JsonSerializable(typeof(short))]
[JsonSerializable(typeof(byte))]
[JsonSerializable(typeof(uint))]
[JsonSerializable(typeof(ulong))]
[JsonSerializable(typeof(ushort))]
[JsonSerializable(typeof(sbyte))]
[JsonSerializable(typeof(float))]
[JsonSerializable(typeof(double))]
[JsonSerializable(typeof(decimal))]
[JsonSerializable(typeof(Guid))]
[JsonSerializable(typeof(DateTime))]
[JsonSerializable(typeof(DateTimeOffset))]
[JsonSerializable(typeof(TimeSpan))]
[ExcludeFromCodeCoverage(Justification = "Source-generated code by System.Text.Json")]
public sealed partial class AspNetCoreJsonSerializerContext : JsonSerializerContext
{
}


