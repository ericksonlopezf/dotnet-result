// Copyright © Erickson Lopez. MIT License.
#pragma warning disable CA1869
using System;
using System.Collections.Generic;
using System.Text.Json;
using AwesomeAssertions;
using EricksonLopez.Result;
using EricksonLopez.Result.Serialization;
using Xunit;

namespace EricksonLopez.Result.Serialization.Tests;

/// <summary>
/// Regression tests for RESULT-AUDIT-SERIALIZATION-001, RESULT-AUDIT-SERIALIZATION-003,
/// and RESULT-AUDIT-SECURITY-002.
/// </summary>
public class SerializationAuditRegressionTests
{
    private static readonly JsonSerializerOptions Options = new()
    {
        Converters =
        {
            new ResultJsonConverter(),
            new ResultOfTJsonConverter<int>(),
            new ResultOfTJsonConverter<string>(),
            new ErrorJsonConverter()
        }
    };

    [Fact]
    public void ErrorJsonConverter_WhenMetadataIsArrayAndInnerErrorsIsObject_SkipsContainersCleanly()
    {
        var json = "{\"metadata\":[1,2,{\"nested\":true}],\"innerErrors\":{\"unexpected\":\"object\"},\"code\":\"ERR.1\",\"description\":\"Valid trailing properties\"}";

        var error = JsonSerializer.Deserialize<Error>(json, Options);

        error.Should().NotBeNull();
        error!.Code.Should().Be("ERR.1");
        error.Description.Should().Be("Valid trailing properties");
        error.HasMetadata.Should().BeFalse();
        error.HasInnerErrors.Should().BeFalse();
    }

    [Theory]
    [InlineData("{\"code\":\"E\",\"description\":\"D\",\"type\":999}", "type")]
    [InlineData("{\"code\":\"E\",\"description\":\"D\",\"type\":-1}", "type")]
    [InlineData("{\"code\":\"E\",\"description\":\"D\",\"severity\":123}", "severity")]
    [InlineData("{\"code\":\"E\",\"description\":\"D\",\"retryability\":true}", "retryability")]
    [InlineData("{\"code\":123,\"description\":\"D\"}", "code")]
    [InlineData("{\"code\":\"E\",\"description\":[\"array\"]}", "description")]
    [InlineData("{\"code\":\"E\",\"description\":\"D\",\"descriptionKey\":123}", "descriptionKey")]
    [InlineData("{\"code\":\"E\",\"description\":\"D\",\"traceId\":123}", "traceId")]
    [InlineData("{\"code\":\"E\",\"description\":\"D\",\"correlationId\":123}", "correlationId")]
    public void ErrorJsonConverter_WhenStringOrEnumPropertyHasNonStringToken_ThrowsJsonException(string json, string expectedProperty)
    {
        Action act = () => _ = JsonSerializer.Deserialize<Error>(json, Options);
        act.Should().Throw<JsonException>().WithMessage($"*Expected string or null token for property '{expectedProperty}'*");
    }

    [Fact]
    public void ErrorJsonConverter_StartObjectAndMissingFieldsAndTruncatedReader_ThrowExactMessages()
    {
        Action nonObj = () => _ = JsonSerializer.Deserialize<Error>("123", Options);
        nonObj.Should().Throw<JsonException>().WithMessage("Expected StartObject token.");

        Action missing = () => _ = JsonSerializer.Deserialize<Error>("{}", Options);
        missing.Should().Throw<JsonException>().WithMessage("Missing required fields 'code' or 'description'.");

        var converter = new ErrorJsonConverter();
        Action truncatedProp = () =>
        {
            var reader = new Utf8JsonReader("{\"code\":"u8, isFinalBlock: false, state: default);
            reader.Read();
            _ = converter.Read(ref reader, typeof(Error), Options);
        };
        truncatedProp.Should().Throw<JsonException>().WithMessage("Unexpected end of JSON while reading property 'code'.");

        Action truncatedInners = () =>
        {
            var reader = new Utf8JsonReader("{\"innerErrors\":["u8, isFinalBlock: false, state: default);
            reader.Read();
            _ = converter.Read(ref reader, typeof(Error), Options);
        };
        truncatedInners.Should().Throw<JsonException>().WithMessage("Unexpected end of JSON while reading 'innerErrors' array.");
    }

