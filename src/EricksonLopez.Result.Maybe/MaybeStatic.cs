// Copyright © Erickson Lopez. MIT License.
using System.Diagnostics.Contracts;
using System.Runtime.CompilerServices;

namespace EricksonLopez.Result.Maybe;

/// <summary>
/// Provides type-inferred static factory methods for creating <see cref="Maybe{T}"/> instances.
/// </summary>
public static class Maybe
{
    /// <summary>
    /// Creates a <see cref="Maybe{T}"/> containing <paramref name="value"/> if not <see langword="null"/>;
    /// otherwise returns <see cref="Maybe{T}.None"/>.
    /// </summary>
    /// <typeparam name="T">The underlying value type.</typeparam>
    /// <param name="value">The optional value to wrap.</param>
    /// <returns>A <see cref="Maybe{T}"/> containing <paramref name="value"/> when non-null; otherwise <see cref="Maybe{T}.None"/>.</returns>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Maybe<T> From<T>(T? value) => Maybe<T>.From(value);

    /// <summary>
    /// Creates a <see cref="Maybe{T}"/> from a nullable value type <see cref="System.Nullable{T}"/>.
    /// </summary>
    /// <typeparam name="T">The underlying struct value type.</typeparam>
    /// <param name="value">The nullable struct value to wrap.</param>
    /// <returns>A <see cref="Maybe{T}"/> containing <c>value.Value</c> when <c>value.HasValue</c>; otherwise <see cref="Maybe{T}.None"/>.</returns>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Maybe<T> From<T>(T? value) where T : struct
        => value.HasValue ? Maybe<T>.Some(value.Value) : Maybe<T>.None;

    /// <summary>
    /// Creates a <see cref="Maybe{T}"/> explicitly wrapping <paramref name="value"/> as present (<c>HasValue == true</c>).
    /// </summary>
    /// <typeparam name="T">The underlying value type.</typeparam>
    /// <param name="value">The value to wrap.</param>
    /// <returns>A <see cref="Maybe{T}"/> with <see cref="Maybe{T}.HasValue"/> equal to <see langword="true"/>.</returns>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Maybe<T> Some<T>(T value) => Maybe<T>.Some(value);

    /// <summary>
    /// Returns an empty <see cref="Maybe{T}"/> with no value.
    /// </summary>
    /// <typeparam name="T">The underlying value type.</typeparam>
    /// <returns><see cref="Maybe{T}.None"/>.</returns>
    [Pure]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Maybe<T> None<T>() => Maybe<T>.None;
}
