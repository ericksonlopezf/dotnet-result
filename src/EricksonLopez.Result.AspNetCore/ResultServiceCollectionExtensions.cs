// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.Result;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace EricksonLopez.Result.AspNetCore;

/// <summary>
/// Provides extension methods for registering Result HTTP integration services in an <see cref="IServiceCollection"/>.
/// </summary>
public static class ResultServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="ResultHttpOptions"/> with the ASP.NET Core options system, optionally
    /// configuring the options using the provided <paramref name="configure"/> delegate.
    /// </summary>
    /// <param name="services">The service collection to add services to.</param>
    /// <param name="configure">
    /// An optional delegate to configure <see cref="ResultHttpOptions"/> during application startup.
    /// All calls to <see cref="ResultHttpOptions.ConfigureStatusCode"/> must be made before the first request
    /// is processed. After the first request, the options are frozen.
    /// </param>
    /// <returns>The original <see cref="IServiceCollection"/> for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="services"/> is <see langword="null"/>.</exception>
    /// <example>
    /// <code>
    /// builder.Services.AddResultHttpOptions(options =>
    /// {
    ///     options.ConfigureStatusCode(ErrorType.Failure, StatusCodes.Status422UnprocessableEntity);
    ///     options.DefaultSuccessStatusCode = StatusCodes.Status200OK;
    /// });
    ///
    /// // Then add the filter to your endpoint or group:
    /// app.MapPost("/cmd", Handler).AddResultEndpointFilter();
    /// </code>
    /// </example>
    public static IServiceCollection AddResultHttpOptions(
        this IServiceCollection services,
        Action<ResultHttpOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        if (configure is not null)
        {
            services.Configure<ResultHttpOptions>(configure);
        }
        else
        // Stryker disable once Block : Equivalent since ConfigureHttpJsonOptions unconditionally calls AddOptions()
        {
            // Register with default options so IOptions<ResultHttpOptions> resolves without explicit configuration
            // Stryker disable once Statement : Equivalent since ConfigureHttpJsonOptions unconditionally calls AddOptions()
            services.AddOptions<ResultHttpOptions>();
        }

        services.ConfigureHttpJsonOptions(static jsonOptions =>
        {
            if (!jsonOptions.SerializerOptions.TypeInfoResolverChain.Contains(AspNetCoreJsonSerializerContext.Default))
            {
                jsonOptions.SerializerOptions.TypeInfoResolverChain.Insert(0, AspNetCoreJsonSerializerContext.Default);
            }
        });

        return services;
    }

    /// <summary>
    /// Registers ASP.NET Core ProblemDetails services along with <see cref="ResultHttpOptions"/> and
    /// <see cref="AspNetCoreJsonSerializerContext"/> for NativeAOT-compatible RFC 9457 ProblemDetails serialization.
    /// </summary>
    /// <param name="services">The service collection to add services to.</param>
    /// <param name="configure">An optional delegate to configure <see cref="ResultHttpOptions"/>.</param>
    /// <returns>The original <see cref="IServiceCollection"/> for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="services"/> is <see langword="null"/>.</exception>
    public static IServiceCollection AddResultProblemDetails(
        this IServiceCollection services,
        Action<ResultHttpOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddProblemDetails();
        return services.AddResultHttpOptions(configure);
    }

    /// <summary>
    /// Registers <see cref="ProblemDetailsExceptionHandler"/> alongside RFC 9457 ProblemDetails and NativeAOT JSON serialization.
    /// </summary>
    /// <param name="services">The service collection to add services to.</param>
    /// <param name="configure">An optional delegate to configure <see cref="ResultHttpOptions"/>.</param>
    /// <returns>The original <see cref="IServiceCollection"/> for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="services"/> is <see langword="null"/>.</exception>
    public static IServiceCollection AddResultExceptionHandler(
        this IServiceCollection services,
        Action<ResultHttpOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddExceptionHandler<ProblemDetailsExceptionHandler>();
        return services.AddResultProblemDetails(configure);
    }
}



