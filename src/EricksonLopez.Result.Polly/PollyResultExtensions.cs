// Copyright © Erickson Lopez. MIT License.
using System;
using System.Threading;
using System.Threading.Tasks;
using Polly;

namespace EricksonLopez.Result.Polly;

/// <summary>
/// Provides execution and composition extension methods on <see cref="ResiliencePipeline"/> and <see cref="ResiliencePipeline{T}"/>
/// for executing monadic pipelines returning <see cref="Result"/> and <see cref="Result{TValue}"/>.
/// </summary>
public static class PollyResultExtensions
{
    /// <summary>
    /// Executes the specified callback through the resilience pipeline.
    /// </summary>
    /// <typeparam name="T">The result value type.</typeparam>
    /// <param name="pipeline">The resilience pipeline.</param>
    /// <param name="callback">The callback to execute.</param>
    /// <returns>The executed <see cref="Result{TValue}"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="pipeline"/> or <paramref name="callback"/> is <see langword="null"/>.</exception>
    public static Result<T> ExecuteResult<T>(
        this ResiliencePipeline pipeline,
        Func<Result<T>> callback)
    {
        ArgumentNullException.ThrowIfNull(pipeline);
        ArgumentNullException.ThrowIfNull(callback);

        return pipeline.Execute(static state => state(), callback);
    }

    /// <summary>
    /// Executes the specified callback through the resilience pipeline with state to avoid closure allocation.
    /// </summary>
    /// <typeparam name="T">The result value type.</typeparam>
    /// <typeparam name="TState">The state type passed to the callback.</typeparam>
    /// <param name="pipeline">The resilience pipeline.</param>
    /// <param name="state">The state instance.</param>
    /// <param name="callback">The callback to execute.</param>
    /// <returns>The executed <see cref="Result{TValue}"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="pipeline"/> or <paramref name="callback"/> is <see langword="null"/>.</exception>
    public static Result<T> ExecuteResult<T, TState>(
        this ResiliencePipeline pipeline,
        TState state,
        Func<TState, Result<T>> callback)
    {
        ArgumentNullException.ThrowIfNull(pipeline);
        ArgumentNullException.ThrowIfNull(callback);

        return pipeline.Execute(static s => s.callback(s.state), (callback, state));
    }

    /// <summary>
    /// Asynchronously executes the specified callback through the resilience pipeline.
    /// </summary>
    /// <typeparam name="T">The result value type.</typeparam>
    /// <param name="pipeline">The resilience pipeline.</param>
    /// <param name="callback">The asynchronous callback to execute.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the executed <see cref="Result{TValue}"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="pipeline"/> or <paramref name="callback"/> is <see langword="null"/>.</exception>
    public static ValueTask<Result<T>> ExecuteResultAsync<T>(
        this ResiliencePipeline pipeline,
        Func<CancellationToken, ValueTask<Result<T>>> callback,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pipeline);
        ArgumentNullException.ThrowIfNull(callback);

