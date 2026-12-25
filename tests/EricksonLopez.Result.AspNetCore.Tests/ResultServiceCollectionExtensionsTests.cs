// Copyright © Erickson Lopez. MIT License.
using System;
using AwesomeAssertions;
using EricksonLopez.Result;
using EricksonLopez.Result.AspNetCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

namespace EricksonLopez.Result.AspNetCore.Tests;

public class ResultServiceCollectionExtensionsTests
{
    [Fact]
    public void AddResultHttpOptions_WhenWithConfigure_RegistersOptions()
    {
        var services = new ServiceCollection();
        services.AddResultHttpOptions(opts => opts.DefaultSuccessStatusCode = 201);

        var sp = services.BuildServiceProvider();
        var options = sp.GetRequiredService<IOptions<ResultHttpOptions>>().Value;

        options.DefaultSuccessStatusCode.Should().Be(201);
    }

    [Fact]
    public void AddResultHttpOptions_WhenWithoutConfigure_RegistersDefaultOptions()
    {
        var services = new ServiceCollection();
        services.AddResultHttpOptions();

        var sp = services.BuildServiceProvider();
        var options = sp.GetRequiredService<IOptions<ResultHttpOptions>>().Value;

        options.Should().NotBeNull();
        options.DefaultSuccessStatusCode.Should().Be(204);
    }

    [Fact]
    public void AddResultHttpOptions_WhenServicesNullAndWithConfigure_ThrowsArgumentNullException()
    {
        IServiceCollection services = null!;
        Action act = () => services.AddResultHttpOptions(opts => opts.DefaultSuccessStatusCode = 200);

        var ex = act.Should().Throw<ArgumentNullException>().WithParameterName("services").Which;
        ex.StackTrace.Should().Contain(nameof(ResultServiceCollectionExtensions))
            .And.NotContain("OptionsConfigurationServiceCollectionExtensions");
    }

    [Fact]
    public void AddResultHttpOptions_WhenServicesNullWithoutConfigure_ThrowsArgumentNullException()
    {
        IServiceCollection services = null!;
        Action act = () => services.AddResultHttpOptions();

        var ex = act.Should().Throw<ArgumentNullException>().WithParameterName("services").Which;
        ex.StackTrace.Should().Contain(nameof(ResultServiceCollectionExtensions))
            .And.NotContain("OptionsServiceCollectionExtensions");
    }

    [Fact]
    public void AddResultHttpOptions_WhenConfigureNull_ExplicitlyRegistersOptionsAndIdempotentJsonContext()
    {
        var services = new ServiceCollection();
        services.AddResultHttpOptions();
        services.AddResultHttpOptions();

        System.Linq.Enumerable.Any(services, sd => sd.ServiceType == typeof(IOptions<>))
            .Should().BeTrue();

        using var sp = services.BuildServiceProvider();
        var options = sp.GetRequiredService<IOptions<ResultHttpOptions>>().Value;
        options.Should().NotBeNull();
        options.DefaultSuccessStatusCode.Should().Be(204);

        var jsonOptions = sp.GetRequiredService<IOptions<Microsoft.AspNetCore.Http.Json.JsonOptions>>().Value;
        jsonOptions.SerializerOptions.TypeInfoResolverChain[0].Should().BeSameAs(AspNetCoreJsonSerializerContext.Default);
        System.Linq.Enumerable.Count(
            jsonOptions.SerializerOptions.TypeInfoResolverChain,
            r => ReferenceEquals(r, AspNetCoreJsonSerializerContext.Default))
            .Should().Be(1);
    }

    [Fact]
    public void AddResultProblemDetails_WhenServicesNullAndWithConfigure_ThrowsArgumentNullException()
    {
        IServiceCollection services = null!;
        Action act = () => services.AddResultProblemDetails(opts => opts.IncludeTraceId = true);

        var ex = act.Should().Throw<ArgumentNullException>().WithParameterName("services").Which;
        ex.StackTrace.Should().Contain(nameof(ResultServiceCollectionExtensions))
            .And.NotContain("ProblemDetailsServiceCollectionExtensions");
    }

    [Fact]
    public void AddResultProblemDetails_WhenValidServices_RegistersProblemDetailsAndOptions()
    {
        var services = new ServiceCollection();
        services.AddResultProblemDetails(opts => opts.DefaultSuccessStatusCode = 202);

        using var sp = services.BuildServiceProvider();
        sp.GetService<Microsoft.AspNetCore.Http.IProblemDetailsService>().Should().NotBeNull();
        var options = sp.GetRequiredService<IOptions<ResultHttpOptions>>().Value;
        options.DefaultSuccessStatusCode.Should().Be(202);
    }
}



