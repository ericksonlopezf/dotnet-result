// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Diagnostics.Contracts;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace EricksonLopez.Result.Maybe;

/// <summary>
/// Represents an optional value of type <typeparamref name="T"/> with zero heap allocation.
/// </summary>
/// <typeparam name="T">The underlying value type.</typeparam>
/// <remarks>
/// An uninitialized <c>default(Maybe&lt;T&gt;)</c> is identical to <see cref="None"/> (<see cref="HasValue"/> is
/// <see langword="false"/> and <see cref="HasNoValue"/> is <see langword="true"/>).
/// </remarks>
[StructLayout(LayoutKind.Auto)]
public readonly struct Maybe<T> : IEquatable<Maybe<T>>
{
    private readonly bool _hasValue;
    private readonly T _value;

    /// <summary>Gets a value indicating whether this instance contains a value.</summary>
    public bool HasValue => _hasValue;

    /// <summary>Gets a value indicating whether this instance does not contain a value.</summary>
    public bool HasNoValue => !_hasValue;

    /// <summary>
    /// Gets the underlying value if present; otherwise throws an <see cref="InvalidOperationException"/>.
    /// </summary>
    /// <exception cref="InvalidOperationException">The instance does not contain a value.</exception>
    public T Value
    {
        get
        {
            if (!_hasValue)
                throw new InvalidOperationException("Cannot access Value when Maybe has no value.");
            return _value!;
        }
    }

    /// <summary>Gets an empty <see cref="Maybe{T}"/> with no value.</summary>
    public static Maybe<T> None => default;

    /// <summary>
    /// Creates a <see cref="Maybe{T}"/> containing the specified value, or <see cref="None"/> if <see langword="null"/>.
    /// </summary>
    /// <param name="value">The optional value to wrap.</param>
    /// <returns>A <see cref="Maybe{T}"/> containing <paramref name="value"/> if not <see langword="null"/>; otherwise <see cref="None"/>.</returns>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Maybe<T> From(T? value)
    {
        if (value is null)
            return None;

        return new Maybe<T>(value);
    }

    /// <summary>
    /// Creates a <see cref="Maybe{T}"/> unconditionally wrapping <paramref name="value"/> with <see cref="HasValue"/> equal to <see langword="true"/>,
    /// preserving nullable payload values in lawful functor projections.
    /// </summary>
    /// <param name="value">The value to wrap.</param>
    /// <returns>A present <see cref="Maybe{T}"/> containing <paramref name="value"/>.</returns>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Maybe<T> Some(T value) => new(value);

    private Maybe(T value)
    {
        _hasValue = true;
        _value = value;
    }

    /// <summary>Attempts to retrieve the underlying value if present.</summary>
    /// <param name="value">When this method returns <see langword="true"/>, contains the present value; otherwise, the default value for <typeparamref name="T"/>.</param>
    /// <returns><see langword="true"/> if a value is present; otherwise, <see langword="false"/>.</returns>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryGetValue([MaybeNullWhen(false)] out T value)
    {
        value = _value;
        return _hasValue;
    }

    /// <summary>Returns the underlying value if present; otherwise returns <paramref name="defaultValue"/>.</summary>
    /// <param name="defaultValue">The fallback value to return when this instance has no value.</param>
    /// <returns>The present value when <see cref="HasValue"/> is <see langword="true"/>; otherwise, <paramref name="defaultValue"/>.</returns>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public T GetValueOrDefault(T defaultValue)
        => _hasValue ? _value! : defaultValue;

    /// <summary>Returns the underlying value if present; otherwise invokes <paramref name="fallback"/>.</summary>
    /// <param name="fallback">The function invoked to compute a fallback value when this instance is empty.</param>
    /// <returns>The present value when <see cref="HasValue"/> is <see langword="true"/>; otherwise, the value produced by <paramref name="fallback"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="fallback"/> is <see langword="null"/>.</exception>
    [Pure]
    public T GetValueOrFallback(Func<T> fallback)
    {
        ArgumentNullException.ThrowIfNull(fallback);
        return _hasValue ? _value! : fallback();
    }

    /// <summary>Returns the underlying value if present; otherwise invokes <paramref name="fallback"/> with closure-free <paramref name="state"/>.</summary>
    /// <typeparam name="TState">The type of the state value passed to <paramref name="fallback"/>.</typeparam>
    /// <param name="state">The state value forwarded to <paramref name="fallback"/> to avoid closure allocations.</param>
    /// <param name="fallback">The function invoked to compute a fallback value when this instance is empty.</param>
    /// <returns>The present value when <see cref="HasValue"/> is <see langword="true"/>; otherwise, the value produced by <paramref name="fallback"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="fallback"/> is <see langword="null"/>.</exception>
    [Pure]
    public T GetValueOrFallback<TState>(TState state, Func<TState, T> fallback)
    {
        ArgumentNullException.ThrowIfNull(fallback);
        return _hasValue ? _value! : fallback(state);
    }

    /// <summary>
    /// Lawfully maps the present value using <paramref name="mapper"/> (preserving <see cref="HasValue"/> even when <typeparamref name="TNext"/> is nullable);
    /// returns <see cref="Maybe{TNext}.None"/> when this instance has no value.
    /// Use <see cref="MapOptional{TNext}(Func{T, TNext})"/> when <see langword="null"/> projections should collapse to <see cref="Maybe{TNext}.None"/>.
    /// </summary>
    /// <typeparam name="TNext">The projected value type.</typeparam>
    /// <param name="mapper">The transformation function applied to the present value.</param>
    /// <returns>A present <see cref="Maybe{TNext}"/> containing the mapped value when <see cref="HasValue"/> is <see langword="true"/>; otherwise, <see cref="Maybe{TNext}.None"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="mapper"/> is <see langword="null"/>.</exception>
    [Pure]
    public Maybe<TNext> Map<TNext>(Func<T, TNext> mapper)
    {
        ArgumentNullException.ThrowIfNull(mapper);
        return _hasValue ? Maybe<TNext>.Some(mapper(_value!)) : Maybe<TNext>.None;
    }

    /// <summary>
    /// Lawfully maps the present value with closure-free <paramref name="state"/>.
    /// </summary>
    /// <typeparam name="TState">The type of the state value passed to <paramref name="mapper"/>.</typeparam>
    /// <typeparam name="TNext">The projected value type.</typeparam>
    /// <param name="state">The state value forwarded to <paramref name="mapper"/> to avoid closure allocations.</param>
    /// <param name="mapper">The transformation function applied to <paramref name="state"/> and the present value.</param>
    /// <returns>A present <see cref="Maybe{TNext}"/> containing the mapped value when <see cref="HasValue"/> is <see langword="true"/>; otherwise, <see cref="Maybe{TNext}.None"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="mapper"/> is <see langword="null"/>.</exception>
    [Pure]
    public Maybe<TNext> Map<TState, TNext>(TState state, Func<TState, T, TNext> mapper)
    {
        ArgumentNullException.ThrowIfNull(mapper);
        return _hasValue ? Maybe<TNext>.Some(mapper(state, _value!)) : Maybe<TNext>.None;
    }

    /// <summary>
    /// Maps the present value using <paramref name="mapper"/>, collapsing <see langword="null"/> results into <see cref="Maybe{TNext}.None"/>.
    /// </summary>
    /// <typeparam name="TNext">The projected value type.</typeparam>
    /// <param name="mapper">The transformation function applied to the present value.</param>
    /// <returns>A <see cref="Maybe{TNext}"/> containing the mapped non-null value, or <see cref="Maybe{TNext}.None"/> if empty or mapped to <see langword="null"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="mapper"/> is <see langword="null"/>.</exception>
    [Pure]
    public Maybe<TNext> MapOptional<TNext>(Func<T, TNext?> mapper)
    {
        ArgumentNullException.ThrowIfNull(mapper);
        return _hasValue ? Maybe<TNext>.From(mapper(_value!)) : Maybe<TNext>.None;
    }

    /// <summary>
    /// Maps the present value with closure-free <paramref name="state"/>, collapsing <see langword="null"/> results into <see cref="Maybe{TNext}.None"/>.
    /// </summary>
    /// <typeparam name="TState">The type of the state value passed to <paramref name="mapper"/>.</typeparam>
    /// <typeparam name="TNext">The projected value type.</typeparam>
    /// <param name="state">The state value forwarded to <paramref name="mapper"/> to avoid closure allocations.</param>
    /// <param name="mapper">The transformation function applied to <paramref name="state"/> and the present value.</param>
    /// <returns>A <see cref="Maybe{TNext}"/> containing the mapped non-null value, or <see cref="Maybe{TNext}.None"/> if empty or mapped to <see langword="null"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="mapper"/> is <see langword="null"/>.</exception>
    [Pure]
    public Maybe<TNext> MapOptional<TState, TNext>(TState state, Func<TState, T, TNext?> mapper)
    {
        ArgumentNullException.ThrowIfNull(mapper);
        return _hasValue ? Maybe<TNext>.From(mapper(state, _value!)) : Maybe<TNext>.None;
    }

    /// <summary>Binds to another <see cref="Maybe{TNext}"/> if present; otherwise returns <see cref="Maybe{TNext}.None"/>.</summary>
    /// <typeparam name="TNext">The value type of the bound <see cref="Maybe{TNext}"/>.</typeparam>
    /// <param name="bind">The function producing the next optional value when present.</param>
    /// <returns>The <see cref="Maybe{TNext}"/> produced by <paramref name="bind"/> when present; otherwise, <see cref="Maybe{TNext}.None"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="bind"/> is <see langword="null"/>.</exception>
    [Pure]
    public Maybe<TNext> Bind<TNext>(Func<T, Maybe<TNext>> bind)
    {
        ArgumentNullException.ThrowIfNull(bind);
        return _hasValue ? bind(_value!) : Maybe<TNext>.None;
    }

    /// <summary>Binds to another <see cref="Maybe{TNext}"/> with closure-free <paramref name="state"/>.</summary>
    /// <typeparam name="TState">The type of the state value passed to <paramref name="bind"/>.</typeparam>
    /// <typeparam name="TNext">The value type of the bound <see cref="Maybe{TNext}"/>.</typeparam>
    /// <param name="state">The state value forwarded to <paramref name="bind"/> to avoid closure allocations.</param>
    /// <param name="bind">The function producing the next optional value from <paramref name="state"/> and the present value.</param>
    /// <returns>The <see cref="Maybe{TNext}"/> produced by <paramref name="bind"/> when present; otherwise, <see cref="Maybe{TNext}.None"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="bind"/> is <see langword="null"/>.</exception>
    [Pure]
    public Maybe<TNext> Bind<TState, TNext>(TState state, Func<TState, T, Maybe<TNext>> bind)
    {
        ArgumentNullException.ThrowIfNull(bind);
        return _hasValue ? bind(state, _value!) : Maybe<TNext>.None;
    }

    /// <summary>Matches either branch depending on whether this instance has a value.</summary>
    /// <typeparam name="TOut">The output type produced by the branch functions.</typeparam>
    /// <param name="onValue">The function invoked with the value when present.</param>
    /// <param name="onNone">The function invoked when this instance is empty.</param>
    /// <returns>The value returned by whichever branch executes.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="onValue"/> or <paramref name="onNone"/> is <see langword="null"/>.</exception>
    [Pure]
    public TOut Match<TOut>(Func<T, TOut> onValue, Func<TOut> onNone)
    {
        ArgumentNullException.ThrowIfNull(onValue);
        ArgumentNullException.ThrowIfNull(onNone);
        return _hasValue ? onValue(_value!) : onNone();
    }

    /// <summary>Matches either branch with closure-free <paramref name="state"/>.</summary>
    /// <typeparam name="TState">The type of the state value passed to the branch functions.</typeparam>
    /// <typeparam name="TOut">The output type produced by the branch functions.</typeparam>
    /// <param name="state">The state value forwarded to the branch functions to avoid closure allocations.</param>
    /// <param name="onValue">The function invoked with <paramref name="state"/> and the value when present.</param>
    /// <param name="onNone">The function invoked with <paramref name="state"/> when this instance is empty.</param>
    /// <returns>The value returned by whichever branch executes.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="onValue"/> or <paramref name="onNone"/> is <see langword="null"/>.</exception>
    [Pure]
    public TOut Match<TState, TOut>(TState state, Func<TState, T, TOut> onValue, Func<TState, TOut> onNone)
    {
        ArgumentNullException.ThrowIfNull(onValue);
        ArgumentNullException.ThrowIfNull(onNone);
        return _hasValue ? onValue(state, _value!) : onNone(state);
    }

    /// <summary>Filters the value against <paramref name="predicate"/>; returns <see cref="None"/> if the predicate fails.</summary>
    /// <param name="predicate">The condition that a present value must satisfy.</param>
    /// <returns>This instance if it has a value satisfying <paramref name="predicate"/>; otherwise, <see cref="None"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="predicate"/> is <see langword="null"/>.</exception>
    [Pure]
    public Maybe<T> Ensure(Func<T, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        if (!_hasValue || !predicate(_value!))
            return None;
        return this;
    }

    /// <summary>Filters the value against <paramref name="predicate"/> with closure-free <paramref name="state"/>.</summary>
    /// <typeparam name="TState">The type of the state value passed to <paramref name="predicate"/>.</typeparam>
    /// <param name="state">The state value forwarded to <paramref name="predicate"/> to avoid closure allocations.</param>
    /// <param name="predicate">The condition that a present value must satisfy.</param>
    /// <returns>This instance if it has a value satisfying <paramref name="predicate"/>; otherwise, <see cref="None"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="predicate"/> is <see langword="null"/>.</exception>
    [Pure]
    public Maybe<T> Ensure<TState>(TState state, Func<TState, T, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        if (!_hasValue || !predicate(state, _value!))
            return None;
        return this;
    }

    /// <summary>Converts this <see cref="Maybe{T}"/> to a <see cref="Result{T}"/>, using <paramref name="notFoundError"/> if empty.</summary>
    /// <param name="notFoundError">The error returned when this instance has no value.</param>
    /// <returns>A successful <see cref="Result{T}"/> containing the present value, or a failed result wrapping <paramref name="notFoundError"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="notFoundError"/> is <see langword="null"/>.</exception>
    [Pure]
    public Result<T> ToResult(Error notFoundError)
    {
        ArgumentNullException.ThrowIfNull(notFoundError);
        return _hasValue ? Result.Success(_value!) : Result.Failure<T>(notFoundError);
    }

    /// <summary>Converts this <see cref="Maybe{T}"/> to a <see cref="Result{T}"/>, using <paramref name="errorFactory"/> if empty.</summary>
    /// <param name="errorFactory">The factory invoked to create the failure error when this instance has no value.</param>
    /// <returns>A successful <see cref="Result{T}"/> containing the present value, or a failed result with the generated error.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="errorFactory"/> is <see langword="null"/> or returns <see langword="null"/> when this instance has no value.</exception>
    [Pure]
    public Result<T> ToResult(Func<Error> errorFactory)
    {
        ArgumentNullException.ThrowIfNull(errorFactory);
        return _hasValue ? Result.Success(_value!) : Result.Failure<T>(errorFactory());
    }

    /// <summary>Converts this <see cref="Maybe{T}"/> to a <see cref="Result{T}"/> with closure-free <paramref name="state"/>.</summary>
    /// <typeparam name="TState">The type of the state value passed to <paramref name="errorFactory"/>.</typeparam>
    /// <param name="state">The state value forwarded to <paramref name="errorFactory"/> to avoid closure allocations.</param>
    /// <param name="errorFactory">The factory invoked with <paramref name="state"/> to create the failure error when this instance has no value.</param>
    /// <returns>A successful <see cref="Result{T}"/> containing the present value, or a failed result with the generated error.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="errorFactory"/> is <see langword="null"/> or returns <see langword="null"/> when this instance has no value.</exception>
    [Pure]
    public Result<T> ToResult<TState>(TState state, Func<TState, Error> errorFactory)
    {
        ArgumentNullException.ThrowIfNull(errorFactory);
        return _hasValue ? Result.Success(_value!) : Result.Failure<T>(errorFactory(state));
    }

    /// <summary>Converts a nullable value implicitly into a <see cref="Maybe{T}"/>.</summary>
    /// <param name="value">The nullable value to wrap, or <see langword="null"/> for <see cref="None"/>.</param>
    /// <returns>A present <see cref="Maybe{T}"/> if <paramref name="value"/> is non-null; otherwise, <see cref="None"/>.</returns>
    public static implicit operator Maybe<T>(T? value) => From(value);

    /// <summary>Determines whether this instance is equal to another <see cref="Maybe{T}"/>.</summary>
    /// <param name="other">The other optional value to compare with.</param>
    /// <returns><see langword="true"/> if both instances are empty or both hold equal values; otherwise, <see langword="false"/>.</returns>
    public bool Equals(Maybe<T> other)
    {
        if (_hasValue != other._hasValue) return false;
        if (!_hasValue) return true;
        return EqualityComparer<T>.Default.Equals(_value!, other._value!);
    }

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is Maybe<T> other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => _hasValue ? HashCode.Combine(true, _value is null ? 0 : EqualityComparer<T>.Default.GetHashCode(_value)) : 0;

    /// <summary>Determines whether two <see cref="Maybe{T}"/> instances are equal.</summary>
    /// <param name="left">The first optional value to compare.</param>
    /// <param name="right">The second optional value to compare.</param>
    /// <returns><see langword="true"/> if both instances are equal; otherwise, <see langword="false"/>.</returns>
    public static bool operator ==(Maybe<T> left, Maybe<T> right) => left.Equals(right);

    /// <summary>Determines whether two <see cref="Maybe{T}"/> instances are not equal.</summary>
    /// <param name="left">The first optional value to compare.</param>
    /// <param name="right">The second optional value to compare.</param>
    /// <returns><see langword="true"/> if the instances are not equal; otherwise, <see langword="false"/>.</returns>
    public static bool operator !=(Maybe<T> left, Maybe<T> right) => !left.Equals(right);

    /// <inheritdoc/>
    public override string ToString() => _hasValue ? $"Some({_value})" : "None";
}
