// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Diagnostics.Contracts;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace EricksonLopez.Result.Generic;

/// <summary>
/// Represents a result of an operation that can succeed with a typed value <typeparamref name="TValue"/>
/// or fail with a strongly-typed domain error <typeparamref name="TError"/>.
/// </summary>
/// <typeparam name="TValue">The success value type.</typeparam>
/// <typeparam name="TError">The strongly-typed error type.</typeparam>
/// <remarks>
/// An uninitialized <c>default(Result&lt;TValue, TError&gt;)</c> has both <see cref="IsSuccess"/> and
/// <see cref="IsFailure"/> equal to <see langword="false"/> and <see cref="IsUninitialized"/> equal to
/// <see langword="true"/>. Monadic operations and <see cref="Value"/> / <see cref="Error"/> throw
/// <see cref="InvalidOperationException"/> on uninitialized instances; always construct instances via
/// <see cref="Success(TValue)"/> or <see cref="Failure(TError)"/>.
/// </remarks>
[StructLayout(LayoutKind.Auto)]
public readonly struct Result<TValue, TError> : IEquatable<Result<TValue, TError>>
    where TError : class
{
    private enum State : byte
    {
        Uninitialized = 0,
        Success = 1,
        Failure = 2
    }

    private readonly State _state;
    private readonly TValue _value;
    private readonly TError? _error;

    /// <summary>Gets a value indicating whether the operation succeeded.</summary>
    public bool IsSuccess => _state == State.Success;

    /// <summary>Gets a value indicating whether the operation failed.</summary>
    public bool IsFailure => _state == State.Failure;

    /// <summary>Gets a value indicating whether the struct is an uninitialized default value.</summary>
    public bool IsUninitialized => _state == State.Uninitialized;

    /// <summary>Gets the success value.</summary>
    /// <exception cref="InvalidOperationException">The result is a failure or uninitialized <see langword="default"/> value.</exception>
    public TValue Value
    {
        get
        {
            if (_state == State.Success)
                return _value!;
            if (_state == State.Failure)
                throw new InvalidOperationException($"Cannot access Value on a failure result. Error: {_error}");
            throw new InvalidOperationException("Cannot access Value on an uninitialized default Result<TValue, TError>.");
        }
    }

    /// <summary>Gets the strongly-typed failure error.</summary>
    /// <exception cref="InvalidOperationException">The result is a success or uninitialized <see langword="default"/> value.</exception>
    public TError Error
    {
        get
        {
            if (_state == State.Failure)
                return _error!;
            if (_state == State.Success)
                throw new InvalidOperationException("Cannot access Error on a success result.");
            throw new InvalidOperationException("Cannot access Error on an uninitialized default Result<TValue, TError>.");
        }
    }

    private Result(TValue value)
    {
        _state = State.Success;
        _value = value;
        _error = null;
    }

    private Result(TError error)
    {
        ArgumentNullException.ThrowIfNull(error);
        _state = State.Failure;
        _value = default!;
        _error = error;
    }

    /// <summary>Creates a successful result containing <paramref name="value"/>.</summary>
    /// <param name="value">The success value to wrap.</param>
    /// <returns>A successful <see cref="Result{TValue, TError}"/> wrapping <paramref name="value"/>.</returns>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Result<TValue, TError> Success(TValue value) => new(value);

    /// <summary>Creates a failure result containing <paramref name="error"/>.</summary>
    /// <param name="error">The strongly-typed error describing the failure.</param>
    /// <returns>A failed <see cref="Result{TValue, TError}"/> associated with <paramref name="error"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="error"/> is <see langword="null"/>.</exception>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Result<TValue, TError> Failure(TError error) => new(error);

    /// <summary>Attempts to retrieve the success value.</summary>
    /// <param name="value">When this method returns <see langword="true"/>, contains the success value; otherwise, the default value for <typeparamref name="TValue"/>.</param>
    /// <returns><see langword="true"/> if the result is successful; otherwise, <see langword="false"/>.</returns>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryGetValue([MaybeNullWhen(false)] out TValue value)
    {
        value = _value;
        return _state == State.Success;
    }

    /// <summary>Attempts to retrieve the failure error.</summary>
    /// <param name="error">When this method returns <see langword="true"/>, contains the failure error; otherwise, <see langword="null"/>.</param>
    /// <returns><see langword="true"/> if the result is a failure; otherwise, <see langword="false"/>.</returns>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryGetError([MaybeNullWhen(false)] out TError error)
    {
        error = _error;
        return _state == State.Failure;
    }

    /// <summary>Returns the success value if successful; otherwise returns <paramref name="defaultValue"/>.</summary>
    /// <param name="defaultValue">The fallback value to return when the result is a failure or uninitialized.</param>
    /// <returns>The success value when successful; otherwise, <paramref name="defaultValue"/>.</returns>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TValue GetValueOrDefault(TValue defaultValue = default!)
        => _state == State.Success ? _value! : defaultValue;

    /// <summary>Returns the success value if successful; otherwise invokes <paramref name="fallback"/> with the failure error.</summary>
    /// <param name="fallback">The function that computes a fallback value from the failure error.</param>
    /// <returns>The success value when successful; otherwise, the value produced by <paramref name="fallback"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="fallback"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The result is an uninitialized <see langword="default"/> value.</exception>
    [Pure]
    public TValue GetValueOrFallback(Func<TError, TValue> fallback)
    {
        ArgumentNullException.ThrowIfNull(fallback);
        ThrowIfUninitialized("Cannot access fallback value on an uninitialized default Result<TValue, TError>.");
        return _state == State.Success ? _value! : fallback(_error!);
    }

    /// <summary>Returns the success value if successful; otherwise invokes <paramref name="fallback"/> with closure-free <paramref name="state"/>.</summary>
    /// <typeparam name="TState">The type of the state value passed to <paramref name="fallback"/>.</typeparam>
    /// <param name="state">The state value forwarded to <paramref name="fallback"/> to avoid closure allocations.</param>
    /// <param name="fallback">The function that computes a fallback value from <paramref name="state"/> and the failure error.</param>
    /// <returns>The success value when successful; otherwise, the value produced by <paramref name="fallback"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="fallback"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The result is an uninitialized <see langword="default"/> value.</exception>
    [Pure]
    public TValue GetValueOrFallback<TState>(TState state, Func<TState, TError, TValue> fallback)
    {
        ArgumentNullException.ThrowIfNull(fallback);
        ThrowIfUninitialized("Cannot access fallback value on an uninitialized default Result<TValue, TError>.");
        return _state == State.Success ? _value! : fallback(state, _error!);
    }

    /// <summary>Projects the success value using <paramref name="mapper"/>.</summary>
    /// <typeparam name="TNext">The projected value type.</typeparam>
    /// <param name="mapper">The transformation function applied to the success value.</param>
    /// <returns>A new <see cref="Result{TNext, TError}"/> containing the mapped value on success, or the original error on failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="mapper"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The result is an uninitialized <see langword="default"/> value.</exception>
    [Pure]
    public Result<TNext, TError> Map<TNext>(Func<TValue, TNext> mapper)
    {
        ArgumentNullException.ThrowIfNull(mapper);
        ThrowIfUninitialized("Cannot map on an uninitialized default Result<TValue, TError>.");
        return _state == State.Success ? Result<TNext, TError>.Success(mapper(_value!)) : Result<TNext, TError>.Failure(_error!);
    }

    /// <summary>Projects the success value with closure-free <paramref name="state"/>.</summary>
    /// <typeparam name="TState">The type of the state value passed to <paramref name="mapper"/>.</typeparam>
    /// <typeparam name="TNext">The projected value type.</typeparam>
    /// <param name="state">The state value forwarded to <paramref name="mapper"/> to avoid closure allocations.</param>
    /// <param name="mapper">The transformation function applied to <paramref name="state"/> and the success value.</param>
    /// <returns>A new <see cref="Result{TNext, TError}"/> containing the mapped value on success, or the original error on failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="mapper"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The result is an uninitialized <see langword="default"/> value.</exception>
    [Pure]
    public Result<TNext, TError> Map<TState, TNext>(TState state, Func<TState, TValue, TNext> mapper)
    {
        ArgumentNullException.ThrowIfNull(mapper);
        ThrowIfUninitialized("Cannot map on an uninitialized default Result<TValue, TError>.");
        return _state == State.Success ? Result<TNext, TError>.Success(mapper(state, _value!)) : Result<TNext, TError>.Failure(_error!);
    }

    /// <summary>Projects the error type using <paramref name="errorMapper"/>.</summary>
    /// <typeparam name="TNextError">The target strongly-typed error class.</typeparam>
    /// <param name="errorMapper">The function that maps the current error to <typeparamref name="TNextError"/>.</param>
    /// <returns>A new <see cref="Result{TValue, TNextError}"/> preserving the success value or containing the mapped error on failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="errorMapper"/> is <see langword="null"/> or returns <see langword="null"/> on a failed result.</exception>
    /// <exception cref="InvalidOperationException">The result is an uninitialized <see langword="default"/> value.</exception>
    [Pure]
    public Result<TValue, TNextError> MapError<TNextError>(Func<TError, TNextError> errorMapper)
        where TNextError : class
    {
        ArgumentNullException.ThrowIfNull(errorMapper);
        ThrowIfUninitialized("Cannot map error on an uninitialized default Result<TValue, TError>.");
        return _state == State.Success ? Result<TValue, TNextError>.Success(_value!) : Result<TValue, TNextError>.Failure(errorMapper(_error!));
    }

    /// <summary>Projects the error type with closure-free <paramref name="state"/>.</summary>
    /// <typeparam name="TState">The type of the state value passed to <paramref name="errorMapper"/>.</typeparam>
    /// <typeparam name="TNextError">The target strongly-typed error class.</typeparam>
    /// <param name="state">The state value forwarded to <paramref name="errorMapper"/> to avoid closure allocations.</param>
    /// <param name="errorMapper">The function that maps <paramref name="state"/> and the current error to <typeparamref name="TNextError"/>.</param>
    /// <returns>A new <see cref="Result{TValue, TNextError}"/> preserving the success value or containing the mapped error on failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="errorMapper"/> is <see langword="null"/> or returns <see langword="null"/> on a failed result.</exception>
    /// <exception cref="InvalidOperationException">The result is an uninitialized <see langword="default"/> value.</exception>
    [Pure]
    public Result<TValue, TNextError> MapError<TState, TNextError>(TState state, Func<TState, TError, TNextError> errorMapper)
        where TNextError : class
    {
        ArgumentNullException.ThrowIfNull(errorMapper);
        ThrowIfUninitialized("Cannot map error on an uninitialized default Result<TValue, TError>.");
        return _state == State.Success ? Result<TValue, TNextError>.Success(_value!) : Result<TValue, TNextError>.Failure(errorMapper(state, _error!));
    }

    /// <summary>Binds the success value to a new <see cref="Result{TNext, TError}"/>.</summary>
    /// <typeparam name="TNext">The value type of the bound result.</typeparam>
    /// <param name="bind">The function producing the next result from the success value.</param>
    /// <returns>The result produced by <paramref name="bind"/> on success, or a failure preserving the original error.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="bind"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">This result or the result returned by <paramref name="bind"/> is an uninitialized <see langword="default"/> value.</exception>
    [Pure]
    public Result<TNext, TError> Bind<TNext>(Func<TValue, Result<TNext, TError>> bind)
    {
        ArgumentNullException.ThrowIfNull(bind);
        ThrowIfUninitialized("Cannot bind on an uninitialized default Result<TValue, TError>.");
        if (_state != State.Success) return Result<TNext, TError>.Failure(_error!);
        var next = bind(_value!);
        if (next.IsUninitialized)
            throw new InvalidOperationException("Bind delegate returned an uninitialized default Result<TNext, TError>.");
        return next;
    }

    /// <summary>Binds the success value with closure-free <paramref name="state"/>.</summary>
    /// <typeparam name="TState">The type of the state value passed to <paramref name="bind"/>.</typeparam>
    /// <typeparam name="TNext">The value type of the bound result.</typeparam>
    /// <param name="state">The state value forwarded to <paramref name="bind"/> to avoid closure allocations.</param>
    /// <param name="bind">The function producing the next result from <paramref name="state"/> and the success value.</param>
    /// <returns>The result produced by <paramref name="bind"/> on success, or a failure preserving the original error.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="bind"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">This result or the result returned by <paramref name="bind"/> is an uninitialized <see langword="default"/> value.</exception>
    [Pure]
    public Result<TNext, TError> Bind<TState, TNext>(TState state, Func<TState, TValue, Result<TNext, TError>> bind)
    {
        ArgumentNullException.ThrowIfNull(bind);
        ThrowIfUninitialized("Cannot bind on an uninitialized default Result<TValue, TError>.");
        if (_state != State.Success) return Result<TNext, TError>.Failure(_error!);
        var next = bind(state, _value!);
        if (next.IsUninitialized)
            throw new InvalidOperationException("Bind delegate returned an uninitialized default Result<TNext, TError>.");
        return next;
    }

    /// <summary>Validates the success value against <paramref name="predicate"/>, failing with <paramref name="error"/> if false.</summary>
    /// <param name="predicate">The condition that the success value must satisfy.</param>
    /// <param name="error">The error returned when <paramref name="predicate"/> evaluates to <see langword="false"/>.</param>
    /// <returns>This result unchanged if already failed or <paramref name="predicate"/> returns <see langword="true"/>; otherwise, a failure containing <paramref name="error"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="predicate"/> or <paramref name="error"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The result is an uninitialized <see langword="default"/> value.</exception>
    [Pure]
    public Result<TValue, TError> Ensure(Func<TValue, bool> predicate, TError error)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        ArgumentNullException.ThrowIfNull(error);
        ThrowIfUninitialized("Cannot ensure on an uninitialized default Result<TValue, TError>.");
        if (_state != State.Success) return this;
        return predicate(_value!) ? this : Failure(error);
    }

    /// <summary>Validates the success value against <paramref name="predicate"/> with closure-free <paramref name="state"/>.</summary>
    /// <typeparam name="TState">The type of the state value passed to the predicate and error factory.</typeparam>
    /// <param name="state">The state value forwarded to the delegates to avoid closure allocations.</param>
    /// <param name="predicate">The condition that the success value must satisfy.</param>
    /// <param name="errorFactory">The factory creating the error when <paramref name="predicate"/> evaluates to <see langword="false"/>.</param>
    /// <returns>This result unchanged if already failed or <paramref name="predicate"/> returns <see langword="true"/>; otherwise, a failure with the generated error.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="predicate"/> or <paramref name="errorFactory"/> is <see langword="null"/>, or <paramref name="errorFactory"/> returns <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The result is an uninitialized <see langword="default"/> value.</exception>
    [Pure]
    public Result<TValue, TError> Ensure<TState>(TState state, Func<TState, TValue, bool> predicate, Func<TState, TValue, TError> errorFactory)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        ArgumentNullException.ThrowIfNull(errorFactory);
        ThrowIfUninitialized("Cannot ensure on an uninitialized default Result<TValue, TError>.");
        if (_state != State.Success) return this;
        return predicate(state, _value!) ? this : Failure(errorFactory(state, _value!));
    }

    /// <summary>Recovers from a failure by invoking <paramref name="recovery"/>.</summary>
    /// <param name="recovery">The recovery function producing a corrective result from the failure error.</param>
    /// <returns>The result produced by <paramref name="recovery"/> on failure; otherwise, this instance unchanged.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="recovery"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">This result or the result returned by <paramref name="recovery"/> is an uninitialized <see langword="default"/> value.</exception>
    [Pure]
    public Result<TValue, TError> Recover(Func<TError, Result<TValue, TError>> recovery)
    {
        ArgumentNullException.ThrowIfNull(recovery);
        ThrowIfUninitialized("Cannot recover on an uninitialized default Result<TValue, TError>.");
        if (_state != State.Failure) return this;
        var recovered = recovery(_error!);
        if (recovered.IsUninitialized)
            throw new InvalidOperationException("Recover delegate returned an uninitialized default Result<TValue, TError>.");
        return recovered;
    }

    /// <summary>Recovers from a failure with closure-free <paramref name="state"/>.</summary>
    /// <typeparam name="TState">The type of the state value passed to <paramref name="recovery"/>.</typeparam>
    /// <param name="state">The state value forwarded to <paramref name="recovery"/> to avoid closure allocations.</param>
    /// <param name="recovery">The recovery function producing a corrective result from <paramref name="state"/> and the failure error.</param>
    /// <returns>The result produced by <paramref name="recovery"/> on failure; otherwise, this instance unchanged.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="recovery"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">This result or the result returned by <paramref name="recovery"/> is an uninitialized <see langword="default"/> value.</exception>
    [Pure]
    public Result<TValue, TError> Recover<TState>(TState state, Func<TState, TError, Result<TValue, TError>> recovery)
    {
        ArgumentNullException.ThrowIfNull(recovery);
        ThrowIfUninitialized("Cannot recover on an uninitialized default Result<TValue, TError>.");
        if (_state != State.Failure) return this;
        var recovered = recovery(state, _error!);
        if (recovered.IsUninitialized)
            throw new InvalidOperationException("Recover delegate returned an uninitialized default Result<TValue, TError>.");
        return recovered;
    }

    /// <summary>Executes <paramref name="action"/> when successful and returns this result unchanged.</summary>
    /// <param name="action">The side-effect action to invoke with the success value.</param>
    /// <returns>This result instance unchanged.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="action"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The result is an uninitialized <see langword="default"/> value.</exception>
    public Result<TValue, TError> TapOnSuccess(Action<TValue> action)
    {
        ArgumentNullException.ThrowIfNull(action);
        ThrowIfUninitialized("Cannot tap on an uninitialized default Result<TValue, TError>.");
        if (_state == State.Success) action(_value!);
        return this;
    }

    /// <summary>Executes <paramref name="action"/> with closure-free <paramref name="state"/> when successful.</summary>
    /// <typeparam name="TState">The type of the state value passed to <paramref name="action"/>.</typeparam>
    /// <param name="state">The state value forwarded to <paramref name="action"/> to avoid closure allocations.</param>
    /// <param name="action">The side-effect action to invoke with <paramref name="state"/> and the success value.</param>
    /// <returns>This result instance unchanged.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="action"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The result is an uninitialized <see langword="default"/> value.</exception>
    public Result<TValue, TError> TapOnSuccess<TState>(TState state, Action<TState, TValue> action)
    {
        ArgumentNullException.ThrowIfNull(action);
        ThrowIfUninitialized("Cannot tap on an uninitialized default Result<TValue, TError>.");
        if (_state == State.Success) action(state, _value!);
        return this;
    }

    /// <summary>Executes <paramref name="action"/> when failed and returns this result unchanged.</summary>
    /// <param name="action">The side-effect action to invoke with the failure error.</param>
    /// <returns>This result instance unchanged.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="action"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The result is an uninitialized <see langword="default"/> value.</exception>
    public Result<TValue, TError> TapOnFailure(Action<TError> action)
    {
        ArgumentNullException.ThrowIfNull(action);
        ThrowIfUninitialized("Cannot tap on an uninitialized default Result<TValue, TError>.");
        if (_state == State.Failure) action(_error!);
        return this;
    }

    /// <summary>Executes <paramref name="action"/> with closure-free <paramref name="state"/> when failed.</summary>
    /// <typeparam name="TState">The type of the state value passed to <paramref name="action"/>.</typeparam>
    /// <param name="state">The state value forwarded to <paramref name="action"/> to avoid closure allocations.</param>
    /// <param name="action">The side-effect action to invoke with <paramref name="state"/> and the failure error.</param>
    /// <returns>This result instance unchanged.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="action"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The result is an uninitialized <see langword="default"/> value.</exception>
    public Result<TValue, TError> TapOnFailure<TState>(TState state, Action<TState, TError> action)
    {
        ArgumentNullException.ThrowIfNull(action);
        ThrowIfUninitialized("Cannot tap on an uninitialized default Result<TValue, TError>.");
        if (_state == State.Failure) action(state, _error!);
        return this;
    }

    /// <summary>Matches either branch depending on success or failure.</summary>
    /// <typeparam name="TOut">The output type produced by the branch functions.</typeparam>
    /// <param name="onSuccess">The function invoked with the value when successful.</param>
    /// <param name="onFailure">The function invoked with the error when failed.</param>
    /// <returns>The value returned by whichever branch executes.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="onSuccess"/> or <paramref name="onFailure"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The result is an uninitialized <see langword="default"/> value.</exception>
    [Pure]
    public TOut Match<TOut>(Func<TValue, TOut> onSuccess, Func<TError, TOut> onFailure)
    {
        ArgumentNullException.ThrowIfNull(onSuccess);
        ArgumentNullException.ThrowIfNull(onFailure);
        ThrowIfUninitialized("Cannot match on an uninitialized default Result<TValue, TError>.");
        return _state == State.Success ? onSuccess(_value!) : onFailure(_error!);
    }

    /// <summary>Matches either branch with closure-free <paramref name="state"/>.</summary>
    /// <typeparam name="TState">The type of the state value passed to the branch functions.</typeparam>
    /// <typeparam name="TOut">The output type produced by the branch functions.</typeparam>
    /// <param name="state">The state value forwarded to the branch functions to avoid closure allocations.</param>
    /// <param name="onSuccess">The function invoked with <paramref name="state"/> and the value when successful.</param>
    /// <param name="onFailure">The function invoked with <paramref name="state"/> and the error when failed.</param>
    /// <returns>The value returned by whichever branch executes.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="onSuccess"/> or <paramref name="onFailure"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The result is an uninitialized <see langword="default"/> value.</exception>
    [Pure]
    public TOut Match<TState, TOut>(TState state, Func<TState, TValue, TOut> onSuccess, Func<TState, TError, TOut> onFailure)
    {
        ArgumentNullException.ThrowIfNull(onSuccess);
        ArgumentNullException.ThrowIfNull(onFailure);
        ThrowIfUninitialized("Cannot match on an uninitialized default Result<TValue, TError>.");
        return _state == State.Success ? onSuccess(state, _value!) : onFailure(state, _error!);
    }

    /// <summary>
    /// Converts this strongly-typed result to the standard <see cref="EricksonLopez.Result.Result{TValue}"/>
    /// by mapping the generic <typeparamref name="TError"/> to <see cref="EricksonLopez.Result.Error"/>.
    /// </summary>
    /// <param name="errorMapper">The function that maps the strongly-typed failure error to an <see cref="EricksonLopez.Result.Error"/>.</param>
    /// <returns>A standard <see cref="EricksonLopez.Result.Result{TValue}"/> containing the same value or the mapped error.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="errorMapper"/> is <see langword="null"/> or returns <see langword="null"/> on a failed result.</exception>
    /// <exception cref="InvalidOperationException">The result is an uninitialized <see langword="default"/> value.</exception>
    [Pure]
    public EricksonLopez.Result.Result<TValue> ToResult(Func<TError, EricksonLopez.Result.Error> errorMapper)
    {
        ArgumentNullException.ThrowIfNull(errorMapper);
        ThrowIfUninitialized("Cannot convert an uninitialized default Result<TValue, TError>.");
        return _state == State.Success
            ? EricksonLopez.Result.Result.Success(_value!)
            : EricksonLopez.Result.Result.Failure<TValue>(errorMapper(_error!));
    }

    /// <summary>
    /// Converts this strongly-typed result to the standard <see cref="EricksonLopez.Result.Result{TValue}"/>
    /// with closure-free <paramref name="state"/>.
    /// </summary>
    /// <typeparam name="TState">The type of the state value passed to <paramref name="errorMapper"/>.</typeparam>
    /// <param name="state">The state value forwarded to <paramref name="errorMapper"/> to avoid closure allocations.</param>
    /// <param name="errorMapper">The function that maps <paramref name="state"/> and the strongly-typed error to an <see cref="EricksonLopez.Result.Error"/>.</param>
    /// <returns>A standard <see cref="EricksonLopez.Result.Result{TValue}"/> containing the same value or the mapped error.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="errorMapper"/> is <see langword="null"/> or returns <see langword="null"/> on a failed result.</exception>
    /// <exception cref="InvalidOperationException">The result is an uninitialized <see langword="default"/> value.</exception>
    [Pure]
    public EricksonLopez.Result.Result<TValue> ToResult<TState>(TState state, Func<TState, TError, EricksonLopez.Result.Error> errorMapper)
    {
        ArgumentNullException.ThrowIfNull(errorMapper);
        ThrowIfUninitialized("Cannot convert an uninitialized default Result<TValue, TError>.");
        return _state == State.Success
            ? EricksonLopez.Result.Result.Success(_value!)
            : EricksonLopez.Result.Result.Failure<TValue>(errorMapper(state, _error!));
    }

    /// <summary>Converts a value implicitly into a successful <see cref="Result{TValue, TError}"/>.</summary>
    /// <param name="value">The success value to wrap.</param>
    /// <returns>A successful <see cref="Result{TValue, TError}"/> wrapping <paramref name="value"/>.</returns>
    public static implicit operator Result<TValue, TError>(TValue value) => Success(value);

    /// <summary>Converts a strongly-typed error implicitly into a failed <see cref="Result{TValue, TError}"/>.</summary>
    /// <param name="error">The strongly-typed error to wrap.</param>
    /// <returns>A failed <see cref="Result{TValue, TError}"/> associated with <paramref name="error"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="error"/> is <see langword="null"/>.</exception>
    public static implicit operator Result<TValue, TError>(TError error) => Failure(error);

    /// <summary>Determines whether this result is equal to another result.</summary>
    /// <param name="other">The other result to compare with.</param>
    /// <returns><see langword="true"/> if both results have equal state and equal value or error; otherwise, <see langword="false"/>.</returns>
    public bool Equals(Result<TValue, TError> other)
    {
        if (_state != other._state) return false;
        return _state switch
        {
            State.Success => EqualityComparer<TValue>.Default.Equals(_value!, other._value!),
            State.Failure => EqualityComparer<TError>.Default.Equals(_error!, other._error!),
            _ => true
        };
    }

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is Result<TValue, TError> other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        return _state switch
        {
            State.Success => HashCode.Combine(true, _value is null ? 0 : EqualityComparer<TValue>.Default.GetHashCode(_value)),
            State.Failure => HashCode.Combine(false, _error is null ? 0 : EqualityComparer<TError>.Default.GetHashCode(_error)),
            _ => 0
        };
    }

    /// <summary>Determines whether two <see cref="Result{TValue, TError}"/> instances are equal.</summary>
    /// <param name="left">The first result to compare.</param>
    /// <param name="right">The second result to compare.</param>
    /// <returns><see langword="true"/> if both instances are equal; otherwise, <see langword="false"/>.</returns>
    public static bool operator ==(Result<TValue, TError> left, Result<TValue, TError> right) => left.Equals(right);

    /// <summary>Determines whether two <see cref="Result{TValue, TError}"/> instances are not equal.</summary>
    /// <param name="left">The first result to compare.</param>
    /// <param name="right">The second result to compare.</param>
    /// <returns><see langword="true"/> if the instances are not equal; otherwise, <see langword="false"/>.</returns>
    public static bool operator !=(Result<TValue, TError> left, Result<TValue, TError> right) => !left.Equals(right);

    /// <inheritdoc/>
    public override string ToString() => _state switch
    {
        State.Success => $"Success({_value})",
        State.Failure => $"Failure({_error})",
        _ => "Uninitialized"
    };

    private void ThrowIfUninitialized(string message)
    {
        if (_state == State.Uninitialized)
            throw new InvalidOperationException(message);
    }
}