        return pipeline.ExecuteAsync(static async (cb, ct) => await cb(ct).ConfigureAwait(false), callback, cancellationToken);
    }

    /// <summary>
    /// Asynchronously executes the specified callback through the resilience pipeline with state to avoid closure allocation.
    /// </summary>
    /// <typeparam name="T">The result value type.</typeparam>
    /// <typeparam name="TState">The state type passed to the callback.</typeparam>
    /// <param name="pipeline">The resilience pipeline.</param>
    /// <param name="state">The state value forwarded to <paramref name="callback"/>.</param>
    /// <param name="callback">The asynchronous callback to execute.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the executed <see cref="Result{TValue}"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="pipeline"/> or <paramref name="callback"/> is <see langword="null"/>.</exception>
    public static ValueTask<Result<T>> ExecuteResultAsync<T, TState>(
        this ResiliencePipeline pipeline,
        TState state,
        Func<TState, CancellationToken, ValueTask<Result<T>>> callback,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pipeline);
        ArgumentNullException.ThrowIfNull(callback);

        return pipeline.ExecuteAsync(static async (s, ct) => await s.callback(s.state, ct).ConfigureAwait(false), (callback, state), cancellationToken);
    }

    /// <summary>
    /// Executes the specified generic resilience pipeline callback.
    /// </summary>
    /// <typeparam name="T">The result value type.</typeparam>
    /// <param name="pipeline">The typed resilience pipeline.</param>
    /// <param name="callback">The callback to execute.</param>
    /// <returns>The executed <see cref="Result{TValue}"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="pipeline"/> or <paramref name="callback"/> is <see langword="null"/>.</exception>
    public static Result<T> ExecuteResult<T>(
        this ResiliencePipeline<Result<T>> pipeline,
        Func<Result<T>> callback)
    {
        ArgumentNullException.ThrowIfNull(pipeline);
        ArgumentNullException.ThrowIfNull(callback);

        return pipeline.Execute(static state => state(), callback);
    }

    /// <summary>
    /// Executes the specified generic resilience pipeline callback with state to avoid closure allocation.
    /// </summary>
    /// <typeparam name="T">The result value type.</typeparam>
    /// <typeparam name="TState">The state type passed to the callback.</typeparam>
    /// <param name="pipeline">The typed resilience pipeline.</param>
    /// <param name="state">The state value forwarded to <paramref name="callback"/>.</param>
    /// <param name="callback">The callback to execute.</param>
    /// <returns>The executed <see cref="Result{TValue}"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="pipeline"/> or <paramref name="callback"/> is <see langword="null"/>.</exception>
    public static Result<T> ExecuteResult<T, TState>(
        this ResiliencePipeline<Result<T>> pipeline,
        TState state,
        Func<TState, Result<T>> callback)
    {
        ArgumentNullException.ThrowIfNull(pipeline);
        ArgumentNullException.ThrowIfNull(callback);

        return pipeline.Execute(static s => s.callback(s.state), (callback, state));
    }

    /// <summary>
    /// Asynchronously executes the specified generic resilience pipeline callback.
    /// </summary>
    /// <typeparam name="T">The result value type.</typeparam>
    /// <param name="pipeline">The generic resilience pipeline.</param>
    /// <param name="callback">The asynchronous callback to execute.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the executed <see cref="Result{TValue}"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="pipeline"/> or <paramref name="callback"/> is <see langword="null"/>.</exception>
    public static ValueTask<Result<T>> ExecuteResultAsync<T>(
        this ResiliencePipeline<Result<T>> pipeline,
        Func<CancellationToken, ValueTask<Result<T>>> callback,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pipeline);
        ArgumentNullException.ThrowIfNull(callback);

        return pipeline.ExecuteAsync(static async (cb, ct) => await cb(ct).ConfigureAwait(false), callback, cancellationToken);
    }

    /// <summary>
    /// Asynchronously executes the specified generic resilience pipeline callback with state to avoid closure allocation.
    /// </summary>
    /// <typeparam name="T">The result value type.</typeparam>
    /// <typeparam name="TState">The state type passed to the callback.</typeparam>
    /// <param name="pipeline">The typed resilience pipeline.</param>
    /// <param name="state">The state value forwarded to <paramref name="callback"/>.</param>
    /// <param name="callback">The asynchronous callback to execute.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the executed <see cref="Result{TValue}"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="pipeline"/> or <paramref name="callback"/> is <see langword="null"/>.</exception>
    public static ValueTask<Result<T>> ExecuteResultAsync<T, TState>(
        this ResiliencePipeline<Result<T>> pipeline,
        TState state,
        Func<TState, CancellationToken, ValueTask<Result<T>>> callback,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pipeline);
        ArgumentNullException.ThrowIfNull(callback);

        return pipeline.ExecuteAsync(static async (s, ct) => await s.callback(s.state, ct).ConfigureAwait(false), (callback, state), cancellationToken);
    }

    /// <summary>
    /// Executes the specified non-generic callback through the resilience pipeline.
    /// </summary>
    /// <param name="pipeline">The resilience pipeline.</param>
    /// <param name="callback">The callback to execute.</param>
    /// <returns>The executed <see cref="Result"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="pipeline"/> or <paramref name="callback"/> is <see langword="null"/>.</exception>
    public static Result ExecuteResult(
        this ResiliencePipeline pipeline,
        Func<Result> callback)
    {
        ArgumentNullException.ThrowIfNull(pipeline);
        ArgumentNullException.ThrowIfNull(callback);

        return pipeline.Execute(static state => state(), callback);
    }

    /// <summary>
    /// Executes the specified non-generic callback through the resilience pipeline with state to avoid closure allocation.
    /// </summary>
    /// <typeparam name="TState">The state type passed to the callback.</typeparam>
    /// <param name="pipeline">The resilience pipeline.</param>
    /// <param name="state">The state instance.</param>
    /// <param name="callback">The callback to execute.</param>
    /// <returns>The executed <see cref="Result"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="pipeline"/> or <paramref name="callback"/> is <see langword="null"/>.</exception>
    public static Result ExecuteResult<TState>(
        this ResiliencePipeline pipeline,
        TState state,
        Func<TState, Result> callback)
    {
        ArgumentNullException.ThrowIfNull(pipeline);
        ArgumentNullException.ThrowIfNull(callback);

        return pipeline.Execute(static s => s.callback(s.state), (callback, state));
    }

    /// <summary>
    /// Asynchronously executes the specified non-generic callback through the resilience pipeline.
    /// </summary>
    /// <param name="pipeline">The resilience pipeline.</param>
    /// <param name="callback">The asynchronous callback to execute.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the executed <see cref="Result"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="pipeline"/> or <paramref name="callback"/> is <see langword="null"/>.</exception>
    public static ValueTask<Result> ExecuteResultAsync(
        this ResiliencePipeline pipeline,
        Func<CancellationToken, ValueTask<Result>> callback,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pipeline);
        ArgumentNullException.ThrowIfNull(callback);

        return pipeline.ExecuteAsync(static async (cb, ct) => await cb(ct).ConfigureAwait(false), callback, cancellationToken);
    }

    /// <summary>
    /// Asynchronously executes the specified non-generic callback through the resilience pipeline with state to avoid closure allocation.
    /// </summary>
    /// <typeparam name="TState">The state type passed to the callback.</typeparam>
    /// <param name="pipeline">The resilience pipeline.</param>
    /// <param name="state">The state value forwarded to <paramref name="callback"/>.</param>
    /// <param name="callback">The asynchronous callback to execute.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the executed <see cref="Result"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="pipeline"/> or <paramref name="callback"/> is <see langword="null"/>.</exception>
    public static ValueTask<Result> ExecuteResultAsync<TState>(
        this ResiliencePipeline pipeline,
        TState state,
        Func<TState, CancellationToken, ValueTask<Result>> callback,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pipeline);
        ArgumentNullException.ThrowIfNull(callback);

        return pipeline.ExecuteAsync(static async (s, ct) => await s.callback(s.state, ct).ConfigureAwait(false), (callback, state), cancellationToken);
    }

    /// <summary>
    /// Executes the specified callback through a typed <see cref="ResiliencePipeline{Result}"/>.
    /// </summary>
    /// <param name="pipeline">The typed resilience pipeline.</param>
    /// <param name="callback">The callback to execute.</param>
    /// <returns>The executed <see cref="Result"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="pipeline"/> or <paramref name="callback"/> is <see langword="null"/>.</exception>
    public static Result ExecuteResult(
        this ResiliencePipeline<Result> pipeline,
        Func<Result> callback)
    {
        ArgumentNullException.ThrowIfNull(pipeline);
        ArgumentNullException.ThrowIfNull(callback);

        return pipeline.Execute(static state => state(), callback);
    }

    /// <summary>
    /// Executes the specified callback through a typed <see cref="ResiliencePipeline{Result}"/> with state to avoid closure allocation.
    /// </summary>
    /// <typeparam name="TState">The state type passed to the callback.</typeparam>
    /// <param name="pipeline">The typed resilience pipeline.</param>
    /// <param name="state">The state value forwarded to <paramref name="callback"/>.</param>
    /// <param name="callback">The callback to execute.</param>
    /// <returns>The executed <see cref="Result"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="pipeline"/> or <paramref name="callback"/> is <see langword="null"/>.</exception>
    public static Result ExecuteResult<TState>(
        this ResiliencePipeline<Result> pipeline,
        TState state,
        Func<TState, Result> callback)
    {
        ArgumentNullException.ThrowIfNull(pipeline);
        ArgumentNullException.ThrowIfNull(callback);

        return pipeline.Execute(static s => s.callback(s.state), (callback, state));
    }

    /// <summary>
    /// Asynchronously executes the specified callback through a typed <see cref="ResiliencePipeline{Result}"/>.
    /// </summary>
    /// <param name="pipeline">The typed resilience pipeline.</param>
    /// <param name="callback">The asynchronous callback to execute.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the executed <see cref="Result"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="pipeline"/> or <paramref name="callback"/> is <see langword="null"/>.</exception>
    public static ValueTask<Result> ExecuteResultAsync(
        this ResiliencePipeline<Result> pipeline,
        Func<CancellationToken, ValueTask<Result>> callback,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pipeline);
        ArgumentNullException.ThrowIfNull(callback);

        return pipeline.ExecuteAsync(static async (cb, ct) => await cb(ct).ConfigureAwait(false), callback, cancellationToken);
    }

    /// <summary>
    /// Asynchronously executes the specified callback through a typed <see cref="ResiliencePipeline{Result}"/> with state to avoid closure allocation.
    /// </summary>
    /// <typeparam name="TState">The state type passed to the callback.</typeparam>
    /// <param name="pipeline">The typed resilience pipeline.</param>
    /// <param name="state">The state value forwarded to <paramref name="callback"/>.</param>
    /// <param name="callback">The asynchronous callback to execute.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the executed <see cref="Result"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="pipeline"/> or <paramref name="callback"/> is <see langword="null"/>.</exception>
    public static ValueTask<Result> ExecuteResultAsync<TState>(
        this ResiliencePipeline<Result> pipeline,
        TState state,
        Func<TState, CancellationToken, ValueTask<Result>> callback,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pipeline);
        ArgumentNullException.ThrowIfNull(callback);

        return pipeline.ExecuteAsync(static async (s, ct) => await s.callback(s.state, ct).ConfigureAwait(false), (callback, state), cancellationToken);
    }
}
