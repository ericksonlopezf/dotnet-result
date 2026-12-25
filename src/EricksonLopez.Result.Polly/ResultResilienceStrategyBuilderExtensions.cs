// Copyright © Erickson Lopez. MIT License.
using System;
using Polly;
using Polly.CircuitBreaker;
using Polly.Retry;

namespace EricksonLopez.Result.Polly;

/// <summary>
/// Provides extension methods for <see cref="ResiliencePipelineBuilder"/> and <see cref="PredicateBuilder"/>
/// to configure retry and circuit-breaker resilience strategies tailored for <see cref="Result"/> and <see cref="Result{TValue}"/>.
/// </summary>
public static class ResultResilienceStrategyBuilderExtensions
{
    /// <summary>
    /// Configures a predicate that matches any failed <see cref="Result{TValue}"/> whose error has <see cref="ErrorRetryability.Transient"/>.
    /// </summary>
    /// <typeparam name="T">The result value type.</typeparam>
    /// <param name="predicateBuilder">The predicate builder instance.</param>
    /// <returns>The predicate builder configured for retryable errors.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="predicateBuilder"/> is <see langword="null"/>.</exception>
    public static PredicateBuilder<Result<T>> HandleRetryableError<T>(this PredicateBuilder<Result<T>> predicateBuilder)
    {
        ArgumentNullException.ThrowIfNull(predicateBuilder);

        return predicateBuilder.HandleResult(static r => r.IsFailure && r.Error.Retryability == ErrorRetryability.Transient);
    }

    /// <summary>
    /// Configures a predicate that matches any failed <see cref="Result"/> whose error has <see cref="ErrorRetryability.Transient"/>.
    /// </summary>
    /// <param name="predicateBuilder">The predicate builder instance.</param>
    /// <returns>The predicate builder configured for retryable errors.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="predicateBuilder"/> is <see langword="null"/>.</exception>
    public static PredicateBuilder<Result> HandleRetryableError(this PredicateBuilder<Result> predicateBuilder)
    {
        ArgumentNullException.ThrowIfNull(predicateBuilder);

        return predicateBuilder.HandleResult(static r => r.IsFailure && r.Error.Retryability == ErrorRetryability.Transient);
    }

    /// <summary>
    /// Adds a retry strategy to the pipeline configured to retry when an operation returns a failed <see cref="Result{TValue}"/>
    /// with <see cref="ErrorRetryability.Transient"/> or throws a non-fatal, non-cancellation exception.
    /// </summary>
    /// <typeparam name="T">The result value type.</typeparam>
    /// <param name="builder">The resilience pipeline builder.</param>
    /// <param name="maxRetryAttempts">The maximum number of retry attempts. Defaults to 3.</param>
    /// <param name="delay">The delay between retries. If <see langword="null"/>, a default constant delay is applied.</param>
    /// <returns>The resilience pipeline builder with the retry strategy configured.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <see langword="null"/>.</exception>
    public static ResiliencePipelineBuilder<Result<T>> AddResultRetry<T>(
        this ResiliencePipelineBuilder<Result<T>> builder,
        int maxRetryAttempts = 3,
        TimeSpan? delay = null)
    {
        ArgumentNullException.ThrowIfNull(builder);

        var options = new RetryStrategyOptions<Result<T>>
        {
            MaxRetryAttempts = maxRetryAttempts,
            Delay = delay ?? TimeSpan.FromMilliseconds(200),
            ShouldHandle = CreateDefaultPredicate<Result<T>>(new PredicateBuilder<Result<T>>().HandleRetryableError())
        };

        return builder.AddRetry(options);
    }

    /// <summary>
    /// Adds a retry strategy to the pipeline configured to retry when an operation returns a failed <see cref="Result"/>
    /// with <see cref="ErrorRetryability.Transient"/> or throws a non-fatal, non-cancellation exception.
    /// </summary>
    /// <param name="builder">The resilience pipeline builder.</param>
    /// <param name="maxRetryAttempts">The maximum number of retry attempts. Defaults to 3.</param>
    /// <param name="delay">The delay between retries. If <see langword="null"/>, a default constant delay is applied.</param>
    /// <returns>The resilience pipeline builder with the retry strategy configured.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <see langword="null"/>.</exception>
    public static ResiliencePipelineBuilder<Result> AddResultRetry(
        this ResiliencePipelineBuilder<Result> builder,
        int maxRetryAttempts = 3,
        TimeSpan? delay = null)
    {
        ArgumentNullException.ThrowIfNull(builder);

        var options = new RetryStrategyOptions<Result>
        {
            MaxRetryAttempts = maxRetryAttempts,
            Delay = delay ?? TimeSpan.FromMilliseconds(200),
            ShouldHandle = CreateDefaultPredicate<Result>(new PredicateBuilder<Result>().HandleRetryableError())
        };

        return builder.AddRetry(options);
    }