    [Fact]
    public void ErrorJsonConverter_DepthBoundaries_EnforceMaxAllowedDepthExactly()
    {
        var deepOptions = new JsonSerializerOptions(Options) { MaxDepth = 128 };

        static Error BuildNestedError(int depth)
        {
            var current = Error.Failure("E.Leaf", "Leaf");
            for (int i = 0; i < depth; i++)
            {
                current = Error.Create($"E.{i}", "Parent").WithInnerError(current).Build();
            }
            return current;
        }

        // Depth 32 succeeds on both Write and Read
        var atLimit = BuildNestedError(ErrorJsonConverter.MaxAllowedDepth);
        var jsonAtLimit = JsonSerializer.Serialize(atLimit, deepOptions);
        var readAtLimit = JsonSerializer.Deserialize<Error>(jsonAtLimit, deepOptions);
        readAtLimit.Should().NotBeNull();

        // Depth 33 throws on Write and Read
        var overLimit = BuildNestedError(ErrorJsonConverter.MaxAllowedDepth + 1);
        Action writeOver = () => _ = JsonSerializer.Serialize(overLimit, deepOptions);
        writeOver.Should().Throw<JsonException>().WithMessage("Maximum Error nesting depth of 32 exceeded.");

        var jsonOver = "{\"code\":\"Root\",\"description\":\"D\",\"innerErrors\":[" + jsonAtLimit + "]}";
        Action readOver = () => _ = JsonSerializer.Deserialize<Error>(jsonOver, deepOptions);
        readOver.Should().Throw<JsonException>().WithMessage("Maximum Error nesting depth of 32 exceeded.");

        // Metadata array depth 32 (31 nested arrays + leaf at depth 32) succeeds; depth 33 throws
        object nestedList = "leaf";
        for (int i = 1; i < ErrorJsonConverter.MaxAllowedDepth; i++)
        {
            nestedList = new List<object?> { nestedList };
        }
        var metaAtLimit = Error.Create("E.Meta", "Meta").WithMetadata("arr", nestedList).Build();
        var metaJsonAtLimit = JsonSerializer.Serialize(metaAtLimit, deepOptions);
        var metaReadAtLimit = JsonSerializer.Deserialize<Error>(metaJsonAtLimit, deepOptions);
        metaReadAtLimit.Should().NotBeNull();

        var openBrackets = new string('[', ErrorJsonConverter.MaxAllowedDepth);
        var closeBrackets = new string(']', ErrorJsonConverter.MaxAllowedDepth);
        var metaArrayOverJson = $"{{\"code\":\"E\",\"description\":\"D\",\"metadata\":{{\"arr\":{openBrackets}1{closeBrackets}}}}}";
        Action readMetaArrayOver = () => _ = JsonSerializer.Deserialize<Error>(metaArrayOverJson, deepOptions);
        readMetaArrayOver.Should().Throw<JsonException>().WithMessage("Maximum Error nesting depth of 32 exceeded.");

        var metaObjOverJson = "{\"code\":\"E\",\"description\":\"D\",\"metadata\":";
        for (int i = 0; i <= ErrorJsonConverter.MaxAllowedDepth; i++)
            metaObjOverJson += "{\"k\":";
        metaObjOverJson += "1" + new string('}', ErrorJsonConverter.MaxAllowedDepth + 2);
        Action readMetaObjOver = () => _ = JsonSerializer.Deserialize<Error>(metaObjOverJson, deepOptions);
        readMetaObjOver.Should().Throw<JsonException>().WithMessage("Maximum Error nesting depth of 32 exceeded.");
    }

    [Fact]
    public void ErrorJsonConverter_WhenMetadataContainsUInt64MaxValue_ParsesAsUInt64WithoutFormatException()
    {
        var json = "{\"code\":\"E\",\"description\":\"D\",\"metadata\":{\"maxUlong\":18446744073709551615}}";

        var error = JsonSerializer.Deserialize<Error>(json, Options);

        error.Should().NotBeNull();
        error!.Metadata["maxUlong"].Should().Be(ulong.MaxValue);
    }

