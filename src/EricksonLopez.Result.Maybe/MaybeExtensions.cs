// Copyright © Erickson Lopez. MIT License.
using System;
using System.Threading;
using System.Threading.Tasks;

namespace EricksonLopez.Result.Maybe;

/// <summary>
/// Provides asynchronous and <see cref="Result{TValue}"/> interoperability extension methods for <see cref="Maybe{T}"/>.
/// </summary>
public static class MaybeExtensions
{
    private static void ThrowIfCancellationRequestedObserving(Task task, CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            if (task.IsFaulted)
            {
                _ = task.Exception;
            }
            else if (!task.IsCompleted)
            {
                _ = task.ContinueWith(
                    static t => _ = t.Exception,
                    CancellationToken.None,
                    TaskContinuationOptions.OnlyOnFaulted,
                    TaskScheduler.Default);
            }

            cancellationToken.ThrowIfCancellationRequested();
        }
    }

    /// <summary>
    /// Converts a <see cref="Result{TValue}"/> into a <see cref="Maybe{T}"/>, preserving <c>Success(null)</c> as <see cref="Maybe{T}.Some(T)"/>
    /// and mapping failures to <see cref="Maybe{T}.None"/>.
    /// </summary>
    /// <typeparam name="T">The underlying value type.</typeparam>
    /// <param name="result">The source result passed by readonly reference.</param>
    /// <returns>A present <see cref="Maybe{T}"/> when <paramref name="result"/> succeeded; otherwise, <see cref="Maybe{T}.None"/>.</returns>
    /// <exception cref="InvalidOperationException"><paramref name="result"/> is an uninitialized <see langword="default"/> value.</exception>
    public static Maybe<T> ToMaybe<T>(this in Result<T> result)
    {
        if (result.IsUninitialized)
        {
            throw new InvalidOperationException("Cannot convert an uninitialized default Result<T> to Maybe<T>.");
        }

        return result.IsSuccess ? Maybe<T>.Some(result.Value) : Maybe<T>.None;
    }

    /// <summary>
    /// Projects the value of a <c>Task&lt;Maybe&lt;T&gt;&gt;</c> using <paramref name="mapper"/>.
    /// </summary>
    /// <typeparam name="T">The source value type.</typeparam>
    /// <typeparam name="TNext">The projected value type.</typeparam>
    /// <param name="maybeTask">The task producing the source <see cref="Maybe{T}"/>.</param>
    /// <param name="mapper">The transformation function applied when the awaited instance has a value.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A <see cref="Task{TResult}"/> representing the asynchronous operation. The task result contains the mapped <see cref="Maybe{TNext}"/> or <see cref="Maybe{TNext}.None"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="maybeTask"/> or <paramref name="mapper"/> is <see langword="null"/>.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static async Task<Maybe<TNext>> Map<T, TNext>(
        this Task<Maybe<T>> maybeTask,
        Func<T, TNext> mapper,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(maybeTask);
        ArgumentNullException.ThrowIfNull(mapper);
        ThrowIfCancellationRequestedObserving(maybeTask, cancellationToken);

        var maybe = await maybeTask.ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();
        return maybe.Map(mapper);
    }

    /// <summary>
    /// Projects the value of a <c>Task&lt;Maybe&lt;T&gt;&gt;</c> with closure-free <paramref name="state"/>.
    /// </summary>
    /// <typeparam name="TState">The type of the state value passed to <paramref name="mapper"/>.</typeparam>
    /// <typeparam name="T">The source value type.</typeparam>
    /// <typeparam name="TNext">The projected value type.</typeparam>
    /// <param name="maybeTask">The task producing the source <see cref="Maybe{T}"/>.</param>
    /// <param name="state">The state value forwarded to <paramref name="mapper"/> to avoid closure allocations.</param>
    /// <param name="mapper">The transformation function applied when the awaited instance has a value.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A <see cref="Task{TResult}"/> representing the asynchronous operation. The task result contains the mapped <see cref="Maybe{TNext}"/> or <see cref="Maybe{TNext}.None"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="maybeTask"/> or <paramref name="mapper"/> is <see langword="null"/>.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static async Task<Maybe<TNext>> Map<TState, T, TNext>(
        this Task<Maybe<T>> maybeTask,
        TState state,
        Func<TState, T, TNext> mapper,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(maybeTask);
        ArgumentNullException.ThrowIfNull(mapper);
        ThrowIfCancellationRequestedObserving(maybeTask, cancellationToken);

        var maybe = await maybeTask.ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();
        return maybe.Map(state, mapper);
    }

    /// <summary>
    /// Binds the value of a <c>Task&lt;Maybe&lt;T&gt;&gt;</c> using <paramref name="bind"/>.
    /// </summary>
    /// <typeparam name="T">The source value type.</typeparam>
    /// <typeparam name="TNext">The value type of the bound <see cref="Maybe{TNext}"/>.</typeparam>
    /// <param name="maybeTask">The task producing the source <see cref="Maybe{T}"/>.</param>
    /// <param name="bind">The asynchronous binding function invoked when the awaited instance has a value.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A <see cref="Task{TResult}"/> representing the asynchronous operation. The task result contains the bound <see cref="Maybe{TNext}"/> or <see cref="Maybe{TNext}.None"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="maybeTask"/> or <paramref name="bind"/> is <see langword="null"/>, or <paramref name="bind"/> returns a <see langword="null"/> task.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static async Task<Maybe<TNext>> Bind<T, TNext>(
        this Task<Maybe<T>> maybeTask,
        Func<T, Task<Maybe<TNext>>> bind,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(maybeTask);
        ArgumentNullException.ThrowIfNull(bind);
        ThrowIfCancellationRequestedObserving(maybeTask, cancellationToken);

        var maybe = await maybeTask.ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();
        if (maybe.HasNoValue)
            return Maybe<TNext>.None;

        var boundTask = bind(maybe.Value);
        ArgumentNullException.ThrowIfNull(boundTask);
        ThrowIfCancellationRequestedObserving(boundTask, cancellationToken);
        var next = await boundTask.ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();
        return next;
    }

    /// <summary>
    /// Converts a <c>Task&lt;Maybe&lt;T&gt;&gt;</c> to <c>Task&lt;Result&lt;T&gt;&gt;</c>.
    /// </summary>
    /// <typeparam name="T">The underlying value type.</typeparam>
    /// <param name="maybeTask">The task producing the source <see cref="Maybe{T}"/>.</param>
    /// <param name="notFoundError">The error returned when the awaited <see cref="Maybe{T}"/> has no value.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A <see cref="Task{TResult}"/> representing the asynchronous operation. The task result contains a successful <see cref="Result{T}"/> or a failed result wrapping <paramref name="notFoundError"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="maybeTask"/> or <paramref name="notFoundError"/> is <see langword="null"/>.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static async Task<Result<T>> ToResult<T>(
        this Task<Maybe<T>> maybeTask,
        Error notFoundError,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(maybeTask);
        ArgumentNullException.ThrowIfNull(notFoundError);
        ThrowIfCancellationRequestedObserving(maybeTask, cancellationToken);

        var maybe = await maybeTask.ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();
        return maybe.ToResult(notFoundError);
    }

    /// <summary>
    /// Projects the value of a <c>ValueTask&lt;Maybe&lt;T&gt;&gt;</c> using <paramref name="mapper"/>.
    /// </summary>
    /// <typeparam name="T">The source value type.</typeparam>
    /// <typeparam name="TNext">The projected value type.</typeparam>
    /// <param name="maybeTask">The value task producing the source <see cref="Maybe{T}"/>.</param>
    /// <param name="mapper">The transformation function applied when the awaited instance has a value.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the mapped <see cref="Maybe{TNext}"/> or <see cref="Maybe{TNext}.None"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="mapper"/> is <see langword="null"/>.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<Maybe<TNext>> Map<T, TNext>(
        this ValueTask<Maybe<T>> maybeTask,
        Func<T, TNext> mapper,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(mapper);
        if (maybeTask.IsCompletedSuccessfully)
        {
            var maybe = maybeTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            return new ValueTask<Maybe<TNext>>(maybe.Map(mapper));
        }

        return MapCore(maybeTask, mapper, cancellationToken);
        static async ValueTask<Maybe<TNext>> MapCore(ValueTask<Maybe<T>> t, Func<T, TNext> m, CancellationToken ct)
        {
            var maybe = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return maybe.Map(m);
        }
    }

    /// <summary>
    /// Converts a <c>ValueTask&lt;Maybe&lt;T&gt;&gt;</c> to <c>ValueTask&lt;Result&lt;T&gt;&gt;</c>.
    /// </summary>
    /// <typeparam name="T">The underlying value type.</typeparam>
    /// <param name="maybeTask">The value task producing the source <see cref="Maybe{T}"/>.</param>
    /// <param name="notFoundError">The error returned when the awaited <see cref="Maybe{T}"/> has no value.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains a successful <see cref="Result{T}"/> or a failed result wrapping <paramref name="notFoundError"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="notFoundError"/> is <see langword="null"/>.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<Result<T>> ToResult<T>(
        this ValueTask<Maybe<T>> maybeTask,
        Error notFoundError,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(notFoundError);
        if (maybeTask.IsCompletedSuccessfully)
        {
            var maybe = maybeTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            return new ValueTask<Result<T>>(maybe.ToResult(notFoundError));
        }

        return ToResultCore(maybeTask, notFoundError, cancellationToken);
        static async ValueTask<Result<T>> ToResultCore(ValueTask<Maybe<T>> t, Error err, CancellationToken ct)
        {
            var maybe = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return maybe.ToResult(err);
        }
    }
}