    /// <summary>
    /// Adds a circuit-breaker strategy configured to count transient <see cref="Result{TValue}"/> failures and non-fatal exceptions.
    /// </summary>
    /// <typeparam name="T">The result value type.</typeparam>
    /// <param name="builder">The resilience pipeline builder.</param>
    /// <param name="failureRatio">The failure-to-success ratio at which the circuit opens (default 0.5).</param>
    /// <param name="minimumThroughput">The minimum throughput before evaluating failure ratio (default 10).</param>
    /// <param name="samplingDuration">The rolling sampling window (default 30 seconds).</param>
    /// <param name="breakDuration">The open-circuit duration (default 30 seconds).</param>
    /// <returns>The resilience pipeline builder with the circuit breaker configured.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <see langword="null"/>.</exception>
    public static ResiliencePipelineBuilder<Result<T>> AddResultCircuitBreaker<T>(
        this ResiliencePipelineBuilder<Result<T>> builder,
        double failureRatio = 0.5,
        int minimumThroughput = 10,
        TimeSpan? samplingDuration = null,
        TimeSpan? breakDuration = null)
    {
        ArgumentNullException.ThrowIfNull(builder);

        var options = new CircuitBreakerStrategyOptions<Result<T>>
        {
            FailureRatio = failureRatio,
            MinimumThroughput = minimumThroughput,
            SamplingDuration = samplingDuration ?? TimeSpan.FromSeconds(30),
            BreakDuration = breakDuration ?? TimeSpan.FromSeconds(30),
            ShouldHandle = CreateDefaultPredicate<Result<T>>(new PredicateBuilder<Result<T>>().HandleRetryableError())
        };

        return builder.AddCircuitBreaker(options);
    }

    /// <summary>
    /// Adds a circuit-breaker strategy configured to count transient <see cref="Result"/> failures and non-fatal exceptions.
    /// </summary>
    /// <param name="builder">The resilience pipeline builder.</param>
    /// <param name="failureRatio">The failure-to-success ratio at which the circuit opens (default 0.5).</param>
    /// <param name="minimumThroughput">The minimum throughput before evaluating failure ratio (default 10).</param>
    /// <param name="samplingDuration">The rolling sampling window (default 30 seconds).</param>
    /// <param name="breakDuration">The open-circuit duration (default 30 seconds).</param>
    /// <returns>The resilience pipeline builder with the circuit breaker configured.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <see langword="null"/>.</exception>
    public static ResiliencePipelineBuilder<Result> AddResultCircuitBreaker(
        this ResiliencePipelineBuilder<Result> builder,
        double failureRatio = 0.5,
        int minimumThroughput = 10,
        TimeSpan? samplingDuration = null,
        TimeSpan? breakDuration = null)
    {
        ArgumentNullException.ThrowIfNull(builder);

        var options = new CircuitBreakerStrategyOptions<Result>
        {
            FailureRatio = failureRatio,
            MinimumThroughput = minimumThroughput,
            SamplingDuration = samplingDuration ?? TimeSpan.FromSeconds(30),
            BreakDuration = breakDuration ?? TimeSpan.FromSeconds(30),
            ShouldHandle = CreateDefaultPredicate<Result>(new PredicateBuilder<Result>().HandleRetryableError())
        };

        return builder.AddCircuitBreaker(options);
    }

    private static PredicateBuilder<TResult> CreateDefaultPredicate<TResult>(PredicateBuilder<TResult> builder)
        => builder.Handle<Exception>(static ex => ex is not OperationCanceledException && !IsFatalException(ex));

    private static bool IsFatalException(Exception ex)
        => ex is OutOfMemoryException
            or AccessViolationException
            or StackOverflowException
            or AppDomainUnloadedException
            or BadImageFormatException
            or InvalidProgramException;
}
