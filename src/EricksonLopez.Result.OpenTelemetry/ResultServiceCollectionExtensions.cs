// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics.Metrics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace EricksonLopez.Result.OpenTelemetry;

/// <summary>
/// Provides extension methods for configuring Result OpenTelemetry integrations in an <see cref="IServiceCollection"/>.
/// </summary>
public static class ResultServiceCollectionExtensions
{
    /// <summary>
    /// Adds <see cref="ResultMetrics"/> as a singleton to the service collection using <c>TryAddSingleton</c>,
    /// integrating it with the application's <see cref="IMeterFactory"/> and default cardinality cap
    /// (<see cref="ResultMetrics.DefaultMaxDistinctErrorCodes"/>).
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The original <see cref="IServiceCollection"/> for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="services"/> is <see langword="null"/>.</exception>
    public static IServiceCollection AddResultMetrics(this IServiceCollection services)
        => AddResultMetrics(services, ResultMetrics.DefaultMaxDistinctErrorCodes);

    /// <summary>
    /// Adds <see cref="ResultMetrics"/> as a singleton to the service collection using <c>TryAddSingleton</c>
    /// with a configurable distinct error code cap.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="maxDistinctErrorCodes">Maximum distinct error codes and operation names tracked before collapsing to <see cref="ResultMetrics.OverflowTagValue"/>. Must be greater than zero.</param>
    /// <returns>The original <see cref="IServiceCollection"/> for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="services"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxDistinctErrorCodes"/> is less than or equal to zero.</exception>
    public static IServiceCollection AddResultMetrics(this IServiceCollection services, int maxDistinctErrorCodes)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxDistinctErrorCodes);

        services.TryAddSingleton(sp =>
        {
            var meterFactory = sp.GetRequiredService<IMeterFactory>();
            var meter = meterFactory.Create(ResultMetrics.MeterName, ResultMetrics.AssemblyVersion);
            return new ResultMetrics(meter, ownsMeter: false, maxDistinctErrorCodes: maxDistinctErrorCodes);
        });
        return services;
    }
}
