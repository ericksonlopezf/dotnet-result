// Copyright © Erickson Lopez. MIT License.
using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using System.Threading.Tasks;
using AwesomeAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace EricksonLopez.Result.Dapr.Tests;

public sealed class DaprBranchCoverageTests
{
    [Fact]
    public async Task ToDaprTopicResult_WithJsonTypeInfo_CoversUninitializedSuccessAndFailureBranches()
    {
        var options = new JsonSerializerOptions { TypeInfoResolver = new DefaultJsonTypeInfoResolver() };
        var typeInfo = (JsonTypeInfo<string>)options.GetTypeInfo(typeof(string));

        Result<string> uninit = default;
        Action actUninit = () => _ = uninit.ToDaprTopicResult(typeInfo);
        actUninit.Should().Throw<InvalidOperationException>().WithMessage("*uninitialized*");

        Action actUninitGen = () => _ = uninit.ToDaprTopicResult();
        actUninitGen.Should().Throw<InvalidOperationException>().WithMessage("*uninitialized*");

        Action actUninitNonGen = () => _ = default(Result).ToDaprTopicResult();
        actUninitNonGen.Should().Throw<InvalidOperationException>().WithMessage("*uninitialized*");

        Action actNullTi = () => _ = Result.Success("ok").ToDaprTopicResult(null!);
        actNullTi.Should().Throw<ArgumentNullException>().WithParameterName("jsonTypeInfo");

        var services = new ServiceCollection().AddLogging().BuildServiceProvider();

        var okRes = Result.Success("processed").ToDaprTopicResult(typeInfo);
        var ctxOk = new DefaultHttpContext { RequestServices = services };
        ctxOk.Response.Body = new MemoryStream();
        await okRes.ExecuteAsync(ctxOk);
        ctxOk.Response.StatusCode.Should().Be(StatusCodes.Status200OK);

        var failRes = Result.Failure<string>(Error.Validation("Dapr.Bad", "Invalid payload"))
            .ToDaprTopicResult(typeInfo, includeDescription: true);
        var ctxFail = new DefaultHttpContext { RequestServices = services };
        ctxFail.Response.Body = new MemoryStream();
        await failRes.ExecuteAsync(ctxFail);
        ctxFail.Response.StatusCode.Should().Be(StatusCodes.Status200OK);
        ctxFail.Response.Body.Position = 0;
        using var failDoc = await JsonDocument.ParseAsync(ctxFail.Response.Body);
        failDoc.RootElement.GetProperty("description").GetString().Should().Be("Invalid payload");

        var failNoDesc = Result.Failure<string>(Error.Validation("Dapr.Bad", "SecretDetail")).ToDaprTopicResult();
        var ctxNoDesc = new DefaultHttpContext { RequestServices = services };
        ctxNoDesc.Response.Body = new MemoryStream();
        await failNoDesc.ExecuteAsync(ctxNoDesc);
        ctxNoDesc.Response.StatusCode.Should().Be(StatusCodes.Status200OK);
        ctxNoDesc.Response.Body.Position = 0;
        using var noDescDoc = await JsonDocument.ParseAsync(ctxNoDesc.Response.Body);
        noDescDoc.RootElement.GetProperty("description").GetString().Should().BeEmpty();

        var transientFail = Result.Failure(Error.Failure("Dapr.Transient", "Retry").WithRetryability(ErrorRetryability.Transient)).ToDaprTopicResult();
        var ctxTransient = new DefaultHttpContext { RequestServices = services };
        ctxTransient.Response.Body = new MemoryStream();
        await transientFail.ExecuteAsync(ctxTransient);
        ctxTransient.Response.StatusCode.Should().Be(StatusCodes.Status503ServiceUnavailable);
    }

    [Fact]
    public async Task DaprStateExtensions_NullAndEmptyArguments_ThrowWithExpectedParameterNames()
    {
        var daprClient = NSubstitute.Substitute.For<global::Dapr.Client.DaprClient>();

        var exStoreGet = await Assert.ThrowsAsync<ArgumentException>(() => daprClient.GetStateWithResultAsync<string>(" ", "k"));
        exStoreGet.ParamName.Should().Be("storeName");
        exStoreGet.Message.Should().Contain("Store name");
        var exKeyGet = await Assert.ThrowsAsync<ArgumentException>(() => daprClient.GetStateWithResultAsync<string>("store", " "));
        exKeyGet.ParamName.Should().Be("key");
        exKeyGet.Message.Should().Contain("Key");

        var exStoreEtag = await Assert.ThrowsAsync<ArgumentException>(() => daprClient.GetStateAndETagWithResultAsync<string>(" ", "k"));
        exStoreEtag.ParamName.Should().Be("storeName");
        exStoreEtag.Message.Should().Contain("Store name");
        var exKeyEtag = await Assert.ThrowsAsync<ArgumentException>(() => daprClient.GetStateAndETagWithResultAsync<string>("store", " "));
        exKeyEtag.ParamName.Should().Be("key");
        exKeyEtag.Message.Should().Contain("Key");

        var exStoreSaveEtag = await Assert.ThrowsAsync<ArgumentException>(() => daprClient.SaveStateWithResultAsync(" ", "k", "v", "etag"));
        exStoreSaveEtag.ParamName.Should().Be("storeName");
        exStoreSaveEtag.Message.Should().Contain("Store name");
        var exKeySaveEtag = await Assert.ThrowsAsync<ArgumentException>(() => daprClient.SaveStateWithResultAsync("store", " ", "v", "etag"));
        exKeySaveEtag.ParamName.Should().Be("key");
        exKeySaveEtag.Message.Should().Contain("Key");

        var exStoreDel = await Assert.ThrowsAsync<ArgumentException>(() => daprClient.DeleteStateWithResultAsync(" ", "k", "etag"));
        exStoreDel.ParamName.Should().Be("storeName");
        exStoreDel.Message.Should().Contain("Store name");
        var exKeyDel = await Assert.ThrowsAsync<ArgumentException>(() => daprClient.DeleteStateWithResultAsync("store", " ", "etag"));
        exKeyDel.ParamName.Should().Be("key");
        exKeyDel.Message.Should().Contain("Key");

        NSubstitute.SubstituteExtensions.Returns(
            daprClient.GetStateAndETagAsync<string>("store", "k", null, null, default),
            ("val", null!));
        var etagRes = await daprClient.GetStateAndETagWithResultAsync<string>("store", "k");
        etagRes.IsSuccess.Should().BeTrue();
        etagRes.Value.ETag.Should().BeEmpty();
    }
}