    [Fact]
    public void ErrorJsonConverter_WhenMetadataContainsSelfReferencingDictionary_ThrowsJsonExceptionInsteadOfStackOverflow()
    {
        var cyclicDict = new Dictionary<string, object?>();
        cyclicDict["self"] = cyclicDict;

        var error = Error.Create("E.Cycle", "Cyclic metadata")
            .WithMetadata("cycle", cyclicDict)
            .Build();

        Action act = () => _ = JsonSerializer.Serialize(error, Options);
        act.Should().Throw<JsonException>().WithMessage("Maximum Error nesting depth of 32 exceeded.");
    }

    [Fact]
    public void ErrorJsonConverter_WhenMetadataContainsSelfReferencingList_ThrowsJsonExceptionInsteadOfStackOverflow()
    {
        var cyclicList = new List<object?>();
        cyclicList.Add(cyclicList);

        var error = Error.Create("E.CycleList", "Cyclic list metadata")
            .WithMetadata("cycle", cyclicList)
            .Build();

        Action act = () => _ = JsonSerializer.Serialize(error, Options);
        act.Should().Throw<JsonException>().WithMessage("Maximum Error nesting depth of 32 exceeded.");
    }

    [Fact]
    public void ErrorJsonConverter_WhenMetadataContainsNestedDictionary_RoundTripsAsDictionary()
    {
        var nestedDict = new Dictionary<string, object?>
        {
            ["childKey"] = "childVal",
            ["childNum"] = 7L
        };

        var error = Error.Create("E.NestedDict", "Nested dict metadata")
            .WithMetadata("nested", nestedDict)
            .Build();

        var json = JsonSerializer.Serialize(error, Options);
        var roundTripped = JsonSerializer.Deserialize<Error>(json, Options);

        roundTripped.Should().NotBeNull();
        var recovered = roundTripped!.Metadata["nested"].Should().BeOfType<Dictionary<string, object?>>().Subject;
        recovered["childKey"].Should().Be("childVal");
        recovered["childNum"].Should().Be(7L);
    }

    [Fact]
    public void ResultAndResultOfTJsonConverters_UninitializedDefault_ThrowsJsonException_OnReadAndWrite()
    {
        Result uninit = default;
        Action writeUninit = () => _ = JsonSerializer.Serialize(uninit, Options);
        writeUninit.Should().Throw<JsonException>();

        Action readUninitFlag = () => _ = JsonSerializer.Deserialize<Result>("{\"isUninitialized\":true}", Options);
        readUninitFlag.Should().Throw<JsonException>();

        Action readNeither = () => _ = JsonSerializer.Deserialize<Result>("{\"isSuccess\":false,\"isFailure\":false}", Options);
        readNeither.Should().Throw<JsonException>();

        Result<int> uninitT = default;
        Action writeUninitT = () => _ = JsonSerializer.Serialize(uninitT, Options);
        writeUninitT.Should().Throw<JsonException>();

        Action readUninitFlagT = () => _ = JsonSerializer.Deserialize<Result<int>>("{\"isUninitialized\":true}", Options);
        readUninitFlagT.Should().Throw<JsonException>();

        Action readNeitherT = () => _ = JsonSerializer.Deserialize<Result<int>>("{\"isSuccess\":false,\"isFailure\":false}", Options);
        readNeitherT.Should().Throw<JsonException>();
    }

