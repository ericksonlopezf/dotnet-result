// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.Result;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace EricksonLopez.Result.MediatR;

/// <summary>
/// Provides extension methods for registering Result-aware MediatR pipeline behaviors.
/// </summary>
public static class ResultMediatRExtensions
{
    /// <summary>
    /// Registers the <see cref="ResultExceptionBehavior{TRequest, TResponse}"/> pipeline behavior as a transient
    /// <see cref="IPipelineBehavior{TRequest, TResponse}"/> service (and any custom <paramref name="errorFactory"/> as a singleton).
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="errorFactory">
    /// Optional factory to create an <see cref="Error"/> from an unhandled <see cref="Exception"/>.
    /// When <see langword="null"/>, emits a sanitized <see cref="Error.Unexpected(string, string)"/> with
    /// code <c>"Handler.UnexpectedException"</c> and description <c>"An unexpected handler error occurred."</c>.
    /// </param>
    /// <returns>The service collection for chaining.</returns>
    /// <example>
    /// <code>
    /// builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(Program).Assembly));
    /// builder.Services.AddResultExceptionBehavior();
    /// </code>
    /// </example>
    public static IServiceCollection AddResultExceptionBehavior(
        this IServiceCollection services,
        Func<Exception, Error>? errorFactory = null)
    {
        if (errorFactory is not null)
        {
            services.AddSingleton(errorFactory);
        }

        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ResultExceptionBehavior<,>));
        return services;
    }
}

