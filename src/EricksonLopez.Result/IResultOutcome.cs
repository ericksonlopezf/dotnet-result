// Copyright © Erickson Lopez. MIT License.
using System.Diagnostics.CodeAnalysis;

namespace EricksonLopez.Result;

/// <summary>
/// Defines the foundational contract for all Result outcomes.
/// Named IResultOutcome to avoid name collision with Microsoft.AspNetCore.Http.IResult.
/// </summary>
public interface IResultOutcome
{
    /// <summary>Gets a value indicating whether the operation succeeded.</summary>
    bool IsSuccess { get; }

    /// <summary>Gets a value indicating whether the operation failed.</summary>
    bool IsFailure { get; }

    /// <summary>
    /// Gets a value indicating whether this result is an uninitialized default value
    /// (i.e., constructed via <c>default(Result)</c> or <c>default(Result&lt;T&gt;)</c>
    /// instead of through <c>Result.Success()</c> or <c>Result.Failure(Error)</c>).
    /// </summary>
    bool IsUninitialized { get; }

    /// <summary>
    /// Gets the error associated with a failed result, or <see langword="null"/> when <see cref="IsFailure"/> is <see langword="false"/>
    /// (including successful and uninitialized states).
    /// </summary>
    Error? Error { get; }

    /// <summary>Gets the raw underlying value of a successful generic result, or <see langword="null"/> if non-generic or failed.</summary>
    object? RawValue { get; }

    /// <summary>
    /// Attempts to extract the strongly-typed underlying value of a successful generic result.
    /// <see cref="Result{TValue}"/> overrides this member to extract value-type payloads without boxing;
    /// custom implementations inheriting the default interface implementation read <see cref="RawValue"/>.
    /// </summary>
    /// <typeparam name="T">The target type to extract.</typeparam>
    /// <param name="value">When this method returns <see langword="true"/>, contains the extracted value; otherwise, the default value of <typeparamref name="T"/>.</param>
    /// <returns><see langword="true"/> if the result is successful and carries a value compatible with <typeparamref name="T"/>; otherwise, <see langword="false"/>.</returns>
    bool TryGetRawValue<T>([MaybeNullWhen(false)] out T value)
    {
        if (IsSuccess)
        {
            var raw = RawValue;
            if (raw is T typedValue)
            {
                value = typedValue;
                return true;
            }

            if (raw is null && default(T) is null)
            {
                value = default!;
                return true;
            }
        }

        value = default;
        return false;
    }
}