    [Fact]
    public void ResultJsonSerializerContext_Default_RoundTrips_Result_And_Error_And_Respects_MaxDepth_And_PostColonComments()
    {
        var okJson = JsonSerializer.Serialize(Result.Success(), ResultJsonSerializerContext.Default.Result);
        var okRoundTrip = JsonSerializer.Deserialize(okJson, ResultJsonSerializerContext.Default.Result);
        okRoundTrip.IsSuccess.Should().BeTrue();

        var err = Error.Validation("Val.1", "Invalid field").WithMetadata("field", "email");
        var failJson = JsonSerializer.Serialize(Result.Failure(err), ResultJsonSerializerContext.Default.Result);
        var failRoundTrip = JsonSerializer.Deserialize(failJson, ResultJsonSerializerContext.Default.Result);
        failRoundTrip.IsFailure.Should().BeTrue();
        failRoundTrip.Error.Code.Should().Be("Val.1");

        // Cumulative MaxDepth = 4 across InnerErrors + Metadata (both via JsonSerializer and direct Utf8JsonReader with higher token MaxDepth)
        var maxDepth4 = new JsonSerializerOptions(Options) { MaxDepth = 4 };
        var overDepth4 = "{\"code\":\"E0\",\"description\":\"D\",\"innerErrors\":[{\"code\":\"E1\",\"description\":\"D\",\"innerErrors\":[{\"code\":\"E2\",\"description\":\"D\",\"metadata\":{\"nested\":{\"a\":{\"b\":1}}}}]}]}";
        Action actSerializerDepth = () => _ = JsonSerializer.Deserialize<Error>(overDepth4, maxDepth4);
        actSerializerDepth.Should().Throw<JsonException>();

        Action actConverterDepth = () =>
        {
            var depthReader = new Utf8JsonReader(System.Text.Encoding.UTF8.GetBytes(overDepth4), new JsonReaderOptions { MaxDepth = 64 });
            depthReader.Read().Should().BeTrue();
            _ = new ErrorJsonConverter().Read(ref depthReader, typeof(Error), maxDepth4);
        };
        actConverterDepth.Should().Throw<JsonException>().WithMessage("Maximum Error nesting depth of 4 exceeded.");

        // Post-colon comment smuggling regression (RESULT-SER-003)
        var allowReaderOptions = new JsonReaderOptions { CommentHandling = JsonCommentHandling.Allow };
        byte[] smuggleAttempt = "{\"code\":\"Real\",\"description\":\"D\",\"metadata\":/*c*/{\"code\":\"InsideMeta\"}}"u8.ToArray();
        var reader = new Utf8JsonReader(smuggleAttempt, allowReaderOptions);
        reader.Read().Should().BeTrue();
        var parsed = new ErrorJsonConverter().Read(ref reader, typeof(Error), Options);
        parsed!.Code.Should().Be("Real");
        parsed.Metadata["code"].Should().Be("InsideMeta");
    }

    [Theory]
    [InlineData("{\"isSuccess\":true,\"isFailure\":true}")]
    [InlineData("{\"isSuccess\":false,\"isFailure\":false,\"error\":{\"code\":\"E\",\"description\":\"D\"}}")]
    public void ResultJsonConverter_WhenIsSuccessAndIsFailureAreContradictory_ThrowsJsonException(string json)
    {
        Action act = () => _ = JsonSerializer.Deserialize<Result>(json, Options);
        act.Should().Throw<JsonException>().WithMessage("*Contradictory*");
    }

    [Theory]
    [InlineData("{\"isSuccess\":true,\"isFailure\":true,\"value\":42}")]
    [InlineData("{\"isSuccess\":false,\"isFailure\":false,\"value\":42}")]
    [InlineData("{\"isSuccess\":false,\"isFailure\":false,\"error\":{\"code\":\"E\",\"description\":\"D\"}}")]
    public void ResultOfTJsonConverter_WhenIsSuccessAndIsFailureAreContradictory_ThrowsJsonException(string json)
    {
        Action act = () => _ = JsonSerializer.Deserialize<Result<int>>(json, Options);
        act.Should().Throw<JsonException>().WithMessage("*Contradictory*");
    }

    [Theory]
    [InlineData("{\"isSuccess\":\"true\"}", "isSuccess")]
    [InlineData("{\"isFailure\":123}", "isFailure")]
    [InlineData("{\"isUninitialized\":\"false\"}", "isUninitialized")]
    public void ResultJsonConverter_WhenBooleanPropertyHasNonBooleanToken_ThrowsJsonException(string json, string expectedProp)
    {
        Action act = () => _ = JsonSerializer.Deserialize<Result>(json, Options);
        act.Should().Throw<JsonException>().WithMessage($"Expected boolean token for property '{expectedProp}',*");
    }

