// Copyright © Erickson Lopez. MIT License.
namespace EricksonLopez.Result;

/// <summary>
/// Defines a compile-time factory contract for constructing strongly-typed failed result outcomes
/// without runtime reflection or boxing inside generic pipeline behaviors.
/// </summary>
/// <typeparam name="TSelf">The concrete result type implementing the factory.</typeparam>
public interface IResultFactory<TSelf> : IResultOutcome
    where TSelf : IResultFactory<TSelf>
{
    /// <summary>
    /// Creates a failed instance of <typeparamref name="TSelf"/> containing the specified <paramref name="error"/>.
    /// </summary>
    /// <param name="error">The error describing why the operation failed.</param>
    /// <returns>A failed <typeparamref name="TSelf"/> instance.</returns>
    static abstract TSelf CreateFailure(Error error);
}
