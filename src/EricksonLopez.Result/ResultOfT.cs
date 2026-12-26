// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Diagnostics.Contracts;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace EricksonLopez.Result;

/// <summary>
/// Represents the result of an operation that returns a value of type <typeparamref name="TValue"/>.
/// The state can be either Success (containing the value) or Failure (containing an <see cref="Error"/>).
/// </summary>
/// <remarks>
/// <para>
/// Performance note: Because this is a <c>readonly struct</c>, the entire struct is copied by value
/// when passed around. If <typeparamref name="TValue"/> is a large value type (such as a large struct
/// or tuple), this can incur significant copy overhead during method calls or when chaining methods.
/// </para>
/// <para>
/// Uninitialized default state: An uninitialized <c>default(Result&lt;TValue&gt;)</c> has both
/// <see cref="IsSuccess"/> and <see cref="IsFailure"/> equal to <see langword="false"/> and
/// <see cref="IsUninitialized"/> equal to <see langword="true"/>. Monadic operations throw
/// <see cref="InvalidOperationException"/> on uninitialized instances; always construct instances via
/// <see cref="Success(TValue)"/>, <see cref="Failure(Error)"/>, or <see cref="Result"/> factories.
/// </para>
/// </remarks>
/// <typeparam name="TValue">The type of the successful value.</typeparam>
[DebuggerDisplay("{GetDebuggerDisplay(),nq}")]
[StructLayout(LayoutKind.Auto)]
public readonly struct Result<TValue> :
    IResultOutcome,
    IResultFactory<Result<TValue>>,
    IEquatable<Result<TValue>>
{
    private readonly ResultState _state;
    private readonly TValue? _value;
    private readonly Error? _error;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal Result(ResultState state, TValue? value, Error? error)
    {
        _state = state;
        _value = value;
        _error = error;
    }

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Result<TValue> CreateFailure(Error error) => Result.Failure<TValue>(error);

    /// <summary>Gets a value indicating whether the operation succeeded.</summary>
    /// <remarks>
    /// Uninitialized default behavior: Returns <see langword="false"/> for an uninitialized
    /// <c>default(Result&lt;TValue&gt;)</c> — the same as a failure, but without an error.
    /// Always construct results via <see cref="Result.Success{TValue}(TValue)"/> or <see cref="Result.Failure{TValue}(Error)"/>.
    /// Use <see cref="IsUninitialized"/> to detect an uninitialized default explicitly.
    /// </remarks>
    public bool IsSuccess => _state == ResultState.Success;

    /// <summary>Gets a value indicating whether the operation failed.</summary>
    /// <remarks>
    /// Uninitialized default behavior: Returns <see langword="false"/> for an uninitialized
    /// <c>default(Result&lt;TValue&gt;)</c> — the same as a success (neither <see langword="true"/> nor <see langword="false"/>
    /// corresponds to the uninitialized state). Use <see cref="IsUninitialized"/> to distinguish.
    /// </remarks>
    public bool IsFailure => _state == ResultState.Failure;

    /// <summary>Gets a value indicating whether the struct is an uninitialized default value.</summary>
    public bool IsUninitialized => _state == ResultState.Uninitialized;


    /// <summary>
    /// Gets the success value.
    /// </summary>
    /// <exception cref="InvalidOperationException">The result is a failure or uninitialized <see langword="default"/> value.</exception>
    public TValue Value => _state switch
    {
        ResultState.Success => _value!,
        // Stryker disable once String : Exception message
        ResultState.Failure => throw new InvalidOperationException($"Cannot access Value of a failed result. Error: {_error}"),
        // Stryker disable once String : Exception message
        _ => throw new InvalidOperationException("Cannot access Value on an uninitialized default Result<T>.")
    };

    /// <summary>
    /// Gets the error associated with this result, or <see cref="WellKnownErrors.UninitializedError"/> when uninitialized.
    /// </summary>
    /// <exception cref="InvalidOperationException">The result is successful.</exception>
    /// <remarks>
    /// When accessed on an uninitialized <c>default(Result&lt;TValue&gt;)</c>, returns
    /// <see cref="WellKnownErrors.UninitializedError"/> rather than throwing.
    /// </remarks>
    public Error Error => _state switch
    {
        ResultState.Failure => _error!,
        // Stryker disable once String : Exception message
        ResultState.Success => throw new InvalidOperationException("Cannot access the Error of a successful result."),
        _ => WellKnownErrors.UninitializedError
    };


    /// <summary>
    /// Creates a success result wrapping <paramref name="value"/>.
    /// </summary>
    /// <param name="value">The value to wrap in a successful result.</param>
    /// <returns>A new successful <see cref="Result{TValue}"/> instance containing <paramref name="value"/>.</returns>
    /// <remarks>
    /// <para>
    /// Null values: If <typeparamref name="TValue"/> is a nullable reference type
    /// (for example, <c>Result&lt;string?&gt;</c>), <see langword="null"/> is a valid success value
    /// and will not throw. The .NET nullable type system provides compile-time protection
    /// for non-nullable reference types; no runtime <see langword="null"/> check is applied.
    /// </para>
    /// <para>
    /// For value types, <see langword="null"/> is prevented at compile time by the type system.
    /// </para>
    /// </remarks>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Result<TValue> Success(TValue value) => new(ResultState.Success, value, null);

    /// <summary>Creates a new failed <see cref="Result{TValue}"/> with the specified error.</summary>
    /// <param name="error">The error describing the failure.</param>
    /// <returns>A failed <see cref="Result{TValue}"/> containing <paramref name="error"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="error"/> is <see langword="null"/>.</exception>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Result<TValue> Failure(Error error) => new(ResultState.Failure, default, error ?? throw new ArgumentNullException(nameof(error)));


    /// <summary>Transforms the success value using the specified mapper function.</summary>
    /// <typeparam name="TNext">The return type of the mapper function.</typeparam>
    /// <param name="mapper">The mapping function applied to the success value.</param>
    /// <returns>A new <see cref="Result{TNext}"/> containing the mapped value on success, or the original error on failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="mapper"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The result is an uninitialized <see langword="default"/> value.</exception>
    [Pure]
    public Result<TNext> Map<TNext>(Func<TValue, TNext> mapper)
    {
        ArgumentNullException.ThrowIfNull(mapper);
        ThrowIfUninitialized();
        return _state == ResultState.Success ? Result.Success(mapper(_value!)) : Result.Failure<TNext>(_error!);
    }

    /// <summary>Transforms the success value using the specified mapper function and captured state.</summary>
    /// <typeparam name="TState">The type of the state object passed to the mapper function.</typeparam>
    /// <typeparam name="TNext">The return type of the mapper function.</typeparam>
    /// <param name="state">The state value passed to the mapper function.</param>
    /// <param name="mapper">The mapping function applied to the state and success value.</param>
    /// <returns>A new <see cref="Result{TNext}"/> containing the mapped value on success, or the original error on failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="mapper"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The result is an uninitialized <see langword="default"/> value.</exception>
    [Pure]
    public Result<TNext> Map<TState, TNext>(TState state, Func<TState, TValue, TNext> mapper)
    {
        ArgumentNullException.ThrowIfNull(mapper);
        ThrowIfUninitialized();
        return _state == ResultState.Success ? Result.Success(mapper(state, _value!)) : Result.Failure<TNext>(_error!);
    }

    /// <summary>Chains another generic operation if this result is successful.</summary>
    /// <typeparam name="TNext">The value type of the chained result.</typeparam>
    /// <param name="bind">The operation to execute with the success value.</param>
    /// <returns>The result of executing <paramref name="bind"/> on success; otherwise, a typed failure with the original error.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="bind"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The result or the result returned by <paramref name="bind"/> is an uninitialized <see langword="default"/> value.</exception>
    [Pure]
    public Result<TNext> Bind<TNext>(Func<TValue, Result<TNext>> bind)
    {
        ArgumentNullException.ThrowIfNull(bind);
        ThrowIfUninitialized();
        if (_state != ResultState.Success) return Result.Failure<TNext>(_error!);
        var next = bind(_value!);
        next.EnsureInitialized();
        return next;
    }

    /// <summary>Chains another generic operation using captured state if this result is successful.</summary>
    /// <typeparam name="TState">The type of the state object passed to the bind function.</typeparam>
    /// <typeparam name="TNext">The value type of the chained result.</typeparam>
    /// <param name="state">The state value passed to the bind function.</param>
    /// <param name="bind">The operation to execute with state and the success value.</param>
    /// <returns>The result of executing <paramref name="bind"/> on success; otherwise, a typed failure with the original error.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="bind"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The result or the result returned by <paramref name="bind"/> is an uninitialized <see langword="default"/> value.</exception>
    [Pure]
    public Result<TNext> Bind<TState, TNext>(TState state, Func<TState, TValue, Result<TNext>> bind)
    {
        ArgumentNullException.ThrowIfNull(bind);
        ThrowIfUninitialized();
        if (_state != ResultState.Success) return Result.Failure<TNext>(_error!);
        var next = bind(state, _value!);
        next.EnsureInitialized();
        return next;
    }

    /// <summary>Chains a non-generic operation if this result is successful.</summary>
    /// <param name="bind">The operation to execute with the success value.</param>
    /// <returns>The non-generic result of executing <paramref name="bind"/> on success; otherwise, a failure with the original error.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="bind"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The result or the result returned by <paramref name="bind"/> is an uninitialized <see langword="default"/> value.</exception>
    [Pure]
    public Result Bind(Func<TValue, Result> bind)
    {
        ArgumentNullException.ThrowIfNull(bind);
        ThrowIfUninitialized();
        if (_state != ResultState.Success) return Result.Failure(_error!);
        var next = bind(_value!);
        next.EnsureInitialized();
        return next;
    }

    /// <summary>Chains a non-generic operation using captured state if this result is successful.</summary>
    /// <typeparam name="TState">The type of the state object passed to the bind function.</typeparam>
    /// <param name="state">The state value passed to the bind function.</param>
    /// <param name="bind">The operation to execute with state and the success value.</param>
    /// <returns>The non-generic result of executing <paramref name="bind"/> on success; otherwise, a failure with the original error.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="bind"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The result or the result returned by <paramref name="bind"/> is an uninitialized <see langword="default"/> value.</exception>
    [Pure]
    public Result Bind<TState>(TState state, Func<TState, TValue, Result> bind)
    {
        ArgumentNullException.ThrowIfNull(bind);
        ThrowIfUninitialized();
        if (_state != ResultState.Success) return Result.Failure(_error!);
        var next = bind(state, _value!);
        next.EnsureInitialized();
        return next;
    }


    /// <summary>Evaluates the corresponding branch depending on whether the result is a success or failure.</summary>
    /// <typeparam name="TOut">The output type produced by the matching functions.</typeparam>
    /// <param name="onSuccess">The function to evaluate with the value if the result is successful.</param>
    /// <param name="onFailure">The function to evaluate with the <see cref="Error"/> if the result is a failure.</param>
    /// <returns>The value produced by either <paramref name="onSuccess"/> or <paramref name="onFailure"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="onSuccess"/> or <paramref name="onFailure"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The result is an uninitialized <see langword="default"/> value.</exception>
    [Pure]
    public TOut Match<TOut>(Func<TValue, TOut> onSuccess, Func<Error, TOut> onFailure)
    {
        ArgumentNullException.ThrowIfNull(onSuccess);
        ArgumentNullException.ThrowIfNull(onFailure);
        ThrowIfUninitialized();
        return _state == ResultState.Success ? onSuccess(_value!) : onFailure(_error!);
    }

    /// <summary>Evaluates the corresponding branch using captured state to avoid closure allocations.</summary>
    /// <typeparam name="TState">The type of the state object passed to the matching functions.</typeparam>
    /// <typeparam name="TOut">The output type produced by the matching functions.</typeparam>
    /// <param name="state">The state value passed to the matching delegates.</param>
    /// <param name="onSuccess">The function to evaluate with state and value if the result is successful.</param>
    /// <param name="onFailure">The function to evaluate with state and <see cref="Error"/> if the result is a failure.</param>
    /// <returns>The value produced by either <paramref name="onSuccess"/> or <paramref name="onFailure"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="onSuccess"/> or <paramref name="onFailure"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The result is an uninitialized <see langword="default"/> value.</exception>
    [Pure]
    public TOut Match<TState, TOut>(TState state, Func<TState, TValue, TOut> onSuccess, Func<TState, Error, TOut> onFailure)
    {
        ArgumentNullException.ThrowIfNull(onSuccess);
        ArgumentNullException.ThrowIfNull(onFailure);
        ThrowIfUninitialized();
        return _state == ResultState.Success ? onSuccess(state, _value!) : onFailure(state, _error!);
    }

    /// <summary>
    /// Invokes <paramref name="onSuccess"/> with the value when successful,
    /// or <paramref name="onFailure"/> with the error when failed — without returning a value.
    /// </summary>
    /// <param name="onSuccess">The action to invoke with the value on success.</param>
    /// <param name="onFailure">The action to invoke with the error on failure.</param>
    /// <exception cref="ArgumentNullException"><paramref name="onSuccess"/> or <paramref name="onFailure"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The result is an uninitialized <see langword="default"/> value.</exception>
    /// <remarks>
    /// <para>
    /// <c>Execute</c> is the void side-effect counterpart to <see cref="Match{TOut}"/>:
    /// use <c>Match</c> when you need a return value, and <c>Execute</c> for pure side-effects
    /// (logging, dispatching events, updating state).
    /// </para>
    /// <para>
    /// Naming note: The name <c>Execute</c> is borrowed from functional programming.
    /// See <see cref="Result.Execute(Action, Action{Error})"/> for the full rationale.
    /// </para>
    /// </remarks>
    public void Execute(Action<TValue> onSuccess, Action<Error> onFailure)
    {
        ArgumentNullException.ThrowIfNull(onSuccess);
        ArgumentNullException.ThrowIfNull(onFailure);
        ThrowIfUninitialized();
        if (_state == ResultState.Success) onSuccess(_value!);
        else onFailure(_error!);
    }

    /// <summary>
    /// Invokes <paramref name="onSuccess"/> or <paramref name="onFailure"/> for their side-effects,
    /// forwarding <paramref name="state"/> to avoid a closure allocation.
    /// </summary>
    /// <typeparam name="TState">The type of the state object passed to the actions.</typeparam>
    /// <param name="state">The state value passed to the actions.</param>
    /// <param name="onSuccess">The action to invoke with state and value on success.</param>
    /// <param name="onFailure">The action to invoke with state and error on failure.</param>
    /// <exception cref="ArgumentNullException"><paramref name="onSuccess"/> or <paramref name="onFailure"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The result is an uninitialized <see langword="default"/> value.</exception>
    /// <remarks>
    /// Use this overload in hot paths where capturing variables in a closure would cause heap allocation.
    /// </remarks>
    public void Execute<TState>(TState state, Action<TState, TValue> onSuccess, Action<TState, Error> onFailure)
    {
        ArgumentNullException.ThrowIfNull(onSuccess);
        ArgumentNullException.ThrowIfNull(onFailure);
        ThrowIfUninitialized();
        if (_state == ResultState.Success) onSuccess(state, _value!);
        else onFailure(state, _error!);
    }

    /// <summary>
    /// Maps a failure <see cref="Error"/> to a value of type <typeparamref name="TOut"/>,
    /// or returns <paramref name="successDefault"/> when this result is successful.
    /// </summary>
    /// <typeparam name="TOut">The output type of the transformation.</typeparam>
    /// <param name="onFailure">A function that produces a <typeparamref name="TOut"/> from the <see cref="Error"/>.</param>
    /// <param name="successDefault">The value to return when the result is successful.</param>
    /// <returns>
    /// The result of invoking <paramref name="onFailure"/> on failure, or <paramref name="successDefault"/> on success.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="onFailure"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The result is an uninitialized <see langword="default"/> value.</exception>
    /// <remarks>
    /// <para>
    /// Use this when you only need to handle the failure branch without mapping the success value.
    /// For transforming both branches, use <see cref="Match{TOut}(Func{TValue, TOut}, Func{Error, TOut})"/>.
    /// </para>
    /// <para>
    /// Allocation tip: If <paramref name="onFailure"/> captures variables from an outer scope,
    /// use <c>MapFailure&lt;TState, TOut&gt;(TState, Func&lt;TState, Error, TOut&gt;, TOut)</c>
    /// to pass the captured values as a <c>TState</c> parameter and avoid closure allocation.
    /// </para>
    /// </remarks>
    [Pure]
    public TOut MapFailure<TOut>(Func<Error, TOut> onFailure, TOut successDefault)
    {
        ArgumentNullException.ThrowIfNull(onFailure);
        ThrowIfUninitialized();
        return _state == ResultState.Failure ? onFailure(_error!) : successDefault;
    }

    /// <summary>
    /// Maps a failure <see cref="Error"/> to a value of type <typeparamref name="TOut"/> using
    /// captured <paramref name="state"/> to avoid closure allocation.
    /// Returns <paramref name="successDefault"/> when this result is successful.
    /// </summary>
    /// <typeparam name="TState">The type of the state object passed to the mapper function.</typeparam>
    /// <typeparam name="TOut">The output type of the transformation.</typeparam>
    /// <param name="state">The state value passed to the failure mapping function.</param>
    /// <param name="onFailure">A function that produces a <typeparamref name="TOut"/> from state and the <see cref="Error"/>.</param>
    /// <param name="successDefault">The value to return when the result is successful.</param>
    /// <returns>The result of invoking <paramref name="onFailure"/> on failure, or <paramref name="successDefault"/> on success.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="onFailure"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The result is an uninitialized <see langword="default"/> value.</exception>
    [Pure]
    public TOut MapFailure<TState, TOut>(TState state, Func<TState, Error, TOut> onFailure, TOut successDefault)
    {
        ArgumentNullException.ThrowIfNull(onFailure);
        ThrowIfUninitialized();
        return _state == ResultState.Failure ? onFailure(state, _error!) : successDefault;
    }


    // ——— Side effects —————————————————————————————————————————————————————————

    /// <summary>
    /// Executes <paramref name="action"/> if this result is successful, then returns this result unchanged.
    /// </summary>
    /// <param name="action">The action to execute with the success value.</param>
    /// <returns>The current result instance unchanged.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="action"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The result is an uninitialized <see langword="default"/> value.</exception>
    /// <remarks>
    /// <para>
    /// Executes the action only on success; symmetric with <see cref="TapOnFailure(Action{Error})"/>.
    /// Use <see cref="Inspect(Action{Result{TValue}})"/> for unconditional execution (both success and failure).
    /// </para>
    /// <para>
    /// Allocation tip: Use <c>TapOnSuccess&lt;TState&gt;(TState, Action&lt;TState, TValue&gt;)</c> to avoid
    /// closure allocations when capturing outer variables.
    /// </para>
    /// </remarks>
    public Result<TValue> TapOnSuccess(Action<TValue> action)
    {
        ArgumentNullException.ThrowIfNull(action);
        ThrowIfUninitialized();
        if (_state == ResultState.Success) action(_value!);
        return this;
    }

    /// <summary>Executes <paramref name="action"/> with captured state if this result is successful, then returns this result unchanged.</summary>
    /// <typeparam name="TState">The type of the state object passed to the action.</typeparam>
    /// <param name="state">The state value passed to the action.</param>
    /// <param name="action">The action to execute with state and the success value.</param>
    /// <returns>The current result instance unchanged.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="action"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The result is an uninitialized <see langword="default"/> value.</exception>
    /// <remarks>
    /// Allocation tip: This overload passes context via <paramref name="state"/> instead of
    /// a captured closure.
    /// </remarks>
    public Result<TValue> TapOnSuccess<TState>(TState state, Action<TState, TValue> action)
    {
        ArgumentNullException.ThrowIfNull(action);
        ThrowIfUninitialized();
        if (_state == ResultState.Success) action(state, _value!);
        return this;
    }

    /// <summary>Executes <paramref name="action"/> if this result is successful, then returns this result unchanged.</summary>
    /// <param name="action">The action to execute if the result is successful.</param>
    /// <returns>The current result instance unchanged.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="action"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The result is an uninitialized <see langword="default"/> value.</exception>
    public Result<TValue> Tap(Action<TValue> action) => TapOnSuccess(action);

    /// <summary>Executes <paramref name="action"/> with captured state if this result is successful, then returns this result unchanged.</summary>
    /// <typeparam name="TState">The type of the state object passed to the action.</typeparam>
    /// <param name="state">The state value passed to the action.</param>
    /// <param name="action">The action to execute if the result is successful.</param>
    /// <returns>The current result instance unchanged.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="action"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The result is an uninitialized <see langword="default"/> value.</exception>
    public Result<TValue> Tap<TState>(TState state, Action<TState, TValue> action) => TapOnSuccess(state, action);

    /// <summary>Executes <paramref name="action"/> if this result is a failure, then returns this result unchanged.</summary>
    /// <param name="action">The action to execute with the <see cref="Error"/> if the result is a failure.</param>
    /// <returns>The current result instance unchanged.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="action"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The result is an uninitialized <see langword="default"/> value.</exception>
    /// <remarks>
    /// <para>
    /// Executes the action only on failure; symmetric with <see cref="TapOnSuccess(Action{TValue})"/>.
    /// </para>
    /// <para>
    /// Allocation tip: Use <c>TapOnFailure&lt;TState&gt;(TState, Action&lt;TState, Error&gt;)</c> to avoid
    /// closure allocations when capturing outer variables.
    /// </para>
    /// </remarks>
    public Result<TValue> TapOnFailure(Action<Error> action)
    {
        ArgumentNullException.ThrowIfNull(action);
        ThrowIfUninitialized();
        if (_state == ResultState.Failure) action(_error!);
        return this;
    }

    /// <summary>Executes <paramref name="action"/> with captured state if this result is a failure, then returns this result unchanged.</summary>
    /// <typeparam name="TState">The type of the state object passed to the action.</typeparam>
    /// <param name="state">The state value passed to the action.</param>
    /// <param name="action">The action to execute with state and the error if the result is a failure.</param>
    /// <returns>The current result instance unchanged.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="action"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The result is an uninitialized <see langword="default"/> value.</exception>
    /// <remarks>
    /// Allocation tip: This overload passes context via <paramref name="state"/> instead of a captured closure.
    /// </remarks>
    public Result<TValue> TapOnFailure<TState>(TState state, Action<TState, Error> action)
    {
        ArgumentNullException.ThrowIfNull(action);
        ThrowIfUninitialized();
        if (_state == ResultState.Failure) action(state, _error!);
        return this;
    }


    /// <summary>Validates that the success value satisfies the specified predicate.</summary>
    /// <param name="predicate">The condition to test on the success value.</param>
    /// <param name="error">The error to return if the condition evaluates to <see langword="false"/>.</param>
    /// <returns>The current result if the condition is met or if the result is already a failure; otherwise, a failure with <paramref name="error"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="predicate"/> or <paramref name="error"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The result is an uninitialized <see langword="default"/> value.</exception>
    public Result<TValue> Ensure(Func<TValue, bool> predicate, Error error)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        ArgumentNullException.ThrowIfNull(error);
        ThrowIfUninitialized();
        if (_state != ResultState.Success) return this;
        return predicate(_value!) ? this : Failure(error);
    }

    /// <summary>Validates that the success value satisfies the specified predicate using captured state.</summary>
    /// <typeparam name="TState">The type of the state object passed to the predicate.</typeparam>
    /// <param name="state">The state value passed to the predicate.</param>
    /// <param name="predicate">The condition to test on state and the success value.</param>
    /// <param name="error">The error to return if the condition evaluates to <see langword="false"/>.</param>
    /// <returns>The current result if the condition is met or if the result is already a failure; otherwise, a failure with <paramref name="error"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="predicate"/> or <paramref name="error"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The result is an uninitialized <see langword="default"/> value.</exception>
    public Result<TValue> Ensure<TState>(TState state, Func<TState, TValue, bool> predicate, Error error)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        ArgumentNullException.ThrowIfNull(error);
        ThrowIfUninitialized();
        if (_state != ResultState.Success) return this;
        return predicate(state, _value!) ? this : Failure(error);
    }

    /// <summary>
    /// Validates a successful result using <paramref name="predicate"/>, constructing the error lazily
    /// via <paramref name="errorFactory"/> only when the predicate fails.
    /// </summary>
    /// <param name="predicate">The condition to test on the success value.</param>
    /// <param name="errorFactory">A factory that generates the error if the condition evaluates to <see langword="false"/>.</param>
    /// <returns>The current result if the condition is met or if the result is already a failure; otherwise, a failure with the generated error.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="predicate"/> or <paramref name="errorFactory"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The result is an uninitialized <see langword="default"/> value.</exception>
    /// <remarks>
    /// Prefer this overload over <see cref="Ensure(Func{TValue, bool}, Error)"/> when error construction is
    /// expensive (e.g., captures <see cref="System.Diagnostics.Activity.Current"/>, allocates metadata,
    /// or involves string formatting). The error factory is never invoked on the success path.
    /// </remarks>
    public Result<TValue> Ensure(Func<TValue, bool> predicate, Func<Error> errorFactory)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        ArgumentNullException.ThrowIfNull(errorFactory);
        ThrowIfUninitialized();
        if (_state != ResultState.Success) return this;
        return predicate(_value!) ? this : Failure(errorFactory());
    }

    /// <summary>
    /// Validates a successful result using <paramref name="predicate"/> with captured state,
    /// constructing the error lazily via <paramref name="errorFactory"/> only when the predicate fails.
    /// </summary>
    /// <typeparam name="TState">The type of the state object passed to the predicate.</typeparam>
    /// <param name="state">The state value passed to the predicate.</param>
    /// <param name="predicate">The condition to test on state and the success value.</param>
    /// <param name="errorFactory">A factory that generates the error if the condition evaluates to <see langword="false"/>.</param>
    /// <returns>The current result if the condition is met or if the result is already a failure; otherwise, a failure with the generated error.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="predicate"/> or <paramref name="errorFactory"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The result is an uninitialized <see langword="default"/> value.</exception>
    public Result<TValue> Ensure<TState>(TState state, Func<TState, TValue, bool> predicate, Func<Error> errorFactory)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        ArgumentNullException.ThrowIfNull(errorFactory);
        ThrowIfUninitialized();
        if (_state != ResultState.Success) return this;
        return predicate(state, _value!) ? this : Failure(errorFactory());
    }

    /// <summary>
    /// Validates a successful result using <paramref name="predicate"/>, constructing the error lazily
    /// via <paramref name="errorFactory"/> only when the predicate fails. The error factory receives
    /// the current value to allow contextual error messages.
    /// </summary>
    /// <param name="predicate">The condition to test on the success value.</param>
    /// <param name="errorFactory">A factory that receives the value and generates the error if the condition evaluates to <see langword="false"/>.</param>
    /// <returns>The current result if the condition is met or if the result is already a failure; otherwise, a failure with the generated error.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="predicate"/> or <paramref name="errorFactory"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The result is an uninitialized <see langword="default"/> value.</exception>
    /// <remarks>
    /// <para>
    /// Use this overload when the error message depends on the value, for example:
    /// <code>
    /// result.Ensure(
    ///     order => order.Total > 0,
    ///     order => Error.Validation("Order.InvalidTotal", $"Order {order.Id} has invalid total {order.Total}"));
    /// </code>
    /// For error construction that does not need the value, use
    /// <see cref="Ensure(Func{TValue, bool}, Func{Error})"/> instead.
    /// </para>
    /// <para>
    /// Allocation tip: Use <c>Ensure&lt;TState&gt;(TState, Func&lt;TState, TValue, bool&gt;, Func&lt;TState, TValue, Error&gt;)</c>
    /// to pass external context without a closure.
    /// </para>
    /// </remarks>
    public Result<TValue> Ensure(Func<TValue, bool> predicate, Func<TValue, Error> errorFactory)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        ArgumentNullException.ThrowIfNull(errorFactory);
        ThrowIfUninitialized();
        if (_state != ResultState.Success) return this;
        return predicate(_value!) ? this : Failure(errorFactory(_value!));
    }

    /// <summary>
    /// Validates a successful result using <paramref name="predicate"/> with captured state,
    /// constructing the error lazily via <paramref name="errorFactory"/> only when the predicate fails.
    /// The error factory receives both the state and the current value.
    /// </summary>
    /// <typeparam name="TState">The type of the state object passed to the predicate and error factory.</typeparam>
    /// <param name="state">The state value passed to the predicate and error factory.</param>
    /// <param name="predicate">The condition to test on state and the success value.</param>
    /// <param name="errorFactory">A factory that receives state and value to generate the error if the condition evaluates to <see langword="false"/>.</param>
    /// <returns>The current result if the condition is met or if the result is already a failure; otherwise, a failure with the generated error.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="predicate"/> or <paramref name="errorFactory"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The result is an uninitialized <see langword="default"/> value.</exception>
    public Result<TValue> Ensure<TState>(TState state, Func<TState, TValue, bool> predicate, Func<TState, TValue, Error> errorFactory)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        ArgumentNullException.ThrowIfNull(errorFactory);
        ThrowIfUninitialized();
        if (_state != ResultState.Success) return this;
        return predicate(state, _value!) ? this : Failure(errorFactory(state, _value!));
    }


    /// <summary>If this result is a failure, invokes <paramref name="recovery"/> to attempt a corrective result.</summary>
    /// <param name="recovery">The recovery function producing a corrective typed result from the failure <see cref="Error"/>.</param>
    /// <returns>The recovery result if this instance is a failure; otherwise, this instance unchanged.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="recovery"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The result or the result returned by <paramref name="recovery"/> is an uninitialized <see langword="default"/> value.</exception>
    [Pure]
    public Result<TValue> Recover(Func<Error, Result<TValue>> recovery)
    {
        ArgumentNullException.ThrowIfNull(recovery);
        ThrowIfUninitialized();
        if (_state != ResultState.Failure) return this;
        var recovered = recovery(_error!);
        recovered.EnsureInitialized();
        return recovered;
    }

    /// <summary>If this result is a failure, invokes <paramref name="recovery"/> with captured state to attempt a corrective result.</summary>
    /// <typeparam name="TState">The type of the state object passed to the recovery function.</typeparam>
    /// <param name="state">The state value passed to the recovery function.</param>
    /// <param name="recovery">The recovery function producing a corrective typed result from state and the failure <see cref="Error"/>.</param>
    /// <returns>The recovery result if this instance is a failure; otherwise, this instance unchanged.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="recovery"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The result or the result returned by <paramref name="recovery"/> is an uninitialized <see langword="default"/> value.</exception>
    [Pure]
    public Result<TValue> Recover<TState>(TState state, Func<TState, Error, Result<TValue>> recovery)
    {
        ArgumentNullException.ThrowIfNull(recovery);
        ThrowIfUninitialized();
        if (_state != ResultState.Failure) return this;
        var recovered = recovery(state, _error!);
        recovered.EnsureInitialized();
        return recovered;
    }

    /// <summary>Gets the error associated with a failed result, or <see langword="null"/> if successful.</summary>
    Error? IResultOutcome.Error => _state == ResultState.Failure ? _error : null;

    /// <summary>Gets the raw underlying value of a successful result, or <see langword="null"/> if failed.</summary>
    object? IResultOutcome.RawValue => _state == ResultState.Success ? _value : null;

    /// <inheritdoc/>
    bool IResultOutcome.TryGetRawValue<T>([MaybeNullWhen(false)] out T value)
    {
        if (_state == ResultState.Success)
        {
            if (typeof(T) == typeof(TValue))
            {
                TValue current = _value!;
                value = Unsafe.As<TValue, T>(ref current);
                return true;
            }

            if (_value is T typed)
            {
                value = typed;
                return true;
            }

            if (_value is null && default(T) is null && typeof(T).IsAssignableFrom(typeof(TValue)))
            {
                value = default!;
                return true;
            }
        }

        value = default;
        return false;
    }


    /// <summary>Executes the specified action unconditionally with the current result, then returns this result unchanged.</summary>
    /// <param name="action">The action to execute with this result.</param>
    /// <returns>The current result instance unchanged.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="action"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The result is an uninitialized <see langword="default"/> value.</exception>
    public Result<TValue> Inspect(Action<Result<TValue>> action)
    {
        ArgumentNullException.ThrowIfNull(action);
        ThrowIfUninitialized();
        action(this);
        return this;
    }

    /// <summary>Executes the specified action unconditionally with captured state and the current result, then returns this result unchanged.</summary>
    /// <typeparam name="TState">The type of the state object passed to the action.</typeparam>
    /// <param name="state">The state value passed to the action.</param>
    /// <param name="action">The action to execute with state and this result.</param>
    /// <returns>The current result instance unchanged.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="action"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The result is an uninitialized <see langword="default"/> value.</exception>
    public Result<TValue> Inspect<TState>(TState state, Action<TState, Result<TValue>> action)
    {
        ArgumentNullException.ThrowIfNull(action);
        ThrowIfUninitialized();
        action(state, this);
        return this;
    }



    /// <summary>
    /// Attempts to get the success value if this result is successful.
    /// Returns <see langword="false"/> for both <see cref="IsFailure"/> and uninitialized default results.
    /// </summary>
    /// <param name="value">The success value, or <see langword="default"/> if the result is not successful.</param>
    /// <returns>
    /// <see langword="true"/> if this result is successful and <paramref name="value"/> has been set;
    /// <see langword="false"/> for both failed results and uninitialized default results.
    /// </returns>
    /// <remarks>
    /// Uninitialized results: This overload returns <see langword="false"/> silently for
    /// <c>default(Result&lt;TValue&gt;)</c> — indistinguishable from a failure result.
    /// If you need to distinguish between Failure and Uninitialized, use
    /// <see cref="TryGetValue(out TValue, out bool)"/> which provides an <c>isUninitialized</c> output.
    /// Always construct results via <see cref="Result.Success{TValue}(TValue)"/> or <see cref="Result.Failure{TValue}(Error)"/>.
    /// </remarks>
    public bool TryGetValue([MaybeNullWhen(false)] out TValue value)
    {
        value = _value;
        return _state == ResultState.Success;
    }

    /// <summary>
    /// Attempts to get the success value, distinguishing between Success, Failure, and Uninitialized states.
    /// </summary>
    /// <param name="value">The success value, or <see langword="default"/> if not successful.</param>
    /// <param name="isUninitialized">
    /// <see langword="true"/> if this result is an uninitialized default value;
    /// <see langword="false"/> for properly constructed results (either success or failure).
    /// </param>
    /// <returns>
    /// <see langword="true"/> if this result is successful and <paramref name="value"/> has been set;
    /// <see langword="false"/> if the result is a failure or uninitialized.
    /// </returns>
    /// <remarks>
    /// Use this overload when you need to distinguish between a legitimate failure and an accidental
    /// <c>default(Result&lt;TValue&gt;)</c>. This mirrors the <see cref="TryGetError(out Error, out bool)"/>
    /// pattern already available on the failure path.
    /// </remarks>
    public bool TryGetValue(
        [MaybeNullWhen(false)] out TValue value,
        out bool isUninitialized)
    {
        isUninitialized = _state == ResultState.Uninitialized;
        // Stryker disable once Conditional : Equivalent mutation (_value is already default when not Success)
        value = _state == ResultState.Success ? _value : default;
        return _state == ResultState.Success;
    }

    /// <summary>
    /// Attempts to get the error if this result is a failure. Returns <see langword="false"/> for both
    /// <see cref="IsSuccess"/> and uninitialized default results.
    /// </summary>
    /// <param name="error">The error, or <see langword="null"/> if the result is not a failure.</param>
    /// <returns>
    /// <see langword="true"/> if this result is a failure and <paramref name="error"/> has been set;
    /// <see langword="false"/> for both successful results and uninitialized default results.
    /// </returns>
    /// <remarks>
    /// Uninitialized results: This overload returns <see langword="false"/> silently for
    /// <c>default(Result&lt;TValue&gt;)</c> without indicating that the result is in an invalid state.
    /// If you need to distinguish between Success and Uninitialized, use
    /// <see cref="TryGetError(out Error, out bool)"/> which provides an <c>isUninitialized</c> output.
    /// Always construct results via <see cref="Result.Success{TValue}(TValue)"/> or <see cref="Result.Failure{TValue}(Error)"/>.
    /// </remarks>
    public bool TryGetError([System.Diagnostics.CodeAnalysis.MaybeNullWhen(false)] out Error error)
    {
        if (_state == ResultState.Failure)
        {
            error = _error ?? WellKnownErrors.UninitializedError;
            return true;
        }
        error = null;
        return false; // Returns false for both Success and Uninitialized
    }

    /// <summary>
    /// Attempts to retrieve the error, distinguishing between failure and uninitialized states.
    /// </summary>
    /// <param name="error">When this method returns, contains the associated <see cref="Error"/> if the result is a failure; otherwise, <see langword="null"/>.</param>
    /// <param name="isUninitialized">When this method returns, contains <see langword="true"/> if the result is an uninitialized default value; otherwise, <see langword="false"/>.</param>
    /// <returns><see langword="true"/> if the result is a failure and <paramref name="error"/> is populated; otherwise, <see langword="false"/>.</returns>
    public bool TryGetError(
        [System.Diagnostics.CodeAnalysis.MaybeNullWhen(false)] out Error error,
        out bool isUninitialized)
    {
        isUninitialized = _state == ResultState.Uninitialized;
        if (_state == ResultState.Failure)
        {
            error = _error ?? WellKnownErrors.UninitializedError;
            return true;
        }
        error = null;
        return false;
    }


    /// <summary>Returns the success value if successful; otherwise, returns the specified default value.</summary>
    /// <param name="defaultValue">The fallback value to return if the result is a failure or uninitialized.</param>
    /// <returns>The success value if successful; otherwise, <paramref name="defaultValue"/>.</returns>
    /// <remarks>
    /// Returns <paramref name="defaultValue"/> for failure and uninitialized states.
    /// Never throws, consistent with the BCL convention for
    /// <c>*OrDefault</c> methods (e.g., <see cref="System.Nullable{T}.GetValueOrDefault()"/>,
    /// <c>Dictionary.TryGetValue</c>).
    /// Use <see cref="GetValueOrFallback(Func{Error, TValue})"/> if you need to distinguish
    /// failure from uninitialized, or if you need access to the error to produce the fallback.
    /// </remarks>
    [Pure]
    public TValue GetValueOrDefault(TValue defaultValue)
    {
        // NOTE: Intentionally does NOT call ThrowIfUninitialized().
        // Per BCL convention, *OrDefault methods never throw — they return the default
        // value for any non-Success state (Failure or Uninitialized).
        return _state == ResultState.Success ? _value! : defaultValue;
    }

    /// <summary>
    /// Returns the success value, or invokes <paramref name="fallback"/> with the error to produce a default.
    /// Named <c>GetValueOrFallback</c> (not an overload of <c>GetValueOrDefault</c>) to avoid ambiguity
    /// when <typeparamref name="TValue"/> is itself a delegate type.
    /// </summary>
    /// <param name="fallback">The function generating a fallback value from the failure <see cref="Error"/>.</param>
    /// <returns>The success value if successful; otherwise, the fallback value produced by <paramref name="fallback"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="fallback"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The result is an uninitialized <see langword="default"/> value.</exception>
    [Pure]
    public TValue GetValueOrFallback(Func<Error, TValue> fallback)
    {
        ArgumentNullException.ThrowIfNull(fallback);
        ThrowIfUninitialized();
        return _state == ResultState.Success ? _value! : fallback(_error!);
    }

    /// <summary>
    /// Returns the success value, or invokes <paramref name="fallback"/> with captured state and error to produce a default value.
    /// </summary>
    /// <typeparam name="TState">The type of the state object passed to the fallback function.</typeparam>
    /// <param name="state">The state value passed to the fallback function.</param>
    /// <param name="fallback">The function generating a fallback value from state and the failure <see cref="Error"/>.</param>
    /// <returns>The success value if successful; otherwise, the fallback value produced by <paramref name="fallback"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="fallback"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The result is an uninitialized <see langword="default"/> value.</exception>
    [Pure]
    public TValue GetValueOrFallback<TState>(TState state, Func<TState, Error, TValue> fallback)
    {
        ArgumentNullException.ThrowIfNull(fallback);
        ThrowIfUninitialized();
        return _state == ResultState.Success ? _value! : fallback(state, _error!);
    }


    /// <summary>Transforms the error of a failed result using the provided <paramref name="mapper"/>. Returns the same success result unchanged.</summary>
    /// <param name="mapper">The function used to map the error if this result is a failure.</param>
    /// <returns>A new failed result with the transformed error, or the current success result unchanged.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="mapper"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The result is an uninitialized <see langword="default"/> value.</exception>
    [Pure]
    public Result<TValue> MapError(Func<Error, Error> mapper)
    {
        ArgumentNullException.ThrowIfNull(mapper);
        ThrowIfUninitialized();
        return _state == ResultState.Failure ? Failure(mapper(_error!)) : this;
    }

    /// <summary>Transforms the error of a failed result using the provided <paramref name="mapper"/> and captured state. Returns the same success result unchanged.</summary>
    /// <typeparam name="TState">The type of the state object passed to the mapper function.</typeparam>
    /// <param name="state">The state value passed to the mapper function.</param>
    /// <param name="mapper">The function used to map the error if this result is a failure.</param>
    /// <returns>A new failed result with the transformed error, or the current success result unchanged.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="mapper"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The result is an uninitialized <see langword="default"/> value.</exception>
    [Pure]
    public Result<TValue> MapError<TState>(TState state, Func<TState, Error, Error> mapper)
    {
        ArgumentNullException.ThrowIfNull(mapper);
        ThrowIfUninitialized();
        return _state == ResultState.Failure ? Failure(mapper(state, _error!)) : this;
    }


    /// <summary>
    /// Discards the typed value and returns a non-generic <see cref="Result"/>.
    /// Preserves success or failure state and any associated <see cref="Error"/>.
    /// </summary>
    /// <returns>A non-generic <see cref="Result"/> with equivalent success or failure state.</returns>
    /// <exception cref="InvalidOperationException">The result is an uninitialized <see langword="default"/> value.</exception>
    /// <remarks>
    /// Use this when you need to pass a result to a method that accepts a non-generic <see cref="Result"/>,
    /// for example when aggregating results with <see cref="Result.Combine(System.ReadOnlySpan{Result})"/>.
    /// </remarks>
    [Pure]
    public Result DiscardValue()
    {
        ThrowIfUninitialized();
        return _state == ResultState.Success ? Result.Success() : Result.Failure(_error!);
    }



    /// <summary>Deconstructs the result into its success state, value, and optional error.</summary>
    /// <param name="isSuccess">When this method returns, contains <see langword="true"/> if the result succeeded; otherwise, <see langword="false"/>.</param>
    /// <param name="value">When this method returns, contains the success value if successful; otherwise, the default value for <typeparamref name="TValue"/>.</param>
    /// <param name="error">When this method returns, contains the associated <see cref="Error"/> if failed; otherwise, <see langword="null"/>.</param>
    public void Deconstruct(out bool isSuccess, out TValue? value, out Error? error)
    {
        isSuccess = _state == ResultState.Success;
        value = _value;
        error = _state == ResultState.Success ? null : _error ?? WellKnownErrors.UninitializedError;
    }

    /// <summary>Deconstructs the result into success flag and error, ignoring the value. Useful when the value is not needed.</summary>
    /// <param name="isSuccess">When this method returns, contains <see langword="true"/> if the result succeeded; otherwise, <see langword="false"/>.</param>
    /// <param name="error">When this method returns, contains the associated <see cref="Error"/> if failed; otherwise, <see langword="null"/>.</param>
    public void Deconstruct(out bool isSuccess, out Error? error)
    {
        isSuccess = _state == ResultState.Success;
        error = _state == ResultState.Success ? null : _error ?? WellKnownErrors.UninitializedError;
    }


    /// <summary>
    /// Determines whether this result is equal to another result by comparing state,
    /// error (when both are failures), and value (when both are successes).
    /// </summary>
    /// <param name="other">The other result to compare against, passed by readonly reference.</param>
    /// <returns><see langword="true"/> if both results represent the same outcome; otherwise, <see langword="false"/>.</returns>
    /// <remarks>
    /// The parameter is passed by reference (<c>in</c>) to avoid copying the struct,
    /// which is important for large value types such as <c>Result&lt;decimal&gt;</c> or
    /// <c>Result&lt;(T1, T2, T3)&gt;</c>.
    /// </remarks>
    public bool Equals(in Result<TValue> other)
    {
        if (_state != other._state) return false;
        if (_state == ResultState.Failure) return Equals(_error, other._error);
        if (_state == ResultState.Success) return EqualityComparer<TValue>.Default.Equals(_value!, other._value!);
        return true;
    }

    /// <summary>
    /// Satisfies <see cref="IEquatable{T}"/> by forwarding to the <c>in</c> overload.
    /// </summary>
    /// <param name="other">The other result to compare against.</param>
    /// <returns><see langword="true"/> if both results represent the same outcome; otherwise, <see langword="false"/>.</returns>
    /// <remarks>
    /// This overload exists solely to satisfy the <see cref="IEquatable{T}"/> interface contract,
    /// which does not allow <c>in</c> parameters. The actual comparison logic lives in
    /// <see cref="Equals(in Result{TValue})"/>, which avoids copying the struct.
    /// Prefer calling the <c>in</c> overload directly, or use the <c>==</c> operator.
    /// </remarks>
    public bool Equals(Result<TValue> other) => Equals(in other);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is Result<TValue> other && Equals(in other);

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        return _state switch
        {
            // Stryker disable once NullCoalescing : _error is guaranteed non-null when _state is Failure
            ResultState.Failure => HashCode.Combine(_state, _error?.GetHashCode() ?? 0),
            // Stryker disable once Boolean : _value is guaranteed non-null when _state is Success
            ResultState.Success => HashCode.Combine(_state, _value is null ? 0 : EqualityComparer<TValue>.Default.GetHashCode(_value)),
            _ => HashCode.Combine(_state)
        };
    }

    /// <summary>Determines whether two <see cref="Result{TValue}"/> instances are equal.</summary>
    /// <param name="left">The first result to compare.</param>
    /// <param name="right">The second result to compare.</param>
    /// <returns><see langword="true"/> if both instances are equal; otherwise, <see langword="false"/>.</returns>
    public static bool operator ==(in Result<TValue> left, in Result<TValue> right) => left.Equals(in right);

    /// <summary>Determines whether two <see cref="Result{TValue}"/> instances are not equal.</summary>
    /// <param name="left">The first result to compare.</param>
    /// <param name="right">The second result to compare.</param>
    /// <returns><see langword="true"/> if the instances are not equal; otherwise, <see langword="false"/>.</returns>
    public static bool operator !=(in Result<TValue> left, in Result<TValue> right) => !left.Equals(in right);


    /// <summary>Converts a value implicitly into a successful <see cref="Result{TValue}"/>.</summary>
    /// <param name="value">The value to wrap in a successful result.</param>
    /// <returns>A successful <see cref="Result{TValue}"/> wrapping <paramref name="value"/>.</returns>
    public static implicit operator Result<TValue>(TValue value) => Success(value);

    /// <summary>Converts an <see cref="Error"/> implicitly into a failed <see cref="Result{TValue}"/>.</summary>
    /// <param name="error">The error to wrap in a failed result.</param>
    /// <returns>A failed <see cref="Result{TValue}"/> associated with <paramref name="error"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="error"/> is <see langword="null"/>.</exception>
    public static implicit operator Result<TValue>(Error error) => Failure(error);

    /// <summary>
    /// Converts a typed <see cref="Result{TValue}"/> implicitly to a non-generic <see cref="Result"/>,
    /// preserving the outcome state and error while discarding the typed value.
    /// </summary>
    /// <param name="result">The typed result to convert.</param>
    /// <returns>A non-generic <see cref="Result"/> with the same outcome state and error, or <see langword="default"/> when uninitialized.</returns>
    public static implicit operator Result(in Result<TValue> result) =>
        result._state switch
        {
            ResultState.Success => Result.Success(),
            ResultState.Failure => Result.Failure(result._error!),
            _ => default
        };

    /// <inheritdoc/>
    public override string ToString() => _state switch
    {
        ResultState.Success => $"Success({_value})",
        ResultState.Failure => $"Failure({_error})",
        _ => "Uninitialized"
    };

    private string GetDebuggerDisplay() => _state switch
    {
        ResultState.Success => $"Success ({_value})",
        ResultState.Failure => $"Failure ({_error?.Code})",
        _ => "Uninitialized"
    };

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    internal void ThrowIfUninitialized()
    {
        if (_state == ResultState.Uninitialized)
            ResultThrowHelper.ThrowUninitializedOfT();
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    internal void EnsureInitialized() => ThrowIfUninitialized();
}