    [Theory]
    [InlineData("{\"isSuccess\":\"true\",\"value\":42}", "isSuccess")]
    [InlineData("{\"isFailure\":123,\"value\":42}", "isFailure")]
    [InlineData("{\"isUninitialized\":\"false\",\"value\":42}", "isUninitialized")]
    public void ResultOfTJsonConverter_WhenBooleanPropertyHasNonBooleanToken_ThrowsJsonException(string json, string expectedProp)
    {
        Action act = () => _ = JsonSerializer.Deserialize<Result<int>>(json, Options);
        act.Should().Throw<JsonException>().WithMessage($"Expected boolean token for property '{expectedProp}',*");
    }

    [Theory]
    [InlineData("{\"metadata\":[1,2", "Unexpected end of JSON while skipping 'metadata' property.")]
    [InlineData("{\"unknownProp\":{\"a\":1", "Unexpected end of JSON while skipping property 'unknownProp'.")]
    [InlineData("{\"code\":\"E\",\"description\":\"D\"", "Unexpected end of JSON while reading Error object.")]
    [InlineData("{\"innerErrors\":{\"a\":1", "Unexpected end of JSON while skipping 'innerErrors' property.")]
    [InlineData("{\"metadata\":{", "Unexpected end of JSON while reading Error metadata object.")]
    [InlineData("{\"metadata\":{\"k\":", "Unexpected end of JSON while reading value for metadata key 'k'.")]
    [InlineData("{\"metadata\":{\"arr\":[1", "Unexpected end of JSON while reading Error metadata array.")]
    [InlineData("{\"metadata\":{\"nested\":{", "Unexpected end of JSON while reading nested Error metadata object.")]
    [InlineData("{\"metadata\":{\"nested\":{\"nk\":", "Unexpected end of JSON while reading value for nested metadata key 'nk'.")]
    public void ErrorJsonConverter_OnTruncatedNonFinalChunks_ThrowsExactJsonExceptionMessage(string truncatedJson, string expectedMessage)
    {
        byte[] bytes = System.Text.Encoding.UTF8.GetBytes(truncatedJson);
        var converter = new ErrorJsonConverter();

        Action act = () =>
        {
            var reader = new Utf8JsonReader(bytes, isFinalBlock: false, state: default);
            reader.Read().Should().BeTrue();
            _ = converter.Read(ref reader, typeof(Error), Options);
        };

        act.Should().Throw<JsonException>().WithMessage(expectedMessage);
    }

    [Theory]
    [InlineData("{\"isSuccess\":", "Unexpected end of JSON while reading property 'isSuccess'.")]
    [InlineData("{\"unknownProp\":{\"a\":1", "Unexpected end of JSON while skipping property 'unknownProp'.")]
    [InlineData("{\"isSuccess\":true", "Unexpected end of JSON while reading Result object.")]
    public void ResultJsonConverter_OnTruncatedNonFinalChunks_ThrowsExactJsonExceptionMessage(string truncatedJson, string expectedMessage)
    {
        byte[] bytes = System.Text.Encoding.UTF8.GetBytes(truncatedJson);
        var converter = new ResultJsonConverter();

        Action act = () =>
        {
            var reader = new Utf8JsonReader(bytes, isFinalBlock: false, state: default);
            reader.Read().Should().BeTrue();
            _ = converter.Read(ref reader, typeof(Result), Options);
        };

        act.Should().Throw<JsonException>().WithMessage(expectedMessage);
    }

