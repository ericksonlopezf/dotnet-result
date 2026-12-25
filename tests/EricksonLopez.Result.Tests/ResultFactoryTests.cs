// Copyright © Erickson Lopez. MIT License.
using EricksonLopez.Result;
using Xunit;

namespace EricksonLopez.Result.Tests;

public sealed class ResultFactoryTests
{
    private static TResponse CreateGenericFailure<TResponse>(Error error)
        where TResponse : IResultFactory<TResponse>
        => TResponse.CreateFailure(error);

    [Fact]
    public void CreateFailure_OnNonGenericResult_ProducesFailureOutcomeWithoutReflection()
    {
        var err = Error.Validation("Auth.Denied", "Access denied.");
        Result failure = CreateGenericFailure<Result>(err);

        Assert.True(failure.IsFailure);
        Assert.False(failure.IsSuccess);
        Assert.Equal("Auth.Denied", failure.Error.Code);
    }

    [Fact]
    public void CreateFailure_OnGenericResult_ProducesTypedFailureOutcomeWithoutReflection()
    {
        var err = Error.Forbidden("Tenant.Mismatch", "Cross-tenant request blocked.");
        Result<int> failure = CreateGenericFailure<Result<int>>(err);

        Assert.True(failure.IsFailure);
        Assert.False(failure.IsSuccess);
        Assert.Equal("Tenant.Mismatch", failure.Error.Code);
    }
}
