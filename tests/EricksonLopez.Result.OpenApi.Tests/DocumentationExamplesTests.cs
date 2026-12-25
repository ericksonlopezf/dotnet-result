// Copyright © Erickson Lopez. MIT License.
using System.Collections.Generic;
using System.Threading.Tasks;
using AwesomeAssertions;
using EricksonLopez.Result;
using EricksonLopez.Result.AspNetCore;
using EricksonLopez.Result.OpenApi;
using EricksonLopez.Result.Testing;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace EricksonLopez.Result.OpenApi.Tests;

/// <summary>
/// Regression tests for RESULT-AUDIT-DOC-001 ensuring that code snippets in README.md compile and execute accurately.
/// </summary>
public class DocumentationExamplesTests
{
    public sealed record CreateCustomerCommand(string Name, int Age);
    public sealed record Customer(string Name, int Age);
    public sealed record User(string Name);

    public static Result<Customer> CreateCustomer(CreateCustomerCommand command)
    {
        var innerErrors = new List<Error>();

        if (string.IsNullOrWhiteSpace(command.Name))
            innerErrors.Add(Error.Validation("Customer.NameRequired", "Name is required."));

        if (command.Age < 18)
            innerErrors.Add(Error.Validation("Customer.Underage", "Customer must be at least 18 years old."));

        if (innerErrors.Count > 0)
        {
            return Error.Create("Customer.InvalidPayload", "Customer validation failed.")
                .WithType(ErrorType.Validation)
                .WithInnerErrors(innerErrors)
                .Build();
        }

        return new Customer(command.Name, command.Age);
    }

    [Fact]
    public void Readme_CreateCustomer_ErrorBuilder_Snippet_CompilesAndValidates()
    {
        var failure = CreateCustomer(new CreateCustomerCommand("", 16));
        failure.IsFailure.Should().BeTrue();
        failure.Error.Code.Should().Be("Customer.InvalidPayload");
        failure.Error.InnerErrors.Should().HaveCount(2);

        var success = CreateCustomer(new CreateCustomerCommand("Erickson", 30));
        success.IsSuccess.Should().BeTrue();
        success.Value.Name.Should().Be("Erickson");
    }

    [Fact]
    public void Readme_AspNetCore_And_OpenApi_ProducesResult_Snippet_CompilesWithoutAmbiguity()
    {
        var builder = WebApplication.CreateBuilder();
        using var app = builder.Build();

        var endpoint = app.MapPost("/orders", () => Result.Success(new Customer("Erickson", 30)))
            .AddResultEndpointFilter()
            .ProducesResult<Customer>(StatusCodes.Status200OK);

        endpoint.Should().NotBeNull();
    }

    [Fact]
    public async Task Readme_Testing_FluentAssertions_Snippet_CompilesAndExecutes()
    {
        Result<User> successResult = Result.Success(new User("Erickson"));
        User user = successResult.ShouldBeSuccess();
        Assert.Equal("Erickson", user.Name);

        Result<User> failureResult = await Task.FromResult(
            Result.Failure<User>(Error.NotFound("User.NotFound", "User not found")));

        failureResult.ShouldBeFailure()
            .ShouldHaveErrorCode("User.NotFound")
            .ShouldHaveErrorType(ErrorType.NotFound);
    }
}