    [Theory]
    [InlineData("{\"isSuccess\":", "Unexpected end of JSON while reading property 'isSuccess'.")]
    [InlineData("{\"unknownProp\":{\"a\":1", "Unexpected end of JSON while skipping property 'unknownProp'.")]
    [InlineData("{\"isSuccess\":true", "Unexpected end of JSON while reading Result<T> object.")]
    [InlineData("{\"innerErrors\":[{\"code\":\"I\",\"description\":\"D\"", "Unexpected end of JSON while reading Error object.")]
    public void ResultOfTJsonConverter_OnTruncatedNonFinalChunks_ThrowsExactJsonExceptionMessage(string truncatedJson, string expectedMessage)
    {
        if (truncatedJson.StartsWith("{\"innerErrors\"", StringComparison.Ordinal))
        {
            byte[] errBytes = System.Text.Encoding.UTF8.GetBytes("{\"code\":\"E\",\"description\":\"D\",\"innerErrors\":[");
            var errConverter = new ErrorJsonConverter();
            Action actErr = () =>
            {
                var reader = new Utf8JsonReader(errBytes, isFinalBlock: false, state: default);
                reader.Read().Should().BeTrue();
                _ = errConverter.Read(ref reader, typeof(Error), Options);
            };
            actErr.Should().Throw<JsonException>().WithMessage("Unexpected end of JSON while reading 'innerErrors' array.");
            return;
        }

        byte[] bytes = System.Text.Encoding.UTF8.GetBytes(truncatedJson);
        var converter = new ResultOfTJsonConverter<int>();

        Action act = () =>
        {
            var reader = new Utf8JsonReader(bytes, isFinalBlock: false, state: default);
            reader.Read().Should().BeTrue();
            _ = converter.Read(ref reader, typeof(Result<int>), Options);
        };

        act.Should().Throw<JsonException>().WithMessage(expectedMessage);
    }

    [Fact]
    public void Converters_WhenCommentsPresent_SkipCommentsInBothSkipAndReaderAllowModes()
    {
        var skipOptions = new JsonSerializerOptions(Options)
        {
            ReadCommentHandling = JsonCommentHandling.Skip
        };

        const string skipJson = "{ /* c1 */ \"isSuccess\": /* c2 */ true, /* c3 */ \"value\": /* c4 */ 99 /* c5 */ }";
        var skipped = JsonSerializer.Deserialize<Result<int>>(skipJson, skipOptions);
        skipped.IsSuccess.Should().BeTrue();
        skipped.Value.Should().Be(99);

        var allowReaderOptions = new JsonReaderOptions { CommentHandling = JsonCommentHandling.Allow };

        byte[] errorBytes = """
        {
            /* c1 */
            "code": "ERR.COMMENT",
            /* c2 */
            "description": "Commented payload",
            "innerErrors": [ /* c3 */ { /* c4 */ "code": "INNER.1", "description": "Inner desc" } /* c5 */ ],
            "metadata": {
                /* c6 */
                "str": "hello",
                "arr": [ /* c7 */ 10, /* c8 */ "two" /* c9 */ ],
                "nested": { /* c10 */ "flag": true /* c11 */ }
                /* c12 */
            }
            /* c13 */
        }
        """u8.ToArray();

        var errReader = new Utf8JsonReader(errorBytes, allowReaderOptions);
        errReader.Read().Should().BeTrue();
        var error = new ErrorJsonConverter().Read(ref errReader, typeof(Error), Options);
        error.Should().NotBeNull();
        error!.Code.Should().Be("ERR.COMMENT");
        error.InnerErrors.Should().ContainSingle().Which.Code.Should().Be("INNER.1");
        error.Metadata["str"].Should().Be("hello");
        var arr = error.Metadata["arr"].Should().BeOfType<List<object?>>().Subject;
        arr.Should().Equal(10L, "two");
        var nested = error.Metadata["nested"].Should().BeOfType<Dictionary<string, object?>>().Subject;
        nested["flag"].Should().Be(true);

        byte[] resBytes = "{ /* c1 */ \"isSuccess\": true /* c2 */ }"u8.ToArray();
        var resReader = new Utf8JsonReader(resBytes, allowReaderOptions);
        resReader.Read().Should().BeTrue();
        new ResultJsonConverter().Read(ref resReader, typeof(Result), Options).IsSuccess.Should().BeTrue();

        byte[] resTBytes = "{ /* c1 */ \"isSuccess\": false, /* c2 */ \"error\": { \"code\": \"E\", \"description\": \"D\" } /* c3 */ }"u8.ToArray();
        var resTReader = new Utf8JsonReader(resTBytes, allowReaderOptions);
        resTReader.Read().Should().BeTrue();
        var resT = new ResultOfTJsonConverter<int>().Read(ref resTReader, typeof(Result<int>), Options);
        resT.IsFailure.Should().BeTrue();
        resT.Error.Code.Should().Be("E");
    }
}

