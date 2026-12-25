// Copyright © Erickson Lopez. MIT License.
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using AwesomeAssertions;
using Xunit;

namespace EricksonLopez.Result.Serialization.Tests;

public sealed class SerializationBranchCoverageTests
{
    [Fact]
    public void ErrorJsonConverter_CoversNullWrite_WhitespaceMetadataKey_And_BreadthLimits()
    {
        var converter = new ErrorJsonConverter();
        var options = new JsonSerializerOptions();
        options.Converters.Add(converter);

        // 1. Direct Write(writer, null!, options) writes JSON null literal
        using var ms = new MemoryStream();
        using (var writer = new Utf8JsonWriter(ms))
        {
            converter.Write(writer, null!, options);
        }
        Encoding.UTF8.GetString(ms.ToArray()).Should().Be("null");

        // 2. Empty / whitespace metadata key rejected
        var wsKeyAct = () => JsonSerializer.Deserialize<Error>(
            "{\"code\":\"E.1\",\"description\":\"D\",\"metadata\":{\"   \":1}}",
            options);
        wsKeyAct.Should().Throw<JsonException>();

        // 3. Breadth cap (1024) enforced on innerErrors, metadata keys, metadata array items, and nested metadata object keys
        string manyInners = "{\"code\":\"E\",\"description\":\"D\",\"innerErrors\":[" +
            string.Join(",", Enumerable.Repeat("{\"code\":\"C\",\"description\":\"D\"}", 1025)) + "]}";
        var actInners = () => JsonSerializer.Deserialize<Error>(manyInners, options);
        actInners.Should().Throw<JsonException>();

        string manyMetaKeys = "{\"code\":\"E\",\"description\":\"D\",\"metadata\":{" +
            string.Join(",", Enumerable.Range(0, 1025).Select(i => $"\"k{i}\":1")) + "}}";
        var actMetaKeys = () => JsonSerializer.Deserialize<Error>(manyMetaKeys, options);
        actMetaKeys.Should().Throw<JsonException>();

        string manyArrItems = "{\"code\":\"E\",\"description\":\"D\",\"metadata\":{\"arr\":[" +
            string.Join(",", Enumerable.Repeat("1", 1025)) + "]}}";
        var actArr = () => JsonSerializer.Deserialize<Error>(manyArrItems, options);
        actArr.Should().Throw<JsonException>();

        string manyNestedKeys = "{\"code\":\"E\",\"description\":\"D\",\"metadata\":{\"nested\":{" +
            string.Join(",", Enumerable.Range(0, 1025).Select(i => $"\"n{i}\":1")) + "}}}";
        var actNested = () => JsonSerializer.Deserialize<Error>(manyNestedKeys, options);
        actNested.Should().Throw<JsonException>();
    }
}
