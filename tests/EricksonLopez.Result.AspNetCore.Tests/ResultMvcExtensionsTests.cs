// Copyright © Erickson Lopez. MIT License.
using AwesomeAssertions;
using EricksonLopez.Result;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace EricksonLopez.Result.AspNetCore.Tests;

public sealed class ResultMvcExtensionsTests
{
    [Fact]
    public void ToActionResult_GenericResultSuccess_ReturnsOkObjectResultWithValue()
    {
        var result = Result<string>.Success("hello world");
        var actionResult = result.ToActionResult();

        actionResult.Should().BeOfType<OkObjectResult>();
        var okResult = (OkObjectResult)actionResult;
        okResult.Value.Should().Be("hello world");
        okResult.StatusCode.Should().Be(StatusCodes.Status200OK);
    }

    [Fact]
    public void ToActionResult_GenericResultFailure_ReturnsObjectResultWithProblemDetails()
    {
        var error = Error.Validation("TEST.VAL", "Validation failed");
        var result = Result<string>.Failure(error);
        var actionResult = result.ToActionResult();

        actionResult.Should().BeOfType<ObjectResult>();
        var objectResult = (ObjectResult)actionResult;
        objectResult.StatusCode.Should().Be(StatusCodes.Status400BadRequest);

        objectResult.Value.Should().BeOfType<ProblemDetails>();
        var problem = (ProblemDetails)objectResult.Value!;
        problem.Status.Should().Be(StatusCodes.Status400BadRequest);
        problem.Detail.Should().Be("An error occurred.");
        problem.Extensions["errorCode"].Should().Be("TEST.VAL");
    }

    [Fact]
    public void ToActionResult_WithCustomOptions_HonorsIncludeDescriptionAndCustomStatusCodes()
    {
        var options = new ResultHttpOptions
        {
            IncludeDescription = true
        };
        options.ConfigureStatusCode(ErrorType.Validation, StatusCodes.Status422UnprocessableEntity);

        var error = Error.Validation("TEST.VAL", "Detailed validation message");
        var result = Result<string>.Failure(error);
        var actionResult = result.ToActionResult(options);

        actionResult.Should().BeOfType<ObjectResult>();
        var objectResult = (ObjectResult)actionResult;
        objectResult.StatusCode.Should().Be(StatusCodes.Status422UnprocessableEntity);

        var problem = (ProblemDetails)objectResult.Value!;
        problem.Status.Should().Be(StatusCodes.Status422UnprocessableEntity);
        problem.Detail.Should().Be("Detailed validation message");
        problem.Extensions["errorCode"].Should().Be("TEST.VAL");
    }

    [Fact]
    public void ToActionResult_NonGenericResultSuccess_ReturnsNoContentResult()
    {
        var result = Result.Success();
        var actionResult = result.ToActionResult();

        actionResult.Should().BeOfType<NoContentResult>();
        var noContent = (NoContentResult)actionResult;
        noContent.StatusCode.Should().Be(StatusCodes.Status204NoContent);
    }

    [Fact]
    public void ToActionResult_NonGenericResultFailure_ReturnsObjectResultWithProblemDetails()
    {
        var error = Error.NotFound("ITEM.NOT_FOUND", "Item does not exist");
        var result = Result.Failure(error);
        var actionResult = result.ToActionResult();

        actionResult.Should().BeOfType<ObjectResult>();
        var objectResult = (ObjectResult)actionResult;
        objectResult.StatusCode.Should().Be(StatusCodes.Status404NotFound);

        objectResult.Value.Should().BeOfType<ProblemDetails>();
        var problem = (ProblemDetails)objectResult.Value!;
        problem.Status.Should().Be(StatusCodes.Status404NotFound);
        problem.Detail.Should().Be("An error occurred.");
        problem.Extensions["errorCode"].Should().Be("ITEM.NOT_FOUND");
    }
}
