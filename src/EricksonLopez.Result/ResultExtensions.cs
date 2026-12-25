// Copyright © Erickson Lopez. MIT License.
using System;
using System.Threading;
using System.Threading.Tasks;

namespace EricksonLopez.Result;

/// <summary>
/// Async extension methods for composing <see cref="Result"/> and <see cref="Result{T}"/>
/// pipelines over <see cref="Task"/> and <see cref="ValueTask"/>.
/// </summary>
public static class ResultExtensions
{
    private static void ThrowIfCancellationRequestedObserving(Task task, CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            ObserveFaultedTask(task);
            cancellationToken.ThrowIfCancellationRequested();
        }
    }

    internal static void ObserveFaultedTask(Task task)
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
                TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously,
                TaskScheduler.Default);
        }
    }
    //  Task<Result<T>> extensions

    /// <summary>
    /// Transforms the value of the asynchronous result using the specified mapping function on success.
    /// </summary>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <typeparam name="TNext">The type of the transformed value.</typeparam>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="mapper">The mapping function applied to the success value.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains a <see cref="Result{TNext}"/> with the mapped value on success, or the original failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> or <paramref name="mapper"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task<Result<TNext>> Map<T, TNext>(
        this Task<Result<T>> resultTask, Func<T, TNext> mapper, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(mapper);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(resultTask.Result.Map(mapper));
        }
        return MapCore(resultTask, mapper, cancellationToken);
        static async Task<Result<TNext>> MapCore(Task<Result<T>> t, Func<T, TNext> m, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return result.Map(m);
        }
    }

    /// <summary>
    /// Transforms the value of the asynchronous result using the specified mapping function on success.
    /// </summary>
    /// <typeparam name="TState">The type of the state data forwarded to the delegate.</typeparam>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <typeparam name="TNext">The type of the transformed value.</typeparam>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="state">The state data forwarded to the delegate to avoid closure allocations.</param>
    /// <param name="mapper">The mapping function applied to the state and success value.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains a <see cref="Result{TNext}"/> with the mapped value on success, or the original failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> or <paramref name="mapper"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task<Result<TNext>> Map<TState, T, TNext>(
        this Task<Result<T>> resultTask, TState state, Func<TState, T, TNext> mapper, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(mapper);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(resultTask.Result.Map(state, mapper));
        }
        return MapStateCore(resultTask, state, mapper, cancellationToken);
        static async Task<Result<TNext>> MapStateCore(Task<Result<T>> t, TState s, Func<TState, T, TNext> m, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return result.Map(s, m);
        }
    }

    /// <summary>
    /// Transforms the value of the asynchronous result using the specified mapping function on success.
    /// </summary>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <typeparam name="TNext">The type of the transformed value.</typeparam>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="mapper">The mapping function applied to the success value.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains a <see cref="Result{TNext}"/> with the mapped value on success, or the original failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> or <paramref name="mapper"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task<Result<TNext>> Map<T, TNext>(
        this Task<Result<T>> resultTask, Func<T, Task<TNext>> mapper, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(mapper);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var r = resultTask.Result;
            r.EnsureInitialized();
            if (r.IsFailure) return Task.FromResult(Result.Failure<TNext>(r.Error));
            return MapAsyncCore(mapper(r.Value), cancellationToken);
        }
        return MapFullAsync(resultTask, mapper, cancellationToken);
        static async Task<Result<TNext>> MapAsyncCore(Task<TNext> mapTask, CancellationToken ct)
        {
            return Result.Success(await mapTask.ConfigureAwait(false));
        }
        static async Task<Result<TNext>> MapFullAsync(Task<Result<T>> t, Func<T, Task<TNext>> m, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            result.EnsureInitialized();
            ct.ThrowIfCancellationRequested();
            if (result.IsFailure) return Result.Failure<TNext>(result.Error);
            var next = await m(result.Value).ConfigureAwait(false);
            return Result.Success(next);
        }
    }

    /// <summary>
    /// Maps the success value of a <see cref="Task{TResult}"/> wrapping a <see cref="Result{T}"/> using an async mapper with captured <typeparamref name="TState"/> to avoid closure allocations.
    /// </summary>
    /// <typeparam name="TState">The type of the state data forwarded to the delegate.</typeparam>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <typeparam name="TNext">The type of the transformed value.</typeparam>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="state">The state data forwarded to the delegate to avoid closure allocations.</param>
    /// <param name="mapper">The mapping function applied to the state and success value.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains a <see cref="Result{TNext}"/> with the mapped value on success, or the original failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> or <paramref name="mapper"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task<Result<TNext>> Map<TState, T, TNext>(
        this Task<Result<T>> resultTask, TState state, Func<TState, T, Task<TNext>> mapper, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(mapper);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var r = resultTask.Result;
            r.EnsureInitialized();
            if (r.IsFailure) return Task.FromResult(Result.Failure<TNext>(r.Error));
            return MapStateAsyncCore(state, r.Value, mapper, cancellationToken);
        }
        return MapStateFullAsync(resultTask, state, mapper, cancellationToken);
        static async Task<Result<TNext>> MapStateAsyncCore(TState s, T value, Func<TState, T, Task<TNext>> m, CancellationToken ct)
        {
            return Result.Success(await m(s, value).ConfigureAwait(false));
        }
        static async Task<Result<TNext>> MapStateFullAsync(Task<Result<T>> t, TState s, Func<TState, T, Task<TNext>> m, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            result.EnsureInitialized();
            ct.ThrowIfCancellationRequested();
            if (result.IsFailure) return Result.Failure<TNext>(result.Error);
            return Result.Success(await m(s, result.Value).ConfigureAwait(false));
        }
    }

    /// <summary>Chains an operation returning a new result on success, short-circuiting on failure.</summary>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <typeparam name="TNext">The type of the transformed value.</typeparam>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="bind">The binding function applied to produce the next result.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains the bound <see cref="Result{TNext}"/> on success, or the original failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> or <paramref name="bind"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result or the result returned by the callback is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task<Result<TNext>> Bind<T, TNext>(
        this Task<Result<T>> resultTask, Func<T, Result<TNext>> bind, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(bind);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(resultTask.Result.Bind(bind));
        }
        return BindCore(resultTask, bind, cancellationToken);
        static async Task<Result<TNext>> BindCore(Task<Result<T>> t, Func<T, Result<TNext>> b, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return result.Bind(b);
        }
    }

    /// <summary>Chains an operation returning a new result on success, short-circuiting on failure.</summary>
    /// <typeparam name="TState">The type of the state data forwarded to the delegate.</typeparam>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <typeparam name="TNext">The type of the transformed value.</typeparam>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="state">The state data forwarded to the delegate to avoid closure allocations.</param>
    /// <param name="bind">The binding function applied to the state and result to produce the next result.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains the bound <see cref="Result{TNext}"/> on success, or the original failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> or <paramref name="bind"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result or the result returned by the callback is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task<Result<TNext>> Bind<TState, T, TNext>(
        this Task<Result<T>> resultTask, TState state, Func<TState, T, Result<TNext>> bind, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(bind);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(resultTask.Result.Bind(state, bind));
        }
        return BindStateCore(resultTask, state, bind, cancellationToken);
        static async Task<Result<TNext>> BindStateCore(Task<Result<T>> t, TState s, Func<TState, T, Result<TNext>> b, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return result.Bind(s, b);
        }
    }

    /// <summary>Chains an operation returning a new result on success, short-circuiting on failure.</summary>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <typeparam name="TNext">The type of the transformed value.</typeparam>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="bind">The binding function applied to produce the next result.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains the bound <see cref="Result{TNext}"/> on success, or the original failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> or <paramref name="bind"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task<Result<TNext>> Bind<T, TNext>(
        this Task<Result<T>> resultTask, Func<T, Task<Result<TNext>>> bind, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(bind);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var r = resultTask.Result;
            r.EnsureInitialized();
            if (r.IsFailure) return Task.FromResult(Result.Failure<TNext>(r.Error));
            return bind(r.Value);
        }
        return BindAsyncCore(resultTask, bind, cancellationToken);
        static async Task<Result<TNext>> BindAsyncCore(Task<Result<T>> t, Func<T, Task<Result<TNext>>> b, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            result.EnsureInitialized();
            ct.ThrowIfCancellationRequested();
            if (result.IsFailure) return Result.Failure<TNext>(result.Error);
            return await b(result.Value).ConfigureAwait(false);
        }
    }

    /// <summary>Chains an operation returning a new result on success, short-circuiting on failure.</summary>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="bind">The binding function applied to produce the next result.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains the result of the binding operation.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> or <paramref name="bind"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task<Result> Bind<T>(
        this Task<Result<T>> resultTask, Func<T, Task<Result>> bind, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(bind);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var r = resultTask.Result;
            r.EnsureInitialized();
            if (r.IsFailure) return Task.FromResult(Result.Failure(r.Error));
            return bind(r.Value);
        }
        return BindAsyncCore(resultTask, bind, cancellationToken);
        static async Task<Result> BindAsyncCore(Task<Result<T>> t, Func<T, Task<Result>> b, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            result.EnsureInitialized();
            ct.ThrowIfCancellationRequested();
            if (result.IsFailure) return Result.Failure(result.Error);
            return await b(result.Value).ConfigureAwait(false);
        }
    }

    /// <summary>Chains an operation returning a new result on success, short-circuiting on failure.</summary>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="bind">The binding function applied to produce the next result.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains the result of the binding operation.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> or <paramref name="bind"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result or the result returned by the callback is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task<Result> Bind<T>(
        this Task<Result<T>> resultTask, Func<T, Result> bind, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(bind);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(resultTask.Result.Bind(bind));
        }
        return BindSyncCore(resultTask, bind, cancellationToken);
        static async Task<Result> BindSyncCore(Task<Result<T>> t, Func<T, Result> b, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return result.Bind(b);
        }
    }

    /// <summary>Chains an operation returning a new result on success, short-circuiting on failure.</summary>
    /// <typeparam name="TState">The type of the state data forwarded to the delegate.</typeparam>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="state">The state data forwarded to the delegate to avoid closure allocations.</param>
    /// <param name="bind">The binding function applied to the state and result to produce the next result.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains the result of the binding operation.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> or <paramref name="bind"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result or the result returned by the callback is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task<Result> Bind<TState, T>(
        this Task<Result<T>> resultTask, TState state, Func<TState, T, Result> bind, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(bind);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(resultTask.Result.Bind(state, bind));
        }
        return BindStateSyncCore(resultTask, state, bind, cancellationToken);
        static async Task<Result> BindStateSyncCore(Task<Result<T>> t, TState s, Func<TState, T, Result> b, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return result.Bind(s, b);
        }
    }

    /// <summary>
    /// Matches the asynchronous result, executing the appropriate projection function based on the outcome.
    /// </summary>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <typeparam name="TOut">The type of the value produced by the projection.</typeparam>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="onSuccess">The function invoked when the result is successful.</param>
    /// <param name="onFailure">The function invoked when the result is a failure.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains the value produced by the invoked branch.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/>, <paramref name="onSuccess"/>, or <paramref name="onFailure"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    public static Task<TOut> Match<T, TOut>(
        this Task<Result<T>> resultTask,
        Func<T, TOut> onSuccess, Func<Error, TOut> onFailure)
        => Match(resultTask, onSuccess, onFailure, CancellationToken.None);

    /// <summary>
    /// Matches the asynchronous result, executing the appropriate projection function based on the outcome.
    /// </summary>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <typeparam name="TOut">The type of the value produced by the projection.</typeparam>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="onSuccess">The function invoked when the result is successful.</param>
    /// <param name="onFailure">The function invoked when the result is a failure.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains the value produced by the invoked branch.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/>, <paramref name="onSuccess"/>, or <paramref name="onFailure"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task<TOut> Match<T, TOut>(
        this Task<Result<T>> resultTask,
        Func<T, TOut> onSuccess, Func<Error, TOut> onFailure, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(onSuccess);
        ArgumentNullException.ThrowIfNull(onFailure);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(resultTask.Result.Match(onSuccess, onFailure));
        }
        return MatchCore(resultTask, onSuccess, onFailure, cancellationToken);
        static async Task<TOut> MatchCore(Task<Result<T>> t, Func<T, TOut> s, Func<Error, TOut> f, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return result.Match(s, f);
        }
    }

    /// <summary>
    /// Matches the asynchronous result, executing the appropriate projection function based on the outcome.
    /// </summary>
    /// <typeparam name="TState">The type of the state data forwarded to the delegate.</typeparam>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <typeparam name="TOut">The type of the value produced by the projection.</typeparam>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="state">The state data forwarded to the delegate to avoid closure allocations.</param>
    /// <param name="onSuccess">The function invoked with the state and success value when the result is successful.</param>
    /// <param name="onFailure">The function invoked with the state and error when the result is a failure.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains the value produced by the invoked branch.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/>, <paramref name="onSuccess"/>, or <paramref name="onFailure"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    public static Task<TOut> Match<TState, T, TOut>(
        this Task<Result<T>> resultTask, TState state,
        Func<TState, T, TOut> onSuccess, Func<TState, Error, TOut> onFailure)
        => Match(resultTask, state, onSuccess, onFailure, CancellationToken.None);

    /// <summary>
    /// Matches the asynchronous result, executing the appropriate projection function based on the outcome.
    /// </summary>
    /// <typeparam name="TState">The type of the state data forwarded to the delegate.</typeparam>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <typeparam name="TOut">The type of the value produced by the projection.</typeparam>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="state">The state data forwarded to the delegate to avoid closure allocations.</param>
    /// <param name="onSuccess">The function invoked with the state and success value when the result is successful.</param>
    /// <param name="onFailure">The function invoked with the state and error when the result is a failure.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains the value produced by the invoked branch.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/>, <paramref name="onSuccess"/>, or <paramref name="onFailure"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task<TOut> Match<TState, T, TOut>(
        this Task<Result<T>> resultTask, TState state,
        Func<TState, T, TOut> onSuccess, Func<TState, Error, TOut> onFailure, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(onSuccess);
        ArgumentNullException.ThrowIfNull(onFailure);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(resultTask.Result.Match(state, onSuccess, onFailure));
        }
        return MatchCore(resultTask, state, onSuccess, onFailure, cancellationToken);
        static async Task<TOut> MatchCore(Task<Result<T>> t, TState st, Func<TState, T, TOut> s, Func<TState, Error, TOut> f, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return result.Match(st, s, f);
        }
    }

    /// <summary>Executes an action based on whether the asynchronous result succeeded or failed.</summary>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="onSuccess">The action executed when the result is successful.</param>
    /// <param name="onFailure">The action executed when the result is a failure.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/>, <paramref name="onSuccess"/>, or <paramref name="onFailure"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task Execute<T>(
        this Task<Result<T>> resultTask,
        Action<T> onSuccess, Action<Error> onFailure, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(onSuccess);
        ArgumentNullException.ThrowIfNull(onFailure);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            resultTask.Result.Execute(onSuccess, onFailure);
            return Task.CompletedTask;
        }
        return ExecuteCore(resultTask, onSuccess, onFailure, cancellationToken);
        static async Task ExecuteCore(Task<Result<T>> t, Action<T> s, Action<Error> f, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            result.Execute(s, f);
        }
    }

    /// <summary>Executes an action based on whether the asynchronous result succeeded or failed.</summary>
    /// <typeparam name="TState">The type of the state data forwarded to the delegate.</typeparam>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="state">The state data forwarded to the delegate to avoid closure allocations.</param>
    /// <param name="onSuccess">The action executed with the state and success value when the result is successful.</param>
    /// <param name="onFailure">The action executed with the state and error when the result is a failure.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/>, <paramref name="onSuccess"/>, or <paramref name="onFailure"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task Execute<TState, T>(
        this Task<Result<T>> resultTask, TState state,
        Action<TState, T> onSuccess, Action<TState, Error> onFailure, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(onSuccess);
        ArgumentNullException.ThrowIfNull(onFailure);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            resultTask.Result.Execute(state, onSuccess, onFailure);
            return Task.CompletedTask;
        }
        return ExecuteCore(resultTask, state, onSuccess, onFailure, cancellationToken);
        static async Task ExecuteCore(Task<Result<T>> t, TState st, Action<TState, T> s, Action<TState, Error> f, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            result.Execute(st, s, f);
        }
    }

    /// <summary>Executes a side-effect action if the asynchronous result is in a success state.</summary>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="action">The side-effect action to execute if the result is successful.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains the original result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> or <paramref name="action"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task<Result<T>> TapOnSuccess<T>(
        this Task<Result<T>> resultTask, Action<T> action, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(action);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(resultTask.Result.TapOnSuccess(action));
        }
        return TapCore(resultTask, action, cancellationToken);
        static async Task<Result<T>> TapCore(Task<Result<T>> t, Action<T> a, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return result.TapOnSuccess(a);
        }
    }

    /// <summary>Executes a side-effect action if the asynchronous result is in a success state.</summary>
    /// <typeparam name="TState">The type of the state data forwarded to the delegate.</typeparam>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="state">The state data forwarded to the delegate to avoid closure allocations.</param>
    /// <param name="action">The side-effect action to execute if the result is successful.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains the original result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> or <paramref name="action"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task<Result<T>> TapOnSuccess<TState, T>(
        this Task<Result<T>> resultTask, TState state, Action<TState, T> action, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(action);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(resultTask.Result.TapOnSuccess(state, action));
        }
        return TapCore(resultTask, state, action, cancellationToken);
        static async Task<Result<T>> TapCore(Task<Result<T>> t, TState s, Action<TState, T> a, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return result.TapOnSuccess(s, a);
        }
    }

    /// <summary>Executes a side-effect action if the asynchronous result is in a success state.</summary>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="action">The side-effect action to execute if the result is successful.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains the original result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> or <paramref name="action"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task<Result<T>> TapOnSuccess<T>(
        this Task<Result<T>> resultTask, Func<T, Task> action, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(action);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var r = resultTask.Result;
            r.EnsureInitialized();
            if (r.IsFailure) return Task.FromResult(r);
            return TapAsyncCore(r, action(r.Value), cancellationToken);
        }
        return TapFullAsync(resultTask, action, cancellationToken);
        static async Task<Result<T>> TapAsyncCore(Result<T> r, Task actionTask, CancellationToken ct)
        {
            await actionTask.ConfigureAwait(false);
            return r;
        }
        static async Task<Result<T>> TapFullAsync(Task<Result<T>> t, Func<T, Task> a, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            result.EnsureInitialized();
            ct.ThrowIfCancellationRequested();
            if (result.IsSuccess) await a(result.Value).ConfigureAwait(false);
            return result;
        }
    }

    /// <summary>Executes a side-effect action if the asynchronous result is in a failure state.</summary>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="action">The side-effect action to execute if the result is a failure.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains the original result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> or <paramref name="action"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task<Result<T>> TapOnFailure<T>(
        this Task<Result<T>> resultTask, Action<Error> action, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(action);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(resultTask.Result.TapOnFailure(action));
        }
        return TapOnFailureCore(resultTask, action, cancellationToken);
        static async Task<Result<T>> TapOnFailureCore(Task<Result<T>> t, Action<Error> a, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return result.TapOnFailure(a);
        }
    }

    /// <summary>Executes a side-effect action if the asynchronous result is in a failure state.</summary>
    /// <typeparam name="TState">The type of the state data forwarded to the delegate.</typeparam>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="state">The state data forwarded to the delegate to avoid closure allocations.</param>
    /// <param name="action">The side-effect action to execute if the result is a failure.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains the original result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> or <paramref name="action"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task<Result<T>> TapOnFailure<TState, T>(
        this Task<Result<T>> resultTask, TState state, Action<TState, Error> action, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(action);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(resultTask.Result.TapOnFailure(state, action));
        }
        return TapOnFailureCore(resultTask, state, action, cancellationToken);
        static async Task<Result<T>> TapOnFailureCore(Task<Result<T>> t, TState s, Action<TState, Error> a, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return result.TapOnFailure(s, a);
        }
    }

    /// <summary>Executes a side-effect action if the asynchronous result is in a failure state.</summary>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="action">The side-effect action to execute if the result is a failure.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains the original result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> or <paramref name="action"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task<Result<T>> TapOnFailure<T>(
        this Task<Result<T>> resultTask, Func<Error, Task> action, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(action);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var r = resultTask.Result;
            r.EnsureInitialized();
            return r.IsSuccess ? Task.FromResult(r) : TapOnFailureAsyncCore(r, action(r.Error), cancellationToken);
        }
        return TapOnFailureFullAsync(resultTask, action, cancellationToken);
        static async Task<Result<T>> TapOnFailureAsyncCore(Result<T> r, Task actionTask, CancellationToken ct)
        {
            await actionTask.ConfigureAwait(false);
            return r;
        }
        static async Task<Result<T>> TapOnFailureFullAsync(Task<Result<T>> t, Func<Error, Task> a, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            result.EnsureInitialized();
            ct.ThrowIfCancellationRequested();
            if (result.IsFailure) await a(result.Error).ConfigureAwait(false);
            return result;
        }
    }

    /// <summary>
    /// Asserts a predicate against the asynchronous result, converting to a failure if the predicate evaluates to <see langword="false"/>.
    /// </summary>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="predicate">The condition to assert against the success value.</param>
    /// <param name="error">The error to return if the predicate evaluates to <see langword="false"/>.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains the original result if the predicate is satisfied, or a failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/>, <paramref name="predicate"/>, or <paramref name="error"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task<Result<T>> Ensure<T>(
        this Task<Result<T>> resultTask, Func<T, bool> predicate, Error error, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(predicate);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(resultTask.Result.Ensure(predicate, error));
        }
        return EnsureCore(resultTask, predicate, error, cancellationToken);
        static async Task<Result<T>> EnsureCore(Task<Result<T>> t, Func<T, bool> p, Error e, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return result.Ensure(p, e);
        }
    }

    /// <summary>
    /// Asserts a predicate against the asynchronous result, converting to a failure if the predicate evaluates to <see langword="false"/>.
    /// </summary>
    /// <typeparam name="TState">The type of the state data forwarded to the delegate.</typeparam>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="state">The state data forwarded to the delegate to avoid closure allocations.</param>
    /// <param name="predicate">The condition to assert against the state and success value.</param>
    /// <param name="error">The error to return if the predicate evaluates to <see langword="false"/>.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains the original result if the predicate is satisfied, or a failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/>, <paramref name="predicate"/>, or <paramref name="error"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task<Result<T>> Ensure<TState, T>(
        this Task<Result<T>> resultTask, TState state, Func<TState, T, bool> predicate, Error error, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(predicate);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(resultTask.Result.Ensure(state, predicate, error));
        }
        return EnsureCore(resultTask, state, predicate, error, cancellationToken);
        static async Task<Result<T>> EnsureCore(Task<Result<T>> t, TState s, Func<TState, T, bool> p, Error e, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return result.Ensure(s, p, e);
        }
    }

    /// <summary>
    /// Asserts a predicate against the asynchronous result, converting to a failure if the predicate evaluates to <see langword="false"/>.
    /// </summary>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="predicate">The condition to assert against the success value.</param>
    /// <param name="error">The error to return if the predicate evaluates to <see langword="false"/>.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains the original result if the predicate is satisfied, or a failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/>, <paramref name="predicate"/>, or <paramref name="error"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task<Result<T>> Ensure<T>(
        this Task<Result<T>> resultTask, Func<T, Task<bool>> predicate, Error error, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(predicate);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var r = resultTask.Result;
            r.EnsureInitialized();
            if (r.IsFailure) return Task.FromResult(r);
            return EnsureAsyncCore(r, predicate(r.Value), error, cancellationToken);
        }
        return EnsureFullAsync(resultTask, predicate, error, cancellationToken);
        static async Task<Result<T>> EnsureAsyncCore(Result<T> r, Task<bool> predicateTask, Error err, CancellationToken ct)
        {
            return await predicateTask.ConfigureAwait(false) ? r : Result.Failure<T>(err);
        }
        static async Task<Result<T>> EnsureFullAsync(Task<Result<T>> t, Func<T, Task<bool>> p, Error err, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            result.EnsureInitialized();
            ct.ThrowIfCancellationRequested();
            if (result.IsFailure) return result;
            return await p(result.Value).ConfigureAwait(false)
                ? result
                : Result.Failure<T>(err);
        }
    }

    /// <summary>
    /// Applies an async predicate with captured <typeparamref name="TState"/> to the success value of a <see cref="Task{TResult}"/> wrapping a <see cref="Result{T}"/>, avoiding closure allocations.
    /// </summary>
    /// <typeparam name="TState">The type of the state data forwarded to the delegate.</typeparam>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="state">The state data forwarded to the delegate to avoid closure allocations.</param>
    /// <param name="predicate">The condition to assert against the state and success value.</param>
    /// <param name="error">The error to return if the predicate evaluates to <see langword="false"/>.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains the original result if the predicate is satisfied, or a failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/>, <paramref name="predicate"/>, or <paramref name="error"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task<Result<T>> Ensure<TState, T>(
        this Task<Result<T>> resultTask, TState state, Func<TState, T, Task<bool>> predicate, Error error, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(predicate);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var r = resultTask.Result;
            r.EnsureInitialized();
            if (r.IsFailure) return Task.FromResult(r);
            return EnsureStateAsyncCore(state, r, predicate, error, cancellationToken);
        }
        return EnsureStateFullAsync(resultTask, state, predicate, error, cancellationToken);
        static async Task<Result<T>> EnsureStateAsyncCore(TState s, Result<T> r, Func<TState, T, Task<bool>> p, Error err, CancellationToken ct)
        {
            return await p(s, r.Value).ConfigureAwait(false) ? r : Result.Failure<T>(err);
        }
        static async Task<Result<T>> EnsureStateFullAsync(Task<Result<T>> t, TState s, Func<TState, T, Task<bool>> p, Error err, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            result.EnsureInitialized();
            ct.ThrowIfCancellationRequested();
            if (result.IsFailure) return result;
            return await p(s, result.Value).ConfigureAwait(false)
                ? result
                : Result.Failure<T>(err);
        }
    }

    /// <summary>
    /// Intercepts a failure in the asynchronous result and returns an alternative fallback value or computation.
    /// </summary>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="recovery">The recovery function producing a fallback from the error.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains the original result on success, or the recovered result on failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> or <paramref name="recovery"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result or the result returned by the callback is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task<Result<T>> Recover<T>(
        this Task<Result<T>> resultTask, Func<Error, Result<T>> recovery, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(recovery);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(resultTask.Result.Recover(recovery));
        }
        return RecoverCore(resultTask, recovery, cancellationToken);
        static async Task<Result<T>> RecoverCore(Task<Result<T>> t, Func<Error, Result<T>> r, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return result.Recover(r);
        }
    }

    /// <summary>
    /// Intercepts a failure in the asynchronous result and returns an alternative fallback value or computation.
    /// </summary>
    /// <typeparam name="TState">The type of the state data forwarded to the delegate.</typeparam>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="state">The state data forwarded to the delegate to avoid closure allocations.</param>
    /// <param name="recovery">The recovery function producing a fallback from the state and error.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains the original result on success, or the recovered result on failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> or <paramref name="recovery"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result or the result returned by the callback is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task<Result<T>> Recover<TState, T>(
        this Task<Result<T>> resultTask, TState state, Func<TState, Error, Result<T>> recovery, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(recovery);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(resultTask.Result.Recover(state, recovery));
        }
        return RecoverCore(resultTask, state, recovery, cancellationToken);
        static async Task<Result<T>> RecoverCore(Task<Result<T>> t, TState s, Func<TState, Error, Result<T>> r, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return result.Recover(s, r);
        }
    }

    /// <summary>
    /// Intercepts a failure in the asynchronous result and returns an alternative fallback value or computation.
    /// </summary>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="recovery">The recovery function producing a fallback from the error.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains the original result on success, or the recovered result on failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> or <paramref name="recovery"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task<Result<T>> Recover<T>(
        this Task<Result<T>> resultTask, Func<Error, Task<Result<T>>> recovery, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(recovery);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var r = resultTask.Result;
            r.EnsureInitialized();
            if (r.IsSuccess) return Task.FromResult(r);
            return recovery(r.Error);
        }
        return RecoverAsyncCore(resultTask, recovery, cancellationToken);
        static async Task<Result<T>> RecoverAsyncCore(Task<Result<T>> t, Func<Error, Task<Result<T>>> r, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            result.EnsureInitialized();
            ct.ThrowIfCancellationRequested();
            if (result.IsSuccess) return result;
            return await r(result.Error).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Attempts to recover from a failure using an async recovery function with captured <typeparamref name="TState"/>, avoiding closure allocations.
    /// </summary>
    /// <typeparam name="TState">The type of the state data forwarded to the delegate.</typeparam>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="state">The state data forwarded to the delegate to avoid closure allocations.</param>
    /// <param name="recovery">The recovery function producing a fallback from the state and error.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains the original result on success, or the recovered result on failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> or <paramref name="recovery"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task<Result<T>> Recover<TState, T>(
        this Task<Result<T>> resultTask, TState state, Func<TState, Error, Task<Result<T>>> recovery, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(recovery);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var r = resultTask.Result;
            r.EnsureInitialized();
            if (r.IsSuccess) return Task.FromResult(r);
            return recovery(state, r.Error);
        }
        return RecoverStateAsyncCore(resultTask, state, recovery, cancellationToken);
        static async Task<Result<T>> RecoverStateAsyncCore(Task<Result<T>> t, TState s, Func<TState, Error, Task<Result<T>>> r, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            result.EnsureInitialized();
            ct.ThrowIfCancellationRequested();
            if (result.IsSuccess) return result;
            return await r(s, result.Error).ConfigureAwait(false);
        }
    }

    /// <summary>Transforms the inner error of the asynchronous result if in a failure state.</summary>
    /// <typeparam name="T">The type of the success value.</typeparam>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="mapper">The mapping function applied to the error on failure.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains the original result on success, or a failure with the transformed error.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> or <paramref name="mapper"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task<Result<T>> MapError<T>(
        this Task<Result<T>> resultTask, Func<Error, Error> mapper, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(mapper);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(resultTask.Result.MapError(mapper));
        }
        return MapErrorCore(resultTask, mapper, cancellationToken);
        static async Task<Result<T>> MapErrorCore(Task<Result<T>> t, Func<Error, Error> m, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return result.MapError(m);
        }
    }

    /// <summary>Transforms the inner error of the asynchronous result if in a failure state.</summary>
    /// <typeparam name="TState">The type of the state data forwarded to the delegate.</typeparam>
    /// <typeparam name="T">The type of the success value.</typeparam>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="state">The state data forwarded to the delegate to avoid closure allocations.</param>
    /// <param name="mapper">The mapping function applied to the state and error on failure.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains the original result on success, or a failure with the transformed error.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> or <paramref name="mapper"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task<Result<T>> MapError<TState, T>(
        this Task<Result<T>> resultTask, TState state, Func<TState, Error, Error> mapper, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(mapper);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(resultTask.Result.MapError(state, mapper));
        }
        return MapErrorCore(resultTask, state, mapper, cancellationToken);
        static async Task<Result<T>> MapErrorCore(Task<Result<T>> t, TState s, Func<TState, Error, Error> m, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return result.MapError(s, m);
        }
    }

    /// <summary>
    /// Executes an inspection action on the asynchronous result regardless of its success or failure state.
    /// </summary>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="action">The side-effect action to execute with the evaluated result.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains the original result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> or <paramref name="action"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task<Result<T>> Inspect<T>(
        this Task<Result<T>> resultTask, Action<Result<T>> action, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(action);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(resultTask.Result.Inspect(action));
        }
        return InspectCore(resultTask, action, cancellationToken);
        static async Task<Result<T>> InspectCore(Task<Result<T>> t, Action<Result<T>> a, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return result.Inspect(a);
        }
    }

    /// <summary>
    /// Executes an inspection action on the asynchronous result regardless of its success or failure state.
    /// </summary>
    /// <typeparam name="TState">The type of the state data forwarded to the delegate.</typeparam>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="state">The state data forwarded to the delegate to avoid closure allocations.</param>
    /// <param name="action">The side-effect action to execute with the evaluated result.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains the original result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> or <paramref name="action"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task<Result<T>> Inspect<TState, T>(
        this Task<Result<T>> resultTask, TState state, Action<TState, Result<T>> action, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(action);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(resultTask.Result.Inspect(state, action));
        }
        return InspectCore(resultTask, state, action, cancellationToken);
        static async Task<Result<T>> InspectCore(Task<Result<T>> t, TState s, Action<TState, Result<T>> a, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return result.Inspect(s, a);
        }
    }


    //  Task<Result> (non-generic) extensions

    /// <summary>Chains an operation returning a new result on success, short-circuiting on failure.</summary>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="bind">The binding function applied to produce the next result.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains the result of the binding operation.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> or <paramref name="bind"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result or the result returned by the callback is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task<Result> Bind(
        this Task<Result> resultTask, Func<Result> bind, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(bind);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(resultTask.Result.Bind(bind));
        }
        return BindCore(resultTask, bind, cancellationToken);
        static async Task<Result> BindCore(Task<Result> t, Func<Result> b, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return result.Bind(b);
        }
    }

    /// <summary>Chains an operation returning a new result on success, short-circuiting on failure.</summary>
    /// <typeparam name="TState">The type of the state data forwarded to the delegate.</typeparam>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="state">The state data forwarded to the delegate to avoid closure allocations.</param>
    /// <param name="bind">The binding function applied to the state and result to produce the next result.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains the result of the binding operation.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> or <paramref name="bind"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result or the result returned by the callback is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task<Result> Bind<TState>(
        this Task<Result> resultTask, TState state, Func<TState, Result> bind, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(bind);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(resultTask.Result.Bind(state, bind));
        }
        return BindCore(resultTask, state, bind, cancellationToken);
        static async Task<Result> BindCore(Task<Result> t, TState s, Func<TState, Result> b, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return result.Bind(s, b);
        }
    }

    /// <summary>Chains an operation returning a new result on success, short-circuiting on failure.</summary>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="bind">The binding function applied to produce the next result.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains the result of the binding operation.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> or <paramref name="bind"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task<Result> Bind(
        this Task<Result> resultTask, Func<Task<Result>> bind, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(bind);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var r = resultTask.Result;
            r.EnsureInitialized();
            if (r.IsFailure) return Task.FromResult(r);
            return bind();
        }
        return BindAsyncCore(resultTask, bind, cancellationToken);
        static async Task<Result> BindAsyncCore(Task<Result> t, Func<Task<Result>> b, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            result.EnsureInitialized();
            ct.ThrowIfCancellationRequested();
            if (result.IsFailure) return result;
            return await b().ConfigureAwait(false);
        }
    }

    /// <summary>Chains an operation returning a new result on success, short-circuiting on failure.</summary>
    /// <typeparam name="TNext">The type of the transformed value.</typeparam>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="bind">The binding function applied to produce the next result.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains the bound <see cref="Result{TNext}"/> on success, or the original failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> or <paramref name="bind"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result or the result returned by the callback is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task<Result<TNext>> Bind<TNext>(
        this Task<Result> resultTask, Func<Result<TNext>> bind, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(bind);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(resultTask.Result.Bind(bind));
        }
        return BindCore(resultTask, bind, cancellationToken);
        static async Task<Result<TNext>> BindCore(Task<Result> t, Func<Result<TNext>> b, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return result.Bind(b);
        }
    }

    /// <summary>Chains an operation returning a new result on success, short-circuiting on failure.</summary>
    /// <typeparam name="TState">The type of the state data forwarded to the delegate.</typeparam>
    /// <typeparam name="TNext">The type of the transformed value.</typeparam>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="state">The state data forwarded to the delegate to avoid closure allocations.</param>
    /// <param name="bind">The binding function applied to the state and result to produce the next result.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains the bound <see cref="Result{TNext}"/> on success, or the original failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> or <paramref name="bind"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result or the result returned by the callback is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task<Result<TNext>> Bind<TState, TNext>(
        this Task<Result> resultTask, TState state, Func<TState, Result<TNext>> bind, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(bind);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(resultTask.Result.Bind(state, bind));
        }
        return BindCore(resultTask, state, bind, cancellationToken);
        static async Task<Result<TNext>> BindCore(Task<Result> t, TState s, Func<TState, Result<TNext>> b, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return result.Bind(s, b);
        }
    }

    /// <summary>Chains an operation returning a new result on success, short-circuiting on failure.</summary>
    /// <typeparam name="TNext">The type of the transformed value.</typeparam>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="bind">The binding function applied to produce the next result.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains the bound <see cref="Result{TNext}"/> on success, or the original failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> or <paramref name="bind"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task<Result<TNext>> Bind<TNext>(
        this Task<Result> resultTask, Func<Task<Result<TNext>>> bind, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(bind);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var r = resultTask.Result;
            r.EnsureInitialized();
            if (r.IsFailure) return Task.FromResult(Result.Failure<TNext>(r.Error));
            return bind();
        }
        return BindAsyncCore(resultTask, bind, cancellationToken);
        static async Task<Result<TNext>> BindAsyncCore(Task<Result> t, Func<Task<Result<TNext>>> b, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            result.EnsureInitialized();
            ct.ThrowIfCancellationRequested();
            if (result.IsFailure) return Result.Failure<TNext>(result.Error);
            return await b().ConfigureAwait(false);
        }
    }

    /// <summary>
    /// If the <see cref="Result"/> is a success, invokes the async <paramref name="bind"/> delegate with a <see cref="CancellationToken"/>, returning its result. If the Result is a failure, returns the failure without invoking <paramref name="bind"/>.
    /// </summary>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="bind">The binding function applied to produce the next result.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains the result of the binding operation.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> or <paramref name="bind"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task<Result> Bind(
        this Task<Result> resultTask, Func<CancellationToken, Task<Result>> bind, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(bind);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var r = resultTask.Result;
            r.EnsureInitialized();
            if (r.IsFailure) return Task.FromResult(r);
            return bind(cancellationToken);
        }
        return BindCtAsyncCore(resultTask, bind, cancellationToken);
        static async Task<Result> BindCtAsyncCore(Task<Result> t, Func<CancellationToken, Task<Result>> b, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            result.EnsureInitialized();
            ct.ThrowIfCancellationRequested();
            if (result.IsFailure) return result;
            return await b(ct).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// If the <see cref="Result"/> is a success, invokes the async <paramref name="bind"/> delegate with a <see cref="CancellationToken"/>, returning a typed Result. If the Result is a failure, returns the failure without invoking <paramref name="bind"/>.
    /// </summary>
    /// <typeparam name="TNext">The type of the transformed value.</typeparam>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="bind">The binding function applied to produce the next result.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains the bound <see cref="Result{TNext}"/> on success, or the original failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> or <paramref name="bind"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task<Result<TNext>> Bind<TNext>(
        this Task<Result> resultTask, Func<CancellationToken, Task<Result<TNext>>> bind, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(bind);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var r = resultTask.Result;
            r.EnsureInitialized();
            if (r.IsFailure) return Task.FromResult(Result.Failure<TNext>(r.Error));
            return bind(cancellationToken);
        }
        return BindCtAsyncCore(resultTask, bind, cancellationToken);
        static async Task<Result<TNext>> BindCtAsyncCore(Task<Result> t, Func<CancellationToken, Task<Result<TNext>>> b, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            result.EnsureInitialized();
            ct.ThrowIfCancellationRequested();
            if (result.IsFailure) return Result.Failure<TNext>(result.Error);
            return await b(ct).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Projects a successful <see cref="Result"/> into a <see cref="Result{TNext}"/> by executing an async <paramref name="mapper"/> that receives a <see cref="CancellationToken"/>. If the Result is a failure, returns a failure without invoking <paramref name="mapper"/>.
    /// </summary>
    /// <typeparam name="TNext">The type of the transformed value.</typeparam>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="mapper">The mapping function producing a new value on success.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains a <see cref="Result{TNext}"/> with the mapped value on success, or the original failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> or <paramref name="mapper"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task<Result<TNext>> Map<TNext>(
        this Task<Result> resultTask, Func<CancellationToken, Task<TNext>> mapper, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(mapper);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var r = resultTask.Result;
            r.EnsureInitialized();
            if (r.IsFailure) return Task.FromResult(Result.Failure<TNext>(r.Error));
            return MapCtAsyncCore(mapper(cancellationToken));
        }
        return MapCtFullAsync(resultTask, mapper, cancellationToken);
        static async Task<Result<TNext>> MapCtAsyncCore(Task<TNext> mapTask)
        {
            return Result.Success(await mapTask.ConfigureAwait(false));
        }
        static async Task<Result<TNext>> MapCtFullAsync(Task<Result> t, Func<CancellationToken, Task<TNext>> m, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            result.EnsureInitialized();
            ct.ThrowIfCancellationRequested();
            if (result.IsFailure) return Result.Failure<TNext>(result.Error);
            return Result.Success(await m(ct).ConfigureAwait(false));
        }
    }

    /// <summary>
    /// Matches the asynchronous result, executing the appropriate projection function based on the outcome.
    /// </summary>
    /// <typeparam name="TOut">The type of the value produced by the projection.</typeparam>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="onSuccess">The function invoked when the result is successful.</param>
    /// <param name="onFailure">The function invoked when the result is a failure.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains the value produced by the invoked branch.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/>, <paramref name="onSuccess"/>, or <paramref name="onFailure"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    public static Task<TOut> Match<TOut>(
        this Task<Result> resultTask,
        Func<TOut> onSuccess, Func<Error, TOut> onFailure)
        => Match(resultTask, onSuccess, onFailure, CancellationToken.None);

    /// <summary>
    /// Matches the asynchronous result, executing the appropriate projection function based on the outcome.
    /// </summary>
    /// <typeparam name="TOut">The type of the value produced by the projection.</typeparam>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="onSuccess">The function invoked when the result is successful.</param>
    /// <param name="onFailure">The function invoked when the result is a failure.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains the value produced by the invoked branch.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/>, <paramref name="onSuccess"/>, or <paramref name="onFailure"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task<TOut> Match<TOut>(
        this Task<Result> resultTask,
        Func<TOut> onSuccess, Func<Error, TOut> onFailure, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(onSuccess);
        ArgumentNullException.ThrowIfNull(onFailure);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(resultTask.Result.Match(onSuccess, onFailure));
        }
        return MatchCore(resultTask, onSuccess, onFailure, cancellationToken);
        static async Task<TOut> MatchCore(Task<Result> t, Func<TOut> s, Func<Error, TOut> f, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return result.Match(s, f);
        }
    }

    /// <summary>
    /// Matches the asynchronous result, executing the appropriate projection function based on the outcome.
    /// </summary>
    /// <typeparam name="TState">The type of the state data forwarded to the delegate.</typeparam>
    /// <typeparam name="TOut">The type of the value produced by the projection.</typeparam>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="state">The state data forwarded to the delegate to avoid closure allocations.</param>
    /// <param name="onSuccess">The function invoked with the state and success value when the result is successful.</param>
    /// <param name="onFailure">The function invoked with the state and error when the result is a failure.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains the value produced by the invoked branch.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/>, <paramref name="onSuccess"/>, or <paramref name="onFailure"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    public static Task<TOut> Match<TState, TOut>(
        this Task<Result> resultTask, TState state,
        Func<TState, TOut> onSuccess, Func<TState, Error, TOut> onFailure)
        => Match(resultTask, state, onSuccess, onFailure, CancellationToken.None);

    /// <summary>
    /// Matches the asynchronous result, executing the appropriate projection function based on the outcome.
    /// </summary>
    /// <typeparam name="TState">The type of the state data forwarded to the delegate.</typeparam>
    /// <typeparam name="TOut">The type of the value produced by the projection.</typeparam>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="state">The state data forwarded to the delegate to avoid closure allocations.</param>
    /// <param name="onSuccess">The function invoked with the state and success value when the result is successful.</param>
    /// <param name="onFailure">The function invoked with the state and error when the result is a failure.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains the value produced by the invoked branch.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/>, <paramref name="onSuccess"/>, or <paramref name="onFailure"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task<TOut> Match<TState, TOut>(
        this Task<Result> resultTask, TState state,
        Func<TState, TOut> onSuccess, Func<TState, Error, TOut> onFailure, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(onSuccess);
        ArgumentNullException.ThrowIfNull(onFailure);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(resultTask.Result.Match(state, onSuccess, onFailure));
        }
        return MatchCore(resultTask, state, onSuccess, onFailure, cancellationToken);
        static async Task<TOut> MatchCore(Task<Result> t, TState st, Func<TState, TOut> s, Func<TState, Error, TOut> f, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return result.Match(st, s, f);
        }
    }

    /// <summary>Executes an action based on whether the asynchronous result succeeded or failed.</summary>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="onSuccess">The action executed when the result is successful.</param>
    /// <param name="onFailure">The action executed when the result is a failure.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/>, <paramref name="onSuccess"/>, or <paramref name="onFailure"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task Execute(
        this Task<Result> resultTask,
        Action onSuccess, Action<Error> onFailure, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(onSuccess);
        ArgumentNullException.ThrowIfNull(onFailure);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            resultTask.Result.Execute(onSuccess, onFailure);
            return Task.CompletedTask;
        }
        return ExecuteCore(resultTask, onSuccess, onFailure, cancellationToken);
        static async Task ExecuteCore(Task<Result> t, Action s, Action<Error> f, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            result.Execute(s, f);
        }
    }

    /// <summary>Executes an action based on whether the asynchronous result succeeded or failed.</summary>
    /// <typeparam name="TState">The type of the state data forwarded to the delegate.</typeparam>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="state">The state data forwarded to the delegate to avoid closure allocations.</param>
    /// <param name="onSuccess">The action executed with the state and success value when the result is successful.</param>
    /// <param name="onFailure">The action executed with the state and error when the result is a failure.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/>, <paramref name="onSuccess"/>, or <paramref name="onFailure"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task Execute<TState>(
        this Task<Result> resultTask, TState state,
        Action<TState> onSuccess, Action<TState, Error> onFailure, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(onSuccess);
        ArgumentNullException.ThrowIfNull(onFailure);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            resultTask.Result.Execute(state, onSuccess, onFailure);
            return Task.CompletedTask;
        }
        return ExecuteCore(resultTask, state, onSuccess, onFailure, cancellationToken);
        static async Task ExecuteCore(Task<Result> t, TState st, Action<TState> s, Action<TState, Error> f, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            result.Execute(st, s, f);
        }
    }

    /// <summary>Executes a side-effect action if the asynchronous result is in a success state.</summary>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="onSuccess">The action executed when the result is successful.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains the original result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> or <paramref name="onSuccess"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task<Result> TapOnSuccess(
        this Task<Result> resultTask, Action onSuccess, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(onSuccess);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(resultTask.Result.TapOnSuccess(onSuccess));
        }
        return TapCore(resultTask, onSuccess, cancellationToken);
        static async Task<Result> TapCore(Task<Result> t, Action a, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return result.TapOnSuccess(a);
        }
    }

    /// <summary>Executes a side-effect action if the asynchronous result is in a success state.</summary>
    /// <typeparam name="TState">The type of the state data forwarded to the delegate.</typeparam>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="state">The state data forwarded to the delegate to avoid closure allocations.</param>
    /// <param name="onSuccess">The action executed with the state when the result is successful.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains the original result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> or <paramref name="onSuccess"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task<Result> TapOnSuccess<TState>(
        this Task<Result> resultTask, TState state, Action<TState> onSuccess, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(onSuccess);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(resultTask.Result.TapOnSuccess(state, onSuccess));
        }
        return TapCore(resultTask, state, onSuccess, cancellationToken);
        static async Task<Result> TapCore(Task<Result> t, TState s, Action<TState> a, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return result.TapOnSuccess(s, a);
        }
    }

    /// <summary>Executes a side-effect action if the asynchronous result is in a success state.</summary>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="onSuccess">The action executed when the result is successful.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains the original result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> or <paramref name="onSuccess"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task<Result> TapOnSuccess(
        this Task<Result> resultTask, Func<Task> onSuccess, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(onSuccess);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var r = resultTask.Result;
            r.EnsureInitialized();
            return r.IsFailure ? Task.FromResult(r) : TapAsyncCore(r, onSuccess(), cancellationToken);
        }
        return TapFullAsync(resultTask, onSuccess, cancellationToken);
        static async Task<Result> TapAsyncCore(Result r, Task actionTask, CancellationToken ct)
        {
            await actionTask.ConfigureAwait(false);
            return r;
        }
        static async Task<Result> TapFullAsync(Task<Result> t, Func<Task> a, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            result.EnsureInitialized();
            ct.ThrowIfCancellationRequested();
            if (result.IsSuccess) await a().ConfigureAwait(false);
            return result;
        }
    }

    /// <summary>Executes a side-effect action if the asynchronous result is in a failure state.</summary>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="onFailure">The action executed when the result is a failure.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains the original result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> or <paramref name="onFailure"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task<Result> TapOnFailure(
        this Task<Result> resultTask, Action<Error> onFailure, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(onFailure);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(resultTask.Result.TapOnFailure(onFailure));
        }
        return TapOnFailureCore(resultTask, onFailure, cancellationToken);
        static async Task<Result> TapOnFailureCore(Task<Result> t, Action<Error> a, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return result.TapOnFailure(a);
        }
    }


    /// <summary>Executes a side-effect action if the asynchronous result is in a failure state.</summary>
    /// <typeparam name="TState">The type of the state data forwarded to the delegate.</typeparam>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="state">The state data forwarded to the delegate to avoid closure allocations.</param>
    /// <param name="onFailure">The action executed with the state and error when the result is a failure.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains the original result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> or <paramref name="onFailure"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task<Result> TapOnFailure<TState>(
        this Task<Result> resultTask, TState state, Action<TState, Error> onFailure, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(onFailure);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(resultTask.Result.TapOnFailure(state, onFailure));
        }
        return TapOnFailureCore(resultTask, state, onFailure, cancellationToken);
        static async Task<Result> TapOnFailureCore(Task<Result> t, TState s, Action<TState, Error> a, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return result.TapOnFailure(s, a);
        }
    }


    /// <summary>Executes a side-effect action if the asynchronous result is in a failure state.</summary>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="onFailure">The action executed when the result is a failure.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains the original result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> or <paramref name="onFailure"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task<Result> TapOnFailure(
        this Task<Result> resultTask, Func<Error, Task> onFailure, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(onFailure);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var r = resultTask.Result;
            r.EnsureInitialized();
            return r.IsSuccess ? Task.FromResult(r) : TapOnFailureAsyncCore(r, onFailure(r.Error), cancellationToken);
        }
        return TapOnFailureFullAsync(resultTask, onFailure, cancellationToken);
        static async Task<Result> TapOnFailureAsyncCore(Result r, Task actionTask, CancellationToken ct)
        {
            await actionTask.ConfigureAwait(false);
            return r;
        }
        static async Task<Result> TapOnFailureFullAsync(Task<Result> t, Func<Error, Task> a, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            result.EnsureInitialized();
            ct.ThrowIfCancellationRequested();
            if (result.IsFailure) await a(result.Error).ConfigureAwait(false);
            return result;
        }
    }



    /// <summary>
    /// Asserts a predicate against the asynchronous result, converting to a failure if the predicate evaluates to <see langword="false"/>.
    /// </summary>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="predicate">The condition to assert against the successful result.</param>
    /// <param name="error">The error to return if the predicate evaluates to <see langword="false"/>.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains the original result if the predicate is satisfied, or a failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/>, <paramref name="predicate"/>, or <paramref name="error"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task<Result> Ensure(
        this Task<Result> resultTask, Func<bool> predicate, Error error, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(predicate);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(resultTask.Result.Ensure(predicate, error));
        }
        return EnsureCore(resultTask, predicate, error, cancellationToken);
        static async Task<Result> EnsureCore(Task<Result> t, Func<bool> p, Error e, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return result.Ensure(p, e);
        }
    }

    /// <summary>
    /// Asserts a predicate against the asynchronous result, converting to a failure if the predicate evaluates to <see langword="false"/>.
    /// </summary>
    /// <typeparam name="TState">The type of the state data forwarded to the delegate.</typeparam>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="state">The state data forwarded to the delegate to avoid closure allocations.</param>
    /// <param name="predicate">The condition to assert against the state and success value.</param>
    /// <param name="error">The error to return if the predicate evaluates to <see langword="false"/>.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains the original result if the predicate is satisfied, or a failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/>, <paramref name="predicate"/>, or <paramref name="error"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task<Result> Ensure<TState>(
        this Task<Result> resultTask, TState state, Func<TState, bool> predicate, Error error, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(predicate);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(resultTask.Result.Ensure(state, predicate, error));
        }
        return EnsureCore(resultTask, state, predicate, error, cancellationToken);
        static async Task<Result> EnsureCore(Task<Result> t, TState s, Func<TState, bool> p, Error e, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return result.Ensure(s, p, e);
        }
    }

    /// <summary>Transforms the inner error of the asynchronous result if in a failure state.</summary>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="mapper">The mapping function applied to the error on failure.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains the original result on success, or a failure with the transformed error.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> or <paramref name="mapper"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task<Result> MapError(
        this Task<Result> resultTask, Func<Error, Error> mapper, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(mapper);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(resultTask.Result.MapError(mapper));
        }
        return MapErrorCore(resultTask, mapper, cancellationToken);
        static async Task<Result> MapErrorCore(Task<Result> t, Func<Error, Error> m, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return result.MapError(m);
        }
    }

    /// <summary>Transforms the inner error of the asynchronous result if in a failure state.</summary>
    /// <typeparam name="TState">The type of the state data forwarded to the delegate.</typeparam>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="state">The state data forwarded to the delegate to avoid closure allocations.</param>
    /// <param name="mapper">The mapping function applied to the state and error on failure.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains the original result on success, or a failure with the transformed error.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> or <paramref name="mapper"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task<Result> MapError<TState>(
        this Task<Result> resultTask, TState state, Func<TState, Error, Error> mapper, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(mapper);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(resultTask.Result.MapError(state, mapper));
        }
        return MapErrorCore(resultTask, state, mapper, cancellationToken);
        static async Task<Result> MapErrorCore(Task<Result> t, TState s, Func<TState, Error, Error> m, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return result.MapError(s, m);
        }
    }

    /// <summary>
    /// Executes an inspection action on the asynchronous result regardless of its success or failure state.
    /// </summary>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="action">The side-effect action to execute with the evaluated result.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains the original result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> or <paramref name="action"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task<Result> Inspect(
        this Task<Result> resultTask, Action<Result> action, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(action);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(resultTask.Result.Inspect(action));
        }
        return InspectCore(resultTask, action, cancellationToken);
        static async Task<Result> InspectCore(Task<Result> t, Action<Result> a, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return result.Inspect(a);
        }
    }

    /// <summary>
    /// Executes an inspection action on the asynchronous result regardless of its success or failure state.
    /// </summary>
    /// <typeparam name="TState">The type of the state data forwarded to the delegate.</typeparam>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="state">The state data forwarded to the delegate to avoid closure allocations.</param>
    /// <param name="action">The side-effect action to execute with the evaluated result.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains the original result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> or <paramref name="action"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task<Result> Inspect<TState>(
        this Task<Result> resultTask, TState state, Action<TState, Result> action, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(action);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(resultTask.Result.Inspect(state, action));
        }
        return InspectCore(resultTask, state, action, cancellationToken);
        static async Task<Result> InspectCore(Task<Result> t, TState s, Action<TState, Result> a, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return result.Inspect(s, a);
        }
    }



    /// <summary>
    /// Projects a successful <see cref="Result"/> into a <see cref="Result{TNext}"/> by executing <paramref name="mapper"/> on success. If the Result is a failure, returns a failure without invoking <paramref name="mapper"/>.
    /// </summary>
    /// <typeparam name="TNext">The type of the transformed value.</typeparam>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="mapper">The mapping function producing a new value on success.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains a <see cref="Result{TNext}"/> with the mapped value on success, or the original failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> or <paramref name="mapper"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task<Result<TNext>> Map<TNext>(
        this Task<Result> resultTask, Func<TNext> mapper, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(mapper);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(resultTask.Result.Map(mapper));
        }
        return MapCore(resultTask, mapper, cancellationToken);
        static async Task<Result<TNext>> MapCore(Task<Result> t, Func<TNext> m, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return result.Map(m);
        }
    }

    /// <summary>
    /// Projects a successful <see cref="Result"/> into a <see cref="Result{TNext}"/> using a state argument to avoid closure allocations.
    /// </summary>
    /// <typeparam name="TState">The type of the state data forwarded to the delegate.</typeparam>
    /// <typeparam name="TNext">The type of the transformed value.</typeparam>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="state">The state data forwarded to the delegate to avoid closure allocations.</param>
    /// <param name="mapper">The mapping function applied to the state to produce a new value.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains a <see cref="Result{TNext}"/> with the mapped value on success, or the original failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> or <paramref name="mapper"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task<Result<TNext>> Map<TState, TNext>(
        this Task<Result> resultTask, TState state, Func<TState, TNext> mapper, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(mapper);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(resultTask.Result.Map(state, mapper));
        }
        return MapStateCore(resultTask, state, mapper, cancellationToken);
        static async Task<Result<TNext>> MapStateCore(Task<Result> t, TState s, Func<TState, TNext> m, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return result.Map(s, m);
        }
    }


    /// <summary>
    /// If the <see cref="Result"/> is a failure, invokes <paramref name="recovery"/> to attempt a corrective result. If the Result is a success, returns it unchanged.
    /// </summary>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="recovery">The recovery function producing a fallback from the error.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains a successful result, or the recovered result on failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> or <paramref name="recovery"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result or the result returned by the callback is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task<Result> Recover(
        this Task<Result> resultTask, Func<Error, Result> recovery, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(recovery);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(resultTask.Result.Recover(recovery));
        }
        return RecoverCore(resultTask, recovery, cancellationToken);
        static async Task<Result> RecoverCore(Task<Result> t, Func<Error, Result> r, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return result.Recover(r);
        }
    }

    /// <summary>
    /// If the <see cref="Result"/> is a failure, invokes <paramref name="recovery"/> with captured state to attempt a corrective result.
    /// </summary>
    /// <typeparam name="TState">The type of the state data forwarded to the delegate.</typeparam>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="state">The state data forwarded to the delegate to avoid closure allocations.</param>
    /// <param name="recovery">The recovery function producing a fallback from the state and error.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains a successful result, or the recovered result on failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> or <paramref name="recovery"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result or the result returned by the callback is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task<Result> Recover<TState>(
        this Task<Result> resultTask, TState state, Func<TState, Error, Result> recovery, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(recovery);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(resultTask.Result.Recover(state, recovery));
        }
        return RecoverCore(resultTask, state, recovery, cancellationToken);
        static async Task<Result> RecoverCore(Task<Result> t, TState s, Func<TState, Error, Result> r, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return result.Recover(s, r);
        }
    }

    /// <summary>
    /// If the <see cref="Result"/> is a failure, invokes the async <paramref name="recovery"/> delegate to attempt a corrective result.
    /// </summary>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="recovery">The recovery function producing a fallback from the error.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains a successful result, or the recovered result on failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> or <paramref name="recovery"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task<Result> Recover(
        this Task<Result> resultTask, Func<Error, Task<Result>> recovery, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(recovery);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var r = resultTask.Result;
            r.EnsureInitialized();
            if (r.IsSuccess) return Task.FromResult(r);
            return recovery(r.Error);
        }
        return RecoverAsyncCore(resultTask, recovery, cancellationToken);
        static async Task<Result> RecoverAsyncCore(Task<Result> t, Func<Error, Task<Result>> r, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            result.EnsureInitialized();
            ct.ThrowIfCancellationRequested();
            if (result.IsSuccess) return result;
            return await r(result.Error).ConfigureAwait(false);
        }
    }


    /// <summary>
    /// Maps a failure error into <typeparamref name="TOut"/> using <paramref name="onFailure"/>, or returns <paramref name="successDefault"/> when the result is successful. Async overload for <c>Task&lt;Result&gt;</c> pipelines.
    /// </summary>
    /// <typeparam name="TOut">The type of the value produced by the projection.</typeparam>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="onFailure">The function applied to the error to produce a fallback value on failure.</param>
    /// <param name="successDefault">The default value to return when the result is successful.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains the mapped failure value, or the default value on success.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> or <paramref name="onFailure"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task<TOut> MapFailure<TOut>(
        this Task<Result> resultTask, Func<Error, TOut> onFailure, TOut successDefault, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(onFailure);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(resultTask.Result.MapFailure(onFailure, successDefault));
        }
        return MapFailureCore(resultTask, onFailure, successDefault, cancellationToken);
        static async Task<TOut> MapFailureCore(Task<Result> t, Func<Error, TOut> f, TOut def, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return result.MapFailure(f, def);
        }
    }


    /// <summary>
    /// Maps a failure error into <typeparamref name="TOut"/> using captured state to avoid closure allocations. Async overload for <c>Task&lt;Result&gt;</c> pipelines.
    /// </summary>
    /// <typeparam name="TState">The type of the state data forwarded to the delegate.</typeparam>
    /// <typeparam name="TOut">The type of the value produced by the projection.</typeparam>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="state">The state data forwarded to the delegate to avoid closure allocations.</param>
    /// <param name="onFailure">The function applied to the state and error to produce a fallback value on failure.</param>
    /// <param name="successDefault">The default value to return when the result is successful.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains the mapped failure value, or the default value on success.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> or <paramref name="onFailure"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task<TOut> MapFailure<TState, TOut>(
        this Task<Result> resultTask, TState state, Func<TState, Error, TOut> onFailure, TOut successDefault, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(onFailure);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(resultTask.Result.MapFailure(state, onFailure, successDefault));
        }
        return MapFailureCore(resultTask, state, onFailure, successDefault, cancellationToken);
        static async Task<TOut> MapFailureCore(Task<Result> t, TState s, Func<TState, Error, TOut> f, TOut def, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return result.MapFailure(s, f, def);
        }
    }



    /// <summary>
    /// Maps a failure error into <typeparamref name="TOut"/> using <paramref name="onFailure"/>, or returns <paramref name="successDefault"/> when the result is successful. Async overload for <c>Task&lt;Result&lt;T&gt;&gt;</c> pipelines.
    /// </summary>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <typeparam name="TOut">The type of the value produced by the projection.</typeparam>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="onFailure">The function applied to the error to produce a fallback value on failure.</param>
    /// <param name="successDefault">The default value to return when the result is successful.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains the mapped failure value, or the default value on success.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> or <paramref name="onFailure"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task<TOut> MapFailure<T, TOut>(
        this Task<Result<T>> resultTask, Func<Error, TOut> onFailure, TOut successDefault, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(onFailure);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(resultTask.Result.MapFailure(onFailure, successDefault));
        }
        return MapFailureCore(resultTask, onFailure, successDefault, cancellationToken);
        static async Task<TOut> MapFailureCore(Task<Result<T>> t, Func<Error, TOut> f, TOut def, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return result.MapFailure(f, def);
        }
    }


    /// <summary>
    /// Maps a failure error into <typeparamref name="TOut"/> using captured state to avoid closure allocations. Async overload for <c>Task&lt;Result&lt;T&gt;&gt;</c> pipelines.
    /// </summary>
    /// <typeparam name="TState">The type of the state data forwarded to the delegate.</typeparam>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <typeparam name="TOut">The type of the value produced by the projection.</typeparam>
    /// <param name="resultTask">The task containing the source result.</param>
    /// <param name="state">The state data forwarded to the delegate to avoid closure allocations.</param>
    /// <param name="onFailure">The function applied to the state and error to produce a fallback value on failure.</param>
    /// <param name="successDefault">The default value to return when the result is successful.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains the mapped failure value, or the default value on success.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> or <paramref name="onFailure"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static Task<TOut> MapFailure<TState, T, TOut>(
        this Task<Result<T>> resultTask, TState state, Func<TState, Error, TOut> onFailure, TOut successDefault, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        ArgumentNullException.ThrowIfNull(onFailure);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(resultTask.Result.MapFailure(state, onFailure, successDefault));
        }
        return MapFailureCore(resultTask, state, onFailure, successDefault, cancellationToken);
        static async Task<TOut> MapFailureCore(Task<Result<T>> t, TState s, Func<TState, Error, TOut> f, TOut def, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var result = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return result.MapFailure(s, f, def);
        }
    }


    private static void ThrowIfCancellationRequestedObserving(in ValueTask valueTask, CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            if (valueTask.IsFaulted)
            {
                _ = valueTask.AsTask().Exception;
            }
            else if (valueTask.IsCompletedSuccessfully)
            {
                valueTask.GetAwaiter().GetResult();
            }
            else if (!valueTask.IsCompleted)
            {
                ObserveFaultedTask(valueTask.AsTask());
            }
            cancellationToken.ThrowIfCancellationRequested();
        }
    }

    private static void ThrowIfCancellationRequestedObserving<TResult>(in ValueTask<TResult> valueTask, CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            if (valueTask.IsFaulted)
            {
                _ = valueTask.AsTask().Exception;
            }
            else if (valueTask.IsCompletedSuccessfully)
            {
                valueTask.GetAwaiter().GetResult();
            }
            else if (!valueTask.IsCompleted)
            {
                ObserveFaultedTask(valueTask.AsTask());
            }
            cancellationToken.ThrowIfCancellationRequested();
        }
    }
    //  ValueTask<Result<T>> extensions

    /// <summary>
    /// Transforms the value of the asynchronous result using the specified mapping function on success.
    /// </summary>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <typeparam name="TNext">The type of the transformed value.</typeparam>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="mapper">The mapping function applied to the success value.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains a <see cref="Result{TNext}"/> with the mapped value on success, or the original failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="mapper"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<Result<TNext>> Map<T, TNext>(
        this ValueTask<Result<T>> resultTask, Func<T, TNext> mapper, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(mapper);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var completedResult = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            return new ValueTask<Result<TNext>>(completedResult.Map(mapper));
        }
        return MapCore(resultTask, mapper, cancellationToken);
        static async ValueTask<Result<TNext>> MapCore(ValueTask<Result<T>> t, Func<T, TNext> m, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var r = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return r.Map(m);
        }
    }

    /// <summary>
    /// Transforms the value of the asynchronous result using the specified mapping function on success.
    /// </summary>
    /// <typeparam name="TState">The type of the state data forwarded to the delegate.</typeparam>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <typeparam name="TNext">The type of the transformed value.</typeparam>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="state">The state data forwarded to the delegate to avoid closure allocations.</param>
    /// <param name="mapper">The mapping function applied to the state and success value.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains a <see cref="Result{TNext}"/> with the mapped value on success, or the original failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="mapper"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<Result<TNext>> Map<TState, T, TNext>(
        this ValueTask<Result<T>> resultTask, TState state, Func<TState, T, TNext> mapper, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(mapper);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var completedResult = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            return new ValueTask<Result<TNext>>(completedResult.Map(state, mapper));
        }
        return MapCore(resultTask, state, mapper, cancellationToken);
        static async ValueTask<Result<TNext>> MapCore(ValueTask<Result<T>> t, TState s, Func<TState, T, TNext> m, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var r = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return r.Map(s, m);
        }
    }

    /// <summary>
    /// Transforms the value of the asynchronous result using the specified mapping function on success.
    /// </summary>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <typeparam name="TNext">The type of the transformed value.</typeparam>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="mapper">The mapping function applied to the success value.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains a <see cref="Result{TNext}"/> with the mapped value on success, or the original failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="mapper"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<Result<TNext>> Map<T, TNext>(
        this ValueTask<Result<T>> resultTask, Func<T, ValueTask<TNext>> mapper, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(mapper);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var result = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            result.EnsureInitialized();
            if (result.IsFailure) return new ValueTask<Result<TNext>>(Result.Failure<TNext>(result.Error));
            return AwaitMapValue(mapper(result.Value));
        }
        return MapCore(resultTask, mapper, cancellationToken);
        static async ValueTask<Result<TNext>> AwaitMapValue(ValueTask<TNext> v) => Result.Success(await v.ConfigureAwait(false));
        static async ValueTask<Result<TNext>> MapCore(ValueTask<Result<T>> t, Func<T, ValueTask<TNext>> m, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var r = await t.ConfigureAwait(false);
            r.EnsureInitialized();
            ct.ThrowIfCancellationRequested();
            if (r.IsFailure) return Result.Failure<TNext>(r.Error);
            var next = await m(r.Value).ConfigureAwait(false);
            return Result.Success(next);
        }
    }

    /// <summary>
    /// Maps the success value of a <see cref="ValueTask{TResult}"/> wrapping a <see cref="Result{T}"/> using an async mapper with captured <typeparamref name="TState"/> to avoid closure allocations.
    /// </summary>
    /// <typeparam name="TState">The type of the state data forwarded to the delegate.</typeparam>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <typeparam name="TNext">The type of the transformed value.</typeparam>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="state">The state data forwarded to the delegate to avoid closure allocations.</param>
    /// <param name="mapper">The mapping function applied to the state and success value.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains a <see cref="Result{TNext}"/> with the mapped value on success, or the original failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="mapper"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<Result<TNext>> Map<TState, T, TNext>(
        this ValueTask<Result<T>> resultTask, TState state, Func<TState, T, ValueTask<TNext>> mapper, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(mapper);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var result = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            result.EnsureInitialized();
            if (result.IsFailure) return new ValueTask<Result<TNext>>(Result.Failure<TNext>(result.Error));
            return AwaitMapStateValue(state, result.Value, mapper);
        }
        return MapStateCore(resultTask, state, mapper, cancellationToken);
        static async ValueTask<Result<TNext>> AwaitMapStateValue(TState s, T value, Func<TState, T, ValueTask<TNext>> m)
            => Result.Success(await m(s, value).ConfigureAwait(false));
        static async ValueTask<Result<TNext>> MapStateCore(ValueTask<Result<T>> t, TState s, Func<TState, T, ValueTask<TNext>> m, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var r = await t.ConfigureAwait(false);
            r.EnsureInitialized();
            ct.ThrowIfCancellationRequested();
            if (r.IsFailure) return Result.Failure<TNext>(r.Error);
            return Result.Success(await m(s, r.Value).ConfigureAwait(false));
        }
    }

    /// <summary>Chains an operation returning a new result on success, short-circuiting on failure.</summary>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <typeparam name="TNext">The type of the transformed value.</typeparam>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="bind">The binding function applied to produce the next result.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the bound <see cref="Result{TNext}"/> on success, or the original failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="bind"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result or the result returned by the callback is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<Result<TNext>> Bind<T, TNext>(
        this ValueTask<Result<T>> resultTask, Func<T, Result<TNext>> bind, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(bind);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var completedResult = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            return new ValueTask<Result<TNext>>(completedResult.Bind(bind));
        }
        return BindCore(resultTask, bind, cancellationToken);
        static async ValueTask<Result<TNext>> BindCore(ValueTask<Result<T>> t, Func<T, Result<TNext>> b, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var r = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return r.Bind(b);
        }
    }

    /// <summary>Chains an operation returning a new result on success, short-circuiting on failure.</summary>
    /// <typeparam name="TState">The type of the state data forwarded to the delegate.</typeparam>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <typeparam name="TNext">The type of the transformed value.</typeparam>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="state">The state data forwarded to the delegate to avoid closure allocations.</param>
    /// <param name="bind">The binding function applied to the state and result to produce the next result.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the bound <see cref="Result{TNext}"/> on success, or the original failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="bind"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result or the result returned by the callback is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<Result<TNext>> Bind<TState, T, TNext>(
        this ValueTask<Result<T>> resultTask, TState state, Func<TState, T, Result<TNext>> bind, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(bind);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var completedResult = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            return new ValueTask<Result<TNext>>(completedResult.Bind(state, bind));
        }
        return BindCore(resultTask, state, bind, cancellationToken);
        static async ValueTask<Result<TNext>> BindCore(ValueTask<Result<T>> t, TState s, Func<TState, T, Result<TNext>> b, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var r = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return r.Bind(s, b);
        }
    }

    /// <summary>Chains an operation returning a new result on success, short-circuiting on failure.</summary>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <typeparam name="TNext">The type of the transformed value.</typeparam>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="bind">The binding function applied to produce the next result.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the bound <see cref="Result{TNext}"/> on success, or the original failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="bind"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<Result<TNext>> Bind<T, TNext>(
        this ValueTask<Result<T>> resultTask, Func<T, ValueTask<Result<TNext>>> bind, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(bind);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var result = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            result.EnsureInitialized();
            if (result.IsFailure) return new ValueTask<Result<TNext>>(Result.Failure<TNext>(result.Error));
            return bind(result.Value);
        }
        return BindCore(resultTask, bind, cancellationToken);
        static async ValueTask<Result<TNext>> BindCore(ValueTask<Result<T>> t, Func<T, ValueTask<Result<TNext>>> b, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var r = await t.ConfigureAwait(false);
            r.EnsureInitialized();
            ct.ThrowIfCancellationRequested();
            if (r.IsFailure) return Result.Failure<TNext>(r.Error);
            return await b(r.Value).ConfigureAwait(false);
        }
    }

    /// <summary>Chains an operation returning a new result on success, short-circuiting on failure.</summary>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="bind">The binding function applied to produce the next result.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the result of the binding operation.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="bind"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<Result> Bind<T>(
        this ValueTask<Result<T>> resultTask, Func<T, ValueTask<Result>> bind, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(bind);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var r = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            r.EnsureInitialized();
            if (r.IsFailure) return new ValueTask<Result>(Result.Failure(r.Error));
            return bind(r.Value);
        }
        return BindAsyncCore(resultTask, bind, cancellationToken);
        static async ValueTask<Result> BindAsyncCore(ValueTask<Result<T>> t, Func<T, ValueTask<Result>> b, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var r = await t.ConfigureAwait(false);
            r.EnsureInitialized();
            ct.ThrowIfCancellationRequested();
            if (r.IsFailure) return Result.Failure(r.Error);
            return await b(r.Value).ConfigureAwait(false);
        }
    }

    /// <summary>Chains an operation returning a new result on success, short-circuiting on failure.</summary>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="bind">The binding function applied to produce the next result.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the result of the binding operation.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="bind"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result or the result returned by the callback is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<Result> Bind<T>(
        this ValueTask<Result<T>> resultTask, Func<T, Result> bind, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(bind);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var completedResult = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            return new ValueTask<Result>(completedResult.Bind(bind));
        }
        return BindCore(resultTask, bind, cancellationToken);
        static async ValueTask<Result> BindCore(ValueTask<Result<T>> t, Func<T, Result> b, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var r = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return r.Bind(b);
        }
    }

    /// <summary>Chains an operation returning a new result on success, short-circuiting on failure.</summary>
    /// <typeparam name="TState">The type of the state data forwarded to the delegate.</typeparam>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="state">The state data forwarded to the delegate to avoid closure allocations.</param>
    /// <param name="bind">The binding function applied to the state and result to produce the next result.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the result of the binding operation.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="bind"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result or the result returned by the callback is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<Result> Bind<TState, T>(
        this ValueTask<Result<T>> resultTask, TState state, Func<TState, T, Result> bind, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(bind);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var completedResult = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            return new ValueTask<Result>(completedResult.Bind(state, bind));
        }
        return BindCore(resultTask, state, bind, cancellationToken);
        static async ValueTask<Result> BindCore(ValueTask<Result<T>> t, TState s, Func<TState, T, Result> b, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var r = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return r.Bind(s, b);
        }
    }

    /// <summary>
    /// Matches the asynchronous result, executing the appropriate projection function based on the outcome.
    /// </summary>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <typeparam name="TOut">The type of the value produced by the projection.</typeparam>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="onSuccess">The function invoked when the result is successful.</param>
    /// <param name="onFailure">The function invoked when the result is a failure.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the value produced by the invoked branch.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="onSuccess"/> or <paramref name="onFailure"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    public static ValueTask<TOut> Match<T, TOut>(
        this ValueTask<Result<T>> resultTask,
        Func<T, TOut> onSuccess, Func<Error, TOut> onFailure)
        => Match(resultTask, onSuccess, onFailure, CancellationToken.None);

    /// <summary>
    /// Matches the asynchronous result, executing the appropriate projection function based on the outcome.
    /// </summary>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <typeparam name="TOut">The type of the value produced by the projection.</typeparam>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="onSuccess">The function invoked when the result is successful.</param>
    /// <param name="onFailure">The function invoked when the result is a failure.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the value produced by the invoked branch.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="onSuccess"/> or <paramref name="onFailure"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<TOut> Match<T, TOut>(
        this ValueTask<Result<T>> resultTask,
        Func<T, TOut> onSuccess, Func<Error, TOut> onFailure, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(onSuccess);
        ArgumentNullException.ThrowIfNull(onFailure);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var completedResult = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            return new ValueTask<TOut>(completedResult.Match(onSuccess, onFailure));
        }
        return MatchCore(resultTask, onSuccess, onFailure, cancellationToken);
        static async ValueTask<TOut> MatchCore(ValueTask<Result<T>> t, Func<T, TOut> s, Func<Error, TOut> f, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var r = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return r.Match(s, f);
        }
    }

    /// <summary>
    /// Matches the asynchronous result, executing the appropriate projection function based on the outcome.
    /// </summary>
    /// <typeparam name="TState">The type of the state data forwarded to the delegate.</typeparam>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <typeparam name="TOut">The type of the value produced by the projection.</typeparam>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="state">The state data forwarded to the delegate to avoid closure allocations.</param>
    /// <param name="onSuccess">The function invoked with the state and success value when the result is successful.</param>
    /// <param name="onFailure">The function invoked with the state and error when the result is a failure.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the value produced by the invoked branch.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="onSuccess"/> or <paramref name="onFailure"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    public static ValueTask<TOut> Match<TState, T, TOut>(
        this ValueTask<Result<T>> resultTask, TState state,
        Func<TState, T, TOut> onSuccess, Func<TState, Error, TOut> onFailure)
        => Match(resultTask, state, onSuccess, onFailure, CancellationToken.None);

    /// <summary>
    /// Matches the asynchronous result, executing the appropriate projection function based on the outcome.
    /// </summary>
    /// <typeparam name="TState">The type of the state data forwarded to the delegate.</typeparam>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <typeparam name="TOut">The type of the value produced by the projection.</typeparam>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="state">The state data forwarded to the delegate to avoid closure allocations.</param>
    /// <param name="onSuccess">The function invoked with the state and success value when the result is successful.</param>
    /// <param name="onFailure">The function invoked with the state and error when the result is a failure.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the value produced by the invoked branch.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="onSuccess"/> or <paramref name="onFailure"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<TOut> Match<TState, T, TOut>(
        this ValueTask<Result<T>> resultTask, TState state,
        Func<TState, T, TOut> onSuccess, Func<TState, Error, TOut> onFailure, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(onSuccess);
        ArgumentNullException.ThrowIfNull(onFailure);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var completedResult = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            return new ValueTask<TOut>(completedResult.Match(state, onSuccess, onFailure));
        }
        return MatchCore(resultTask, state, onSuccess, onFailure, cancellationToken);
        static async ValueTask<TOut> MatchCore(ValueTask<Result<T>> t, TState s, Func<TState, T, TOut> onSucc, Func<TState, Error, TOut> onFail, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var r = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return r.Match(s, onSucc, onFail);
        }
    }

    /// <summary>Executes an action based on whether the asynchronous result succeeded or failed.</summary>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="onSuccess">The action executed when the result is successful.</param>
    /// <param name="onFailure">The action executed when the result is a failure.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask"/> representing the asynchronous (or synchronously completed) operation.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="onSuccess"/> or <paramref name="onFailure"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask Execute<T>(
        this ValueTask<Result<T>> resultTask,
        Action<T> onSuccess, Action<Error> onFailure, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(onSuccess);
        ArgumentNullException.ThrowIfNull(onFailure);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var completedResult = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            completedResult.Execute(onSuccess, onFailure);
            return default;
        }
        return ExecuteCore(resultTask, onSuccess, onFailure, cancellationToken);
        static async ValueTask ExecuteCore(ValueTask<Result<T>> t, Action<T> s, Action<Error> f, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var r = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            r.Execute(s, f);
        }
    }

    /// <summary>Executes an action based on whether the asynchronous result succeeded or failed.</summary>
    /// <typeparam name="TState">The type of the state data forwarded to the delegate.</typeparam>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="state">The state data forwarded to the delegate to avoid closure allocations.</param>
    /// <param name="onSuccess">The action executed with the state and success value when the result is successful.</param>
    /// <param name="onFailure">The action executed with the state and error when the result is a failure.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask"/> representing the asynchronous (or synchronously completed) operation.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="onSuccess"/> or <paramref name="onFailure"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask Execute<TState, T>(
        this ValueTask<Result<T>> resultTask, TState state,
        Action<TState, T> onSuccess, Action<TState, Error> onFailure, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(onSuccess);
        ArgumentNullException.ThrowIfNull(onFailure);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var completedResult = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            completedResult.Execute(state, onSuccess, onFailure);
            return default;
        }
        return ExecuteCore(resultTask, state, onSuccess, onFailure, cancellationToken);
        static async ValueTask ExecuteCore(ValueTask<Result<T>> t, TState st, Action<TState, T> s, Action<TState, Error> f, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var r = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            r.Execute(st, s, f);
        }
    }

    /// <summary>Executes a side-effect action if the asynchronous result is in a success state.</summary>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="action">The side-effect action to execute if the result is successful.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the original result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="action"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<Result<T>> TapOnSuccess<T>(
        this ValueTask<Result<T>> resultTask, Action<T> action, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(action);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var completedResult = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            return new ValueTask<Result<T>>(completedResult.TapOnSuccess(action));
        }
        return TapCore(resultTask, action, cancellationToken);
        static async ValueTask<Result<T>> TapCore(ValueTask<Result<T>> t, Action<T> a, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var r = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return r.TapOnSuccess(a);
        }
    }

    /// <summary>Executes a side-effect action if the asynchronous result is in a success state.</summary>
    /// <typeparam name="TState">The type of the state data forwarded to the delegate.</typeparam>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="state">The state data forwarded to the delegate to avoid closure allocations.</param>
    /// <param name="action">The side-effect action to execute if the result is successful.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the original result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="action"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<Result<T>> TapOnSuccess<TState, T>(
        this ValueTask<Result<T>> resultTask, TState state, Action<TState, T> action, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(action);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var completedResult = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            return new ValueTask<Result<T>>(completedResult.TapOnSuccess(state, action));
        }
        return TapCore(resultTask, state, action, cancellationToken);
        static async ValueTask<Result<T>> TapCore(ValueTask<Result<T>> t, TState s, Action<TState, T> a, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var r = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return r.TapOnSuccess(s, a);
        }
    }

    /// <summary>Executes a side-effect action if the asynchronous result is in a success state.</summary>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="action">The side-effect action to execute if the result is successful.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the original result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="action"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<Result<T>> TapOnSuccess<T>(
        this ValueTask<Result<T>> resultTask, Func<T, ValueTask> action, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(action);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var result = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            result.EnsureInitialized();
            if (result.IsFailure) return new ValueTask<Result<T>>(result);
            return AwaitTapValue(action(result.Value), result, cancellationToken);
        }
        return TapCore(resultTask, action, cancellationToken);
        static async ValueTask<Result<T>> AwaitTapValue(ValueTask v, Result<T> r, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(v, ct);
            await v.ConfigureAwait(false);
            return r;
        }
        static async ValueTask<Result<T>> TapCore(ValueTask<Result<T>> t, Func<T, ValueTask> a, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var r = await t.ConfigureAwait(false);
            r.EnsureInitialized();
            ct.ThrowIfCancellationRequested();
            if (r.IsSuccess) await a(r.Value).ConfigureAwait(false);
            return r;
        }
    }

    /// <summary>Executes a side-effect action if the asynchronous result is in a failure state.</summary>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="action">The side-effect action to execute if the result is a failure.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the original result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="action"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<Result<T>> TapOnFailure<T>(
        this ValueTask<Result<T>> resultTask, Action<Error> action, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(action);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var completedResult = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            return new ValueTask<Result<T>>(completedResult.TapOnFailure(action));
        }
        return TapOnFailureCore(resultTask, action, cancellationToken);
        static async ValueTask<Result<T>> TapOnFailureCore(ValueTask<Result<T>> t, Action<Error> a, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var r = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return r.TapOnFailure(a);
        }
    }

    /// <summary>Executes a side-effect action if the asynchronous result is in a failure state.</summary>
    /// <typeparam name="TState">The type of the state data forwarded to the delegate.</typeparam>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="state">The state data forwarded to the delegate to avoid closure allocations.</param>
    /// <param name="action">The side-effect action to execute if the result is a failure.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the original result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="action"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<Result<T>> TapOnFailure<TState, T>(
        this ValueTask<Result<T>> resultTask, TState state, Action<TState, Error> action, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(action);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var completedResult = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            return new ValueTask<Result<T>>(completedResult.TapOnFailure(state, action));
        }
        return TapOnFailureCore(resultTask, state, action, cancellationToken);
        static async ValueTask<Result<T>> TapOnFailureCore(ValueTask<Result<T>> t, TState s, Action<TState, Error> a, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var r = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return r.TapOnFailure(s, a);
        }
    }

    /// <summary>Executes a side-effect action if the asynchronous result is in a failure state.</summary>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="action">The side-effect action to execute if the result is a failure.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the original result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="action"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<Result<T>> TapOnFailure<T>(
        this ValueTask<Result<T>> resultTask, Func<Error, ValueTask> action, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(action);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var result = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            result.EnsureInitialized();
            if (result.IsSuccess) return new ValueTask<Result<T>>(result);
            return AwaitTapOnFailureValue(action(result.Error), result, cancellationToken);
        }
        return TapOnFailureCore(resultTask, action, cancellationToken);
        static async ValueTask<Result<T>> AwaitTapOnFailureValue(ValueTask v, Result<T> r, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(v, ct);
            await v.ConfigureAwait(false);
            return r;
        }
        static async ValueTask<Result<T>> TapOnFailureCore(ValueTask<Result<T>> t, Func<Error, ValueTask> a, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var r = await t.ConfigureAwait(false);
            r.EnsureInitialized();
            ct.ThrowIfCancellationRequested();
            if (r.IsFailure) await a(r.Error).ConfigureAwait(false);
            return r;
        }
    }

    /// <summary>
    /// Asserts a predicate against the asynchronous result, converting to a failure if the predicate evaluates to <see langword="false"/>.
    /// </summary>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="predicate">The condition to assert against the success value.</param>
    /// <param name="error">The error to return if the predicate evaluates to <see langword="false"/>.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the original result if the predicate is satisfied, or a failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="predicate"/> or <paramref name="error"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<Result<T>> Ensure<T>(
        this ValueTask<Result<T>> resultTask, Func<T, bool> predicate, Error error, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var completedResult = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            return new ValueTask<Result<T>>(completedResult.Ensure(predicate, error));
        }
        return EnsureCore(resultTask, predicate, error, cancellationToken);
        static async ValueTask<Result<T>> EnsureCore(ValueTask<Result<T>> t, Func<T, bool> p, Error e, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var r = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return r.Ensure(p, e);
        }
    }

    /// <summary>
    /// Asserts a predicate against the asynchronous result, converting to a failure if the predicate evaluates to <see langword="false"/>.
    /// </summary>
    /// <typeparam name="TState">The type of the state data forwarded to the delegate.</typeparam>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="state">The state data forwarded to the delegate to avoid closure allocations.</param>
    /// <param name="predicate">The condition to assert against the state and success value.</param>
    /// <param name="error">The error to return if the predicate evaluates to <see langword="false"/>.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the original result if the predicate is satisfied, or a failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="predicate"/> or <paramref name="error"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<Result<T>> Ensure<TState, T>(
        this ValueTask<Result<T>> resultTask, TState state, Func<TState, T, bool> predicate, Error error, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var completedResult = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            return new ValueTask<Result<T>>(completedResult.Ensure(state, predicate, error));
        }
        return EnsureCore(resultTask, state, predicate, error, cancellationToken);
        static async ValueTask<Result<T>> EnsureCore(ValueTask<Result<T>> t, TState s, Func<TState, T, bool> p, Error e, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var r = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return r.Ensure(s, p, e);
        }
    }

    /// <summary>
    /// Asserts a predicate against the asynchronous result, converting to a failure if the predicate evaluates to <see langword="false"/>.
    /// </summary>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="predicate">The condition to assert against the success value.</param>
    /// <param name="error">The error to return if the predicate evaluates to <see langword="false"/>.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the original result if the predicate is satisfied, or a failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="predicate"/> or <paramref name="error"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<Result<T>> Ensure<T>(
        this ValueTask<Result<T>> resultTask, Func<T, ValueTask<bool>> predicate, Error error, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var result = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            result.EnsureInitialized();
            if (result.IsFailure) return new ValueTask<Result<T>>(result);
            return AwaitEnsureValue(predicate(result.Value), result, error);
        }
        return EnsureCore(resultTask, predicate, error, cancellationToken);
        static async ValueTask<Result<T>> AwaitEnsureValue(ValueTask<bool> v, Result<T> r, Error e)
            => await v.ConfigureAwait(false) ? r : Result.Failure<T>(e);

        static async ValueTask<Result<T>> EnsureCore(ValueTask<Result<T>> t, Func<T, ValueTask<bool>> p, Error e, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var r = await t.ConfigureAwait(false);
            r.EnsureInitialized();
            ct.ThrowIfCancellationRequested();
            if (r.IsFailure) return r;
            return await p(r.Value).ConfigureAwait(false) ? r : Result.Failure<T>(e);
        }
    }

    /// <summary>
    /// Applies an async predicate with captured <typeparamref name="TState"/> to the success value of a <see cref="ValueTask{TResult}"/> wrapping a <see cref="Result{T}"/>, avoiding closure allocations.
    /// </summary>
    /// <typeparam name="TState">The type of the state data forwarded to the delegate.</typeparam>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="state">The state data forwarded to the delegate to avoid closure allocations.</param>
    /// <param name="predicate">The condition to assert against the state and success value.</param>
    /// <param name="error">The error to return if the predicate evaluates to <see langword="false"/>.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the original result if the predicate is satisfied, or a failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="predicate"/> or <paramref name="error"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<Result<T>> Ensure<TState, T>(
        this ValueTask<Result<T>> resultTask, TState state, Func<TState, T, ValueTask<bool>> predicate, Error error, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var result = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            result.EnsureInitialized();
            if (result.IsFailure) return new ValueTask<Result<T>>(result);
            return AwaitEnsureStateValue(state, result, predicate, error);
        }
        return EnsureStateCore(resultTask, state, predicate, error, cancellationToken);
        static async ValueTask<Result<T>> AwaitEnsureStateValue(TState s, Result<T> r, Func<TState, T, ValueTask<bool>> p, Error e)
            => await p(s, r.Value).ConfigureAwait(false) ? r : Result.Failure<T>(e);

        static async ValueTask<Result<T>> EnsureStateCore(ValueTask<Result<T>> t, TState s, Func<TState, T, ValueTask<bool>> p, Error e, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var r = await t.ConfigureAwait(false);
            r.EnsureInitialized();
            ct.ThrowIfCancellationRequested();
            if (r.IsFailure) return r;
            return await p(s, r.Value).ConfigureAwait(false) ? r : Result.Failure<T>(e);
        }
    }

    /// <summary>
    /// Intercepts a failure in the asynchronous result and returns an alternative fallback value or computation.
    /// </summary>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="recovery">The recovery function producing a fallback from the error.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the original result on success, or the recovered result on failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="recovery"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result or the result returned by the callback is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<Result<T>> Recover<T>(
        this ValueTask<Result<T>> resultTask, Func<Error, Result<T>> recovery, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(recovery);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var completedResult = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            return new ValueTask<Result<T>>(completedResult.Recover(recovery));
        }
        return RecoverCore(resultTask, recovery, cancellationToken);
        static async ValueTask<Result<T>> RecoverCore(ValueTask<Result<T>> t, Func<Error, Result<T>> r, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var res = await t.ConfigureAwait(false);
            res.EnsureInitialized();
            ct.ThrowIfCancellationRequested();
            return res.Recover(r);
        }
    }

    /// <summary>
    /// Intercepts a failure in the asynchronous result and returns an alternative fallback value or computation.
    /// </summary>
    /// <typeparam name="TState">The type of the state data forwarded to the delegate.</typeparam>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="state">The state data forwarded to the delegate to avoid closure allocations.</param>
    /// <param name="recovery">The recovery function producing a fallback from the state and error.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the original result on success, or the recovered result on failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="recovery"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result or the result returned by the callback is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<Result<T>> Recover<TState, T>(
        this ValueTask<Result<T>> resultTask, TState state, Func<TState, Error, Result<T>> recovery, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(recovery);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var completedResult = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            return new ValueTask<Result<T>>(completedResult.Recover(state, recovery));
        }
        return RecoverCore(resultTask, state, recovery, cancellationToken);
        static async ValueTask<Result<T>> RecoverCore(ValueTask<Result<T>> t, TState s, Func<TState, Error, Result<T>> r, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var res = await t.ConfigureAwait(false);
            res.EnsureInitialized();
            ct.ThrowIfCancellationRequested();
            return res.Recover(s, r);
        }
    }

    /// <summary>
    /// Intercepts a failure in the asynchronous result and returns an alternative fallback value or computation.
    /// </summary>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="recovery">The recovery function producing a fallback from the error.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the original result on success, or the recovered result on failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="recovery"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<Result<T>> Recover<T>(
        this ValueTask<Result<T>> resultTask, Func<Error, ValueTask<Result<T>>> recovery, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(recovery);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var result = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            result.EnsureInitialized();
            if (result.IsSuccess) return new ValueTask<Result<T>>(result);
            return recovery(result.Error);
        }
        return RecoverCore(resultTask, recovery, cancellationToken);
        static async ValueTask<Result<T>> RecoverCore(ValueTask<Result<T>> t, Func<Error, ValueTask<Result<T>>> r, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var res = await t.ConfigureAwait(false);
            res.EnsureInitialized();
            ct.ThrowIfCancellationRequested();
            if (res.IsSuccess) return res;
            return await r(res.Error).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Attempts to recover from a failure using an async recovery function with captured <typeparamref name="TState"/>, avoiding closure allocations.
    /// </summary>
    /// <typeparam name="TState">The type of the state data forwarded to the delegate.</typeparam>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="state">The state data forwarded to the delegate to avoid closure allocations.</param>
    /// <param name="recovery">The recovery function producing a fallback from the state and error.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the original result on success, or the recovered result on failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="recovery"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<Result<T>> Recover<TState, T>(
        this ValueTask<Result<T>> resultTask, TState state, Func<TState, Error, ValueTask<Result<T>>> recovery, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(recovery);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var result = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            result.EnsureInitialized();
            if (result.IsSuccess) return new ValueTask<Result<T>>(result);
            return recovery(state, result.Error);
        }
        return RecoverStateCore(resultTask, state, recovery, cancellationToken);
        static async ValueTask<Result<T>> RecoverStateCore(ValueTask<Result<T>> t, TState s, Func<TState, Error, ValueTask<Result<T>>> r, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var res = await t.ConfigureAwait(false);
            res.EnsureInitialized();
            ct.ThrowIfCancellationRequested();
            if (res.IsSuccess) return res;
            return await r(s, res.Error).ConfigureAwait(false);
        }
    }

    /// <summary>Transforms the inner error of the asynchronous result if in a failure state.</summary>
    /// <typeparam name="T">The type of the success value.</typeparam>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="mapper">The mapping function applied to the error on failure.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the original result on success, or a failure with the transformed error.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="mapper"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<Result<T>> MapError<T>(
        this ValueTask<Result<T>> resultTask, Func<Error, Error> mapper, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(mapper);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var completedResult = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            return new ValueTask<Result<T>>(completedResult.MapError(mapper));
        }
        return MapErrorCore(resultTask, mapper, cancellationToken);
        static async ValueTask<Result<T>> MapErrorCore(ValueTask<Result<T>> t, Func<Error, Error> m, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var r = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return r.MapError(m);
        }
    }

    /// <summary>Transforms the inner error of the asynchronous result if in a failure state.</summary>
    /// <typeparam name="TState">The type of the state data forwarded to the delegate.</typeparam>
    /// <typeparam name="T">The type of the success value.</typeparam>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="state">The state data forwarded to the delegate to avoid closure allocations.</param>
    /// <param name="mapper">The mapping function applied to the state and error on failure.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the original result on success, or a failure with the transformed error.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="mapper"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<Result<T>> MapError<TState, T>(
        this ValueTask<Result<T>> resultTask, TState state, Func<TState, Error, Error> mapper, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(mapper);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var completedResult = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            return new ValueTask<Result<T>>(completedResult.MapError(state, mapper));
        }
        return MapErrorCore(resultTask, state, mapper, cancellationToken);
        static async ValueTask<Result<T>> MapErrorCore(ValueTask<Result<T>> t, TState s, Func<TState, Error, Error> m, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var r = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return r.MapError(s, m);
        }
    }

    /// <summary>
    /// Executes an inspection action on the asynchronous result regardless of its success or failure state.
    /// </summary>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="action">The side-effect action to execute with the evaluated result.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the original result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="action"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<Result<T>> Inspect<T>(
        this ValueTask<Result<T>> resultTask, Action<Result<T>> action, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(action);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var completedResult = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            return new ValueTask<Result<T>>(completedResult.Inspect(action));
        }
        return InspectCore(resultTask, action, cancellationToken);
        static async ValueTask<Result<T>> InspectCore(ValueTask<Result<T>> t, Action<Result<T>> a, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var r = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return r.Inspect(a);
        }
    }

    /// <summary>
    /// Executes an inspection action on the asynchronous result regardless of its success or failure state.
    /// </summary>
    /// <typeparam name="TState">The type of the state data forwarded to the delegate.</typeparam>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="state">The state data forwarded to the delegate to avoid closure allocations.</param>
    /// <param name="action">The side-effect action to execute with the evaluated result.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the original result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="action"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<Result<T>> Inspect<TState, T>(
        this ValueTask<Result<T>> resultTask, TState state, Action<TState, Result<T>> action, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(action);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var completedResult = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            return new ValueTask<Result<T>>(completedResult.Inspect(state, action));
        }
        return InspectCore(resultTask, state, action, cancellationToken);
        static async ValueTask<Result<T>> InspectCore(ValueTask<Result<T>> t, TState s, Action<TState, Result<T>> a, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var r = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return r.Inspect(s, a);
        }
    }

    //  ValueTask<Result> (non-generic) extensions

    /// <summary>Chains an operation returning a new result on success, short-circuiting on failure.</summary>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="bind">The binding function applied to produce the next result.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the result of the binding operation.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="bind"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result or the result returned by the callback is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<Result> Bind(
        this ValueTask<Result> resultTask, Func<Result> bind, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(bind);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var completedResult = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            return new ValueTask<Result>(completedResult.Bind(bind));
        }
        return BindCore(resultTask, bind, cancellationToken);
        static async ValueTask<Result> BindCore(ValueTask<Result> t, Func<Result> b, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var r = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return r.Bind(b);
        }
    }

    /// <summary>Chains an operation returning a new result on success, short-circuiting on failure.</summary>
    /// <typeparam name="TState">The type of the state data forwarded to the delegate.</typeparam>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="state">The state data forwarded to the delegate to avoid closure allocations.</param>
    /// <param name="bind">The binding function applied to the state and result to produce the next result.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the result of the binding operation.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="bind"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result or the result returned by the callback is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<Result> Bind<TState>(
        this ValueTask<Result> resultTask, TState state, Func<TState, Result> bind, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(bind);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var completedResult = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            return new ValueTask<Result>(completedResult.Bind(state, bind));
        }
        return BindCore(resultTask, state, bind, cancellationToken);
        static async ValueTask<Result> BindCore(ValueTask<Result> t, TState s, Func<TState, Result> b, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var r = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return r.Bind(s, b);
        }
    }

    /// <summary>Chains an operation returning a new result on success, short-circuiting on failure.</summary>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="bind">The binding function applied to produce the next result.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the result of the binding operation.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="bind"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<Result> Bind(
        this ValueTask<Result> resultTask, Func<ValueTask<Result>> bind, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(bind);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var result = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            result.EnsureInitialized();
            if (result.IsFailure) return new ValueTask<Result>(result);
            return bind();
        }
        return BindCore(resultTask, bind, cancellationToken);
        static async ValueTask<Result> BindCore(ValueTask<Result> t, Func<ValueTask<Result>> b, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var r = await t.ConfigureAwait(false);
            r.EnsureInitialized();
            ct.ThrowIfCancellationRequested();
            if (r.IsFailure) return r;
            return await b().ConfigureAwait(false);
        }
    }

    /// <summary>Chains an operation returning a new result on success, short-circuiting on failure.</summary>
    /// <typeparam name="TNext">The type of the transformed value.</typeparam>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="bind">The binding function applied to produce the next result.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the bound <see cref="Result{TNext}"/> on success, or the original failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="bind"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result or the result returned by the callback is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<Result<TNext>> Bind<TNext>(
        this ValueTask<Result> resultTask, Func<Result<TNext>> bind, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(bind);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var completedResult = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            return new ValueTask<Result<TNext>>(completedResult.Bind(bind));
        }
        return BindCore(resultTask, bind, cancellationToken);
        static async ValueTask<Result<TNext>> BindCore(ValueTask<Result> t, Func<Result<TNext>> b, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var r = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return r.Bind(b);
        }
    }

    /// <summary>Chains an operation returning a new result on success, short-circuiting on failure.</summary>
    /// <typeparam name="TState">The type of the state data forwarded to the delegate.</typeparam>
    /// <typeparam name="TNext">The type of the transformed value.</typeparam>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="state">The state data forwarded to the delegate to avoid closure allocations.</param>
    /// <param name="bind">The binding function applied to the state and result to produce the next result.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the bound <see cref="Result{TNext}"/> on success, or the original failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="bind"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result or the result returned by the callback is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<Result<TNext>> Bind<TState, TNext>(
        this ValueTask<Result> resultTask, TState state, Func<TState, Result<TNext>> bind, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(bind);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var completedResult = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            return new ValueTask<Result<TNext>>(completedResult.Bind(state, bind));
        }
        return BindCore(resultTask, state, bind, cancellationToken);
        static async ValueTask<Result<TNext>> BindCore(ValueTask<Result> t, TState s, Func<TState, Result<TNext>> b, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var r = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return r.Bind(s, b);
        }
    }

    /// <summary>Chains an operation returning a new result on success, short-circuiting on failure.</summary>
    /// <typeparam name="TNext">The type of the transformed value.</typeparam>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="bind">The binding function applied to produce the next result.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the bound <see cref="Result{TNext}"/> on success, or the original failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="bind"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<Result<TNext>> Bind<TNext>(
        this ValueTask<Result> resultTask, Func<ValueTask<Result<TNext>>> bind, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(bind);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var result = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            result.EnsureInitialized();
            if (result.IsFailure) return new ValueTask<Result<TNext>>(Result.Failure<TNext>(result.Error));
            return bind();
        }
        return BindCore(resultTask, bind, cancellationToken);
        static async ValueTask<Result<TNext>> BindCore(ValueTask<Result> t, Func<ValueTask<Result<TNext>>> b, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var r = await t.ConfigureAwait(false);
            r.EnsureInitialized();
            ct.ThrowIfCancellationRequested();
            if (r.IsFailure) return Result.Failure<TNext>(r.Error);
            return await b().ConfigureAwait(false);
        }
    }

    /// <summary>
    /// If the <see cref="Result"/> is a success, invokes the async <paramref name="bind"/> delegate with a <see cref="CancellationToken"/>, returning its result. If the Result is a failure, returns the failure without invoking <paramref name="bind"/>.
    /// </summary>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="bind">The binding function applied to produce the next result.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the result of the binding operation.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="bind"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<Result> Bind(
        this ValueTask<Result> resultTask, Func<CancellationToken, ValueTask<Result>> bind, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(bind);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var result = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            result.EnsureInitialized();
            if (result.IsFailure) return new ValueTask<Result>(result);
            return bind(cancellationToken);
        }
        return BindCtCore(resultTask, bind, cancellationToken);
        static async ValueTask<Result> BindCtCore(ValueTask<Result> t, Func<CancellationToken, ValueTask<Result>> b, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var r = await t.ConfigureAwait(false);
            r.EnsureInitialized();
            ct.ThrowIfCancellationRequested();
            if (r.IsFailure) return r;
            return await b(ct).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// If the <see cref="Result"/> is a success, invokes the async <paramref name="bind"/> delegate with a <see cref="CancellationToken"/>, returning a typed Result. If the Result is a failure, returns the failure without invoking <paramref name="bind"/>.
    /// </summary>
    /// <typeparam name="TNext">The type of the transformed value.</typeparam>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="bind">The binding function applied to produce the next result.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the bound <see cref="Result{TNext}"/> on success, or the original failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="bind"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<Result<TNext>> Bind<TNext>(
        this ValueTask<Result> resultTask, Func<CancellationToken, ValueTask<Result<TNext>>> bind, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(bind);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var result = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            result.EnsureInitialized();
            if (result.IsFailure) return new ValueTask<Result<TNext>>(Result.Failure<TNext>(result.Error));
            return bind(cancellationToken);
        }
        return BindCtCore(resultTask, bind, cancellationToken);
        static async ValueTask<Result<TNext>> BindCtCore(ValueTask<Result> t, Func<CancellationToken, ValueTask<Result<TNext>>> b, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var r = await t.ConfigureAwait(false);
            r.EnsureInitialized();
            ct.ThrowIfCancellationRequested();
            if (r.IsFailure) return Result.Failure<TNext>(r.Error);
            return await b(ct).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Projects a successful <see cref="Result"/> into a <see cref="Result{TNext}"/> by executing an async <paramref name="mapper"/> that receives a <see cref="CancellationToken"/>. If the Result is a failure, returns a failure without invoking <paramref name="mapper"/>.
    /// </summary>
    /// <typeparam name="TNext">The type of the transformed value.</typeparam>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="mapper">The mapping function producing a new value on success.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains a <see cref="Result{TNext}"/> with the mapped value on success, or the original failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="mapper"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<Result<TNext>> Map<TNext>(
        this ValueTask<Result> resultTask, Func<CancellationToken, ValueTask<TNext>> mapper, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(mapper);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var result = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            result.EnsureInitialized();
            if (result.IsFailure) return new ValueTask<Result<TNext>>(Result.Failure<TNext>(result.Error));
            return MapCtAsyncCore(mapper(cancellationToken));
        }
        return MapCtFullAsync(resultTask, mapper, cancellationToken);
        static async ValueTask<Result<TNext>> MapCtAsyncCore(ValueTask<TNext> mapTask)
        {
            return Result.Success(await mapTask.ConfigureAwait(false));
        }
        static async ValueTask<Result<TNext>> MapCtFullAsync(ValueTask<Result> t, Func<CancellationToken, ValueTask<TNext>> m, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var r = await t.ConfigureAwait(false);
            r.EnsureInitialized();
            ct.ThrowIfCancellationRequested();
            if (r.IsFailure) return Result.Failure<TNext>(r.Error);
            return Result.Success(await m(ct).ConfigureAwait(false));
        }
    }

    /// <summary>
    /// Matches the asynchronous result, executing the appropriate projection function based on the outcome.
    /// </summary>
    /// <typeparam name="TOut">The type of the value produced by the projection.</typeparam>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="onSuccess">The function invoked when the result is successful.</param>
    /// <param name="onFailure">The function invoked when the result is a failure.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the value produced by the invoked branch.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="onSuccess"/> or <paramref name="onFailure"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    public static ValueTask<TOut> Match<TOut>(
        this ValueTask<Result> resultTask,
        Func<TOut> onSuccess, Func<Error, TOut> onFailure)
        => Match(resultTask, onSuccess, onFailure, CancellationToken.None);

    /// <summary>
    /// Matches the asynchronous result, executing the appropriate projection function based on the outcome.
    /// </summary>
    /// <typeparam name="TOut">The type of the value produced by the projection.</typeparam>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="onSuccess">The function invoked when the result is successful.</param>
    /// <param name="onFailure">The function invoked when the result is a failure.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the value produced by the invoked branch.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="onSuccess"/> or <paramref name="onFailure"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<TOut> Match<TOut>(
        this ValueTask<Result> resultTask,
        Func<TOut> onSuccess, Func<Error, TOut> onFailure, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(onSuccess);
        ArgumentNullException.ThrowIfNull(onFailure);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var completedResult = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            return new ValueTask<TOut>(completedResult.Match(onSuccess, onFailure));
        }
        return MatchCore(resultTask, onSuccess, onFailure, cancellationToken);
        static async ValueTask<TOut> MatchCore(ValueTask<Result> t, Func<TOut> s, Func<Error, TOut> f, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var r = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return r.Match(s, f);
        }
    }

    /// <summary>
    /// Matches the asynchronous result, executing the appropriate projection function based on the outcome.
    /// </summary>
    /// <typeparam name="TState">The type of the state data forwarded to the delegate.</typeparam>
    /// <typeparam name="TOut">The type of the value produced by the projection.</typeparam>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="state">The state data forwarded to the delegate to avoid closure allocations.</param>
    /// <param name="onSuccess">The function invoked with the state and success value when the result is successful.</param>
    /// <param name="onFailure">The function invoked with the state and error when the result is a failure.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the value produced by the invoked branch.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="onSuccess"/> or <paramref name="onFailure"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    public static ValueTask<TOut> Match<TState, TOut>(
        this ValueTask<Result> resultTask, TState state,
        Func<TState, TOut> onSuccess, Func<TState, Error, TOut> onFailure)
        => Match(resultTask, state, onSuccess, onFailure, CancellationToken.None);

    /// <summary>
    /// Matches the asynchronous result, executing the appropriate projection function based on the outcome.
    /// </summary>
    /// <typeparam name="TState">The type of the state data forwarded to the delegate.</typeparam>
    /// <typeparam name="TOut">The type of the value produced by the projection.</typeparam>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="state">The state data forwarded to the delegate to avoid closure allocations.</param>
    /// <param name="onSuccess">The function invoked with the state and success value when the result is successful.</param>
    /// <param name="onFailure">The function invoked with the state and error when the result is a failure.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the value produced by the invoked branch.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="onSuccess"/> or <paramref name="onFailure"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<TOut> Match<TState, TOut>(
        this ValueTask<Result> resultTask, TState state,
        Func<TState, TOut> onSuccess, Func<TState, Error, TOut> onFailure, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(onSuccess);
        ArgumentNullException.ThrowIfNull(onFailure);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var completedResult = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            return new ValueTask<TOut>(completedResult.Match(state, onSuccess, onFailure));
        }
        return MatchCore(resultTask, state, onSuccess, onFailure, cancellationToken);
        static async ValueTask<TOut> MatchCore(ValueTask<Result> t, TState st, Func<TState, TOut> s, Func<TState, Error, TOut> f, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var r = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return r.Match(st, s, f);
        }
    }

    /// <summary>Executes an action based on whether the asynchronous result succeeded or failed.</summary>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="onSuccess">The action executed when the result is successful.</param>
    /// <param name="onFailure">The action executed when the result is a failure.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask"/> representing the asynchronous (or synchronously completed) operation.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="onSuccess"/> or <paramref name="onFailure"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask Execute(
        this ValueTask<Result> resultTask,
        Action onSuccess, Action<Error> onFailure, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(onSuccess);
        ArgumentNullException.ThrowIfNull(onFailure);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var completedResult = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            completedResult.Execute(onSuccess, onFailure);
            return default;
        }
        return ExecuteCore(resultTask, onSuccess, onFailure, cancellationToken);
        static async ValueTask ExecuteCore(ValueTask<Result> t, Action s, Action<Error> f, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var r = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            r.Execute(s, f);
        }
    }

    /// <summary>Executes an action based on whether the asynchronous result succeeded or failed.</summary>
    /// <typeparam name="TState">The type of the state data forwarded to the delegate.</typeparam>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="state">The state data forwarded to the delegate to avoid closure allocations.</param>
    /// <param name="onSuccess">The action executed with the state and success value when the result is successful.</param>
    /// <param name="onFailure">The action executed with the state and error when the result is a failure.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask"/> representing the asynchronous (or synchronously completed) operation.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="onSuccess"/> or <paramref name="onFailure"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask Execute<TState>(
        this ValueTask<Result> resultTask, TState state,
        Action<TState> onSuccess, Action<TState, Error> onFailure, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(onSuccess);
        ArgumentNullException.ThrowIfNull(onFailure);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var completedResult = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            completedResult.Execute(state, onSuccess, onFailure);
            return default;
        }
        return ExecuteCore(resultTask, state, onSuccess, onFailure, cancellationToken);
        static async ValueTask ExecuteCore(ValueTask<Result> t, TState st, Action<TState> s, Action<TState, Error> f, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var r = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            r.Execute(st, s, f);
        }
    }

    /// <summary>Executes a side-effect action if the asynchronous result is in a success state.</summary>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="onSuccess">The action executed when the result is successful.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the original result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="onSuccess"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<Result> TapOnSuccess(
        this ValueTask<Result> resultTask, Action onSuccess, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(onSuccess);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var completedResult = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            return new ValueTask<Result>(completedResult.TapOnSuccess(onSuccess));
        }
        return TapCore(resultTask, onSuccess, cancellationToken);
        static async ValueTask<Result> TapCore(ValueTask<Result> t, Action a, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var r = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return r.TapOnSuccess(a);
        }
    }

    /// <summary>Executes a side-effect action if the asynchronous result is in a success state.</summary>
    /// <typeparam name="TState">The type of the state data forwarded to the delegate.</typeparam>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="state">The state data forwarded to the delegate to avoid closure allocations.</param>
    /// <param name="onSuccess">The action executed with the state when the result is successful.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the original result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="onSuccess"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<Result> TapOnSuccess<TState>(
        this ValueTask<Result> resultTask, TState state, Action<TState> onSuccess, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(onSuccess);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var completedResult = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            return new ValueTask<Result>(completedResult.TapOnSuccess(state, onSuccess));
        }
        return TapCore(resultTask, state, onSuccess, cancellationToken);
        static async ValueTask<Result> TapCore(ValueTask<Result> t, TState s, Action<TState> a, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var r = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return r.TapOnSuccess(s, a);
        }
    }

    /// <summary>Executes a side-effect action if the asynchronous result is in a success state.</summary>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="onSuccess">The action executed when the result is successful.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the original result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="onSuccess"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<Result> TapOnSuccess(
        this ValueTask<Result> resultTask, Func<ValueTask> onSuccess, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(onSuccess);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var result = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            result.EnsureInitialized();
            if (result.IsFailure) return new ValueTask<Result>(result);
            return AwaitTapValue(onSuccess(), result, cancellationToken);
        }
        return TapCore(resultTask, onSuccess, cancellationToken);
        static async ValueTask<Result> AwaitTapValue(ValueTask v, Result r, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(v, ct);
            await v.ConfigureAwait(false);
            return r;
        }
        static async ValueTask<Result> TapCore(ValueTask<Result> t, Func<ValueTask> a, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var r = await t.ConfigureAwait(false);
            r.EnsureInitialized();
            ct.ThrowIfCancellationRequested();
            if (r.IsSuccess) await a().ConfigureAwait(false);
            return r;
        }
    }

    /// <summary>Executes a side-effect action if the asynchronous result is in a failure state.</summary>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="onFailure">The action executed when the result is a failure.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the original result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="onFailure"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<Result> TapOnFailure(
        this ValueTask<Result> resultTask, Action<Error> onFailure, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(onFailure);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var completedResult = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            return new ValueTask<Result>(completedResult.TapOnFailure(onFailure));
        }
        return TapOnFailureCore(resultTask, onFailure, cancellationToken);
        static async ValueTask<Result> TapOnFailureCore(ValueTask<Result> t, Action<Error> a, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var r = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return r.TapOnFailure(a);
        }
    }


    /// <summary>Executes a side-effect action if the asynchronous result is in a failure state.</summary>
    /// <typeparam name="TState">The type of the state data forwarded to the delegate.</typeparam>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="state">The state data forwarded to the delegate to avoid closure allocations.</param>
    /// <param name="onFailure">The action executed with the state and error when the result is a failure.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the original result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="onFailure"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<Result> TapOnFailure<TState>(
        this ValueTask<Result> resultTask, TState state, Action<TState, Error> onFailure, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(onFailure);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var completedResult = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            return new ValueTask<Result>(completedResult.TapOnFailure(state, onFailure));
        }
        return TapOnFailureCore(resultTask, state, onFailure, cancellationToken);
        static async ValueTask<Result> TapOnFailureCore(ValueTask<Result> t, TState s, Action<TState, Error> a, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var r = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return r.TapOnFailure(s, a);
        }
    }


    /// <summary>Executes a side-effect action if the asynchronous result is in a failure state.</summary>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="onFailure">The action executed when the result is a failure.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the original result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="onFailure"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<Result> TapOnFailure(
        this ValueTask<Result> resultTask, Func<Error, ValueTask> onFailure, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(onFailure);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var result = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            result.EnsureInitialized();
            if (result.IsSuccess) return new ValueTask<Result>(result);
            return AwaitTapOnFailureValue(onFailure(result.Error), result, cancellationToken);
        }
        return TapOnFailureCore(resultTask, onFailure, cancellationToken);
        static async ValueTask<Result> AwaitTapOnFailureValue(ValueTask v, Result r, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(v, ct);
            await v.ConfigureAwait(false);
            return r;
        }
        static async ValueTask<Result> TapOnFailureCore(ValueTask<Result> t, Func<Error, ValueTask> a, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var r = await t.ConfigureAwait(false);
            r.EnsureInitialized();
            ct.ThrowIfCancellationRequested();
            if (r.IsFailure) await a(r.Error).ConfigureAwait(false);
            return r;
        }
    }


    /// <summary>
    /// Asserts a predicate against the asynchronous result, converting to a failure if the predicate evaluates to <see langword="false"/>.
    /// </summary>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="predicate">The condition to assert against the successful result.</param>
    /// <param name="error">The error to return if the predicate evaluates to <see langword="false"/>.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the original result if the predicate is satisfied, or a failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="predicate"/> or <paramref name="error"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<Result> Ensure(
        this ValueTask<Result> resultTask, Func<bool> predicate, Error error, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var completedResult = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            return new ValueTask<Result>(completedResult.Ensure(predicate, error));
        }
        return EnsureCore(resultTask, predicate, error, cancellationToken);
        static async ValueTask<Result> EnsureCore(ValueTask<Result> t, Func<bool> p, Error e, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var r = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return r.Ensure(p, e);
        }
    }

    /// <summary>
    /// Asserts a predicate against the asynchronous result, converting to a failure if the predicate evaluates to <see langword="false"/>.
    /// </summary>
    /// <typeparam name="TState">The type of the state data forwarded to the delegate.</typeparam>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="state">The state data forwarded to the delegate to avoid closure allocations.</param>
    /// <param name="predicate">The condition to assert against the state and success value.</param>
    /// <param name="error">The error to return if the predicate evaluates to <see langword="false"/>.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the original result if the predicate is satisfied, or a failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="predicate"/> or <paramref name="error"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<Result> Ensure<TState>(
        this ValueTask<Result> resultTask, TState state, Func<TState, bool> predicate, Error error, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var completedResult = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            return new ValueTask<Result>(completedResult.Ensure(state, predicate, error));
        }
        return EnsureCore(resultTask, state, predicate, error, cancellationToken);
        static async ValueTask<Result> EnsureCore(ValueTask<Result> t, TState s, Func<TState, bool> p, Error e, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var r = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return r.Ensure(s, p, e);
        }
    }

    /// <summary>Transforms the inner error of the asynchronous result if in a failure state.</summary>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="mapper">The mapping function applied to the error on failure.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the original result on success, or a failure with the transformed error.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="mapper"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<Result> MapError(
        this ValueTask<Result> resultTask, Func<Error, Error> mapper, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(mapper);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var completedResult = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            return new ValueTask<Result>(completedResult.MapError(mapper));
        }
        return MapErrorCore(resultTask, mapper, cancellationToken);
        static async ValueTask<Result> MapErrorCore(ValueTask<Result> t, Func<Error, Error> m, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var r = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return r.MapError(m);
        }
    }

    /// <summary>Transforms the inner error of the asynchronous result if in a failure state.</summary>
    /// <typeparam name="TState">The type of the state data forwarded to the delegate.</typeparam>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="state">The state data forwarded to the delegate to avoid closure allocations.</param>
    /// <param name="mapper">The mapping function applied to the state and error on failure.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the original result on success, or a failure with the transformed error.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="mapper"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<Result> MapError<TState>(
        this ValueTask<Result> resultTask, TState state, Func<TState, Error, Error> mapper, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(mapper);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var completedResult = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            return new ValueTask<Result>(completedResult.MapError(state, mapper));
        }
        return MapErrorCore(resultTask, state, mapper, cancellationToken);
        static async ValueTask<Result> MapErrorCore(ValueTask<Result> t, TState s, Func<TState, Error, Error> m, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var r = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return r.MapError(s, m);
        }
    }

    /// <summary>
    /// Executes an inspection action on the asynchronous result regardless of its success or failure state.
    /// </summary>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="action">The side-effect action to execute with the evaluated result.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the original result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="action"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<Result> Inspect(
        this ValueTask<Result> resultTask, Action<Result> action, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(action);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var completedResult = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            return new ValueTask<Result>(completedResult.Inspect(action));
        }
        return InspectCore(resultTask, action, cancellationToken);
        static async ValueTask<Result> InspectCore(ValueTask<Result> t, Action<Result> a, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var r = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return r.Inspect(a);
        }
    }

    /// <summary>
    /// Executes an inspection action on the asynchronous result regardless of its success or failure state.
    /// </summary>
    /// <typeparam name="TState">The type of the state data forwarded to the delegate.</typeparam>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="state">The state data forwarded to the delegate to avoid closure allocations.</param>
    /// <param name="action">The side-effect action to execute with the evaluated result.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the original result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="action"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<Result> Inspect<TState>(
        this ValueTask<Result> resultTask, TState state, Action<TState, Result> action, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(action);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var completedResult = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            return new ValueTask<Result>(completedResult.Inspect(state, action));
        }
        return InspectCore(resultTask, state, action, cancellationToken);
        static async ValueTask<Result> InspectCore(ValueTask<Result> t, TState s, Action<TState, Result> a, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var r = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return r.Inspect(s, a);
        }
    }


    /// <summary>
    /// Projects a successful <see cref="Result"/> into a <see cref="Result{TNext}"/> by executing <paramref name="mapper"/> on success. If the Result is a failure, returns a failure without invoking <paramref name="mapper"/>.
    /// </summary>
    /// <typeparam name="TNext">The type of the transformed value.</typeparam>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="mapper">The mapping function producing a new value on success.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains a <see cref="Result{TNext}"/> with the mapped value on success, or the original failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="mapper"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<Result<TNext>> Map<TNext>(
        this ValueTask<Result> resultTask, Func<TNext> mapper, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(mapper);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var completedResult = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            return new ValueTask<Result<TNext>>(completedResult.Map(mapper));
        }
        return MapCore(resultTask, mapper, cancellationToken);
        static async ValueTask<Result<TNext>> MapCore(ValueTask<Result> t, Func<TNext> m, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var r = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return r.Map(m);
        }
    }

    /// <summary>
    /// Projects a successful <see cref="Result"/> into a <see cref="Result{TNext}"/> using a state argument to avoid closure allocations.
    /// </summary>
    /// <typeparam name="TState">The type of the state data forwarded to the delegate.</typeparam>
    /// <typeparam name="TNext">The type of the transformed value.</typeparam>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="state">The state data forwarded to the delegate to avoid closure allocations.</param>
    /// <param name="mapper">The mapping function applied to the state to produce a new value.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains a <see cref="Result{TNext}"/> with the mapped value on success, or the original failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="mapper"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<Result<TNext>> Map<TState, TNext>(
        this ValueTask<Result> resultTask, TState state, Func<TState, TNext> mapper, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(mapper);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var completedResult = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            return new ValueTask<Result<TNext>>(completedResult.Map(state, mapper));
        }
        return MapStateCore(resultTask, state, mapper, cancellationToken);
        static async ValueTask<Result<TNext>> MapStateCore(ValueTask<Result> t, TState s, Func<TState, TNext> m, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var r = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return r.Map(s, m);
        }
    }


    /// <summary>
    /// If the <see cref="Result"/> is a failure, invokes <paramref name="recovery"/> to attempt a corrective result. If the Result is a success, returns it unchanged.
    /// </summary>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="recovery">The recovery function producing a fallback from the error.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains a successful result, or the recovered result on failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="recovery"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result or the result returned by the callback is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<Result> Recover(
        this ValueTask<Result> resultTask, Func<Error, Result> recovery, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(recovery);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var completedResult = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            return new ValueTask<Result>(completedResult.Recover(recovery));
        }
        return RecoverCore(resultTask, recovery, cancellationToken);
        static async ValueTask<Result> RecoverCore(ValueTask<Result> t, Func<Error, Result> r, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var res = await t.ConfigureAwait(false);
            res.EnsureInitialized();
            ct.ThrowIfCancellationRequested();
            return res.Recover(r);
        }
    }

    /// <summary>
    /// If the <see cref="Result"/> is a failure, invokes <paramref name="recovery"/> with state to attempt a corrective result.
    /// </summary>
    /// <typeparam name="TState">The type of the state data forwarded to the delegate.</typeparam>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="state">The state data forwarded to the delegate to avoid closure allocations.</param>
    /// <param name="recovery">The recovery function producing a fallback from the state and error.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains a successful result, or the recovered result on failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="recovery"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result or the result returned by the callback is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<Result> Recover<TState>(
        this ValueTask<Result> resultTask, TState state, Func<TState, Error, Result> recovery, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(recovery);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var completedResult = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            return new ValueTask<Result>(completedResult.Recover(state, recovery));
        }
        return RecoverStateCore(resultTask, state, recovery, cancellationToken);
        static async ValueTask<Result> RecoverStateCore(ValueTask<Result> t, TState s, Func<TState, Error, Result> r, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var res = await t.ConfigureAwait(false);
            res.EnsureInitialized();
            ct.ThrowIfCancellationRequested();
            return res.Recover(s, r);
        }
    }

    /// <summary>
    /// If the <see cref="Result"/> is a failure, invokes the async <paramref name="recovery"/> delegate to attempt a corrective result.
    /// </summary>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="recovery">The recovery function producing a fallback from the error.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains a successful result, or the recovered result on failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="recovery"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<Result> Recover(
        this ValueTask<Result> resultTask, Func<Error, ValueTask<Result>> recovery, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(recovery);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var result = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            result.EnsureInitialized();
            if (result.IsSuccess) return new ValueTask<Result>(result);
            return recovery(result.Error);
        }
        return RecoverAsyncCore(resultTask, recovery, cancellationToken);
        static async ValueTask<Result> RecoverAsyncCore(ValueTask<Result> t, Func<Error, ValueTask<Result>> r, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var res = await t.ConfigureAwait(false);
            res.EnsureInitialized();
            ct.ThrowIfCancellationRequested();
            if (res.IsSuccess) return res;
            return await r(res.Error).ConfigureAwait(false);
        }
    }


    /// <summary>
    /// Maps a failure error into <typeparamref name="TOut"/> using <paramref name="onFailure"/>, or returns <paramref name="successDefault"/> when the result is successful. Async overload for <c>ValueTask&lt;Result&gt;</c> pipelines.
    /// </summary>
    /// <typeparam name="TOut">The type of the value produced by the projection.</typeparam>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="onFailure">The function applied to the error to produce a fallback value on failure.</param>
    /// <param name="successDefault">The default value to return when the result is successful.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the mapped failure value, or the default value on success.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="onFailure"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<TOut> MapFailure<TOut>(
        this ValueTask<Result> resultTask, Func<Error, TOut> onFailure, TOut successDefault, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(onFailure);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var completedResult = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            return new ValueTask<TOut>(completedResult.MapFailure(onFailure, successDefault));
        }
        return MapFailureCore(resultTask, onFailure, successDefault, cancellationToken);
        static async ValueTask<TOut> MapFailureCore(ValueTask<Result> t, Func<Error, TOut> f, TOut def, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var r = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return r.MapFailure(f, def);
        }
    }

    /// <summary>
    /// Maps a failure error into <typeparamref name="TOut"/> using captured state to avoid closure allocations. Async overload for <c>ValueTask&lt;Result&gt;</c> pipelines.
    /// </summary>
    /// <typeparam name="TState">The type of the state data forwarded to the delegate.</typeparam>
    /// <typeparam name="TOut">The type of the value produced by the projection.</typeparam>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="state">The state data forwarded to the delegate to avoid closure allocations.</param>
    /// <param name="onFailure">The function applied to the state and error to produce a fallback value on failure.</param>
    /// <param name="successDefault">The default value to return when the result is successful.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the mapped failure value, or the default value on success.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="onFailure"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<TOut> MapFailure<TState, TOut>(
        this ValueTask<Result> resultTask, TState state, Func<TState, Error, TOut> onFailure, TOut successDefault, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(onFailure);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var completedResult = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            return new ValueTask<TOut>(completedResult.MapFailure(state, onFailure, successDefault));
        }
        return MapFailureCore(resultTask, state, onFailure, successDefault, cancellationToken);
        static async ValueTask<TOut> MapFailureCore(ValueTask<Result> t, TState s, Func<TState, Error, TOut> f, TOut def, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var r = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return r.MapFailure(s, f, def);
        }
    }


    /// <summary>
    /// Maps a failure error into <typeparamref name="TOut"/> using <paramref name="onFailure"/>, or returns <paramref name="successDefault"/> when the result is successful. Async overload for <c>ValueTask&lt;Result&lt;T&gt;&gt;</c> pipelines.
    /// </summary>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <typeparam name="TOut">The type of the value produced by the projection.</typeparam>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="onFailure">The function applied to the error to produce a fallback value on failure.</param>
    /// <param name="successDefault">The default value to return when the result is successful.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the mapped failure value, or the default value on success.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="onFailure"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<TOut> MapFailure<T, TOut>(
        this ValueTask<Result<T>> resultTask, Func<Error, TOut> onFailure, TOut successDefault, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(onFailure);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var completedResult = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            return new ValueTask<TOut>(completedResult.MapFailure(onFailure, successDefault));
        }
        return MapFailureCore(resultTask, onFailure, successDefault, cancellationToken);
        static async ValueTask<TOut> MapFailureCore(ValueTask<Result<T>> t, Func<Error, TOut> f, TOut def, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var r = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return r.MapFailure(f, def);
        }
    }

    /// <summary>
    /// Maps a failure error into <typeparamref name="TOut"/> using captured state to avoid closure allocations. Async overload for <c>ValueTask&lt;Result&lt;T&gt;&gt;</c> pipelines.
    /// </summary>
    /// <typeparam name="TState">The type of the state data forwarded to the delegate.</typeparam>
    /// <typeparam name="T">The type of the source result value.</typeparam>
    /// <typeparam name="TOut">The type of the value produced by the projection.</typeparam>
    /// <param name="resultTask">The value task containing the source result.</param>
    /// <param name="state">The state data forwarded to the delegate to avoid closure allocations.</param>
    /// <param name="onFailure">The function applied to the state and error to produce a fallback value on failure.</param>
    /// <param name="successDefault">The default value to return when the result is successful.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the asynchronous operation.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the mapped failure value, or the default value on success.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="onFailure"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> has had cancellation requested.</exception>
    public static ValueTask<TOut> MapFailure<TState, T, TOut>(
        this ValueTask<Result<T>> resultTask, TState state, Func<TState, Error, TOut> onFailure, TOut successDefault, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(onFailure);
        // Stryker disable once Boolean : Equivalent fast-path check; async core produces identical result
        if (resultTask.IsCompletedSuccessfully)
        {
            var completedResult = resultTask.Result;
            cancellationToken.ThrowIfCancellationRequested();
            return new ValueTask<TOut>(completedResult.MapFailure(state, onFailure, successDefault));
        }
        return MapFailureCore(resultTask, state, onFailure, successDefault, cancellationToken);
        static async ValueTask<TOut> MapFailureCore(ValueTask<Result<T>> t, TState s, Func<TState, Error, TOut> f, TOut def, CancellationToken ct)
        {
            ThrowIfCancellationRequestedObserving(t, ct);
            var r = await t.ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return r.MapFailure(s, f, def);
        }
    }
}
