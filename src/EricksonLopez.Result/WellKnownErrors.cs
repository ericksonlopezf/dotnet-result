// Copyright © Erickson Lopez. MIT License.
using System;

namespace EricksonLopez.Result;

/// <summary>
/// Provides well-known error codes and system error constants used by the Result framework.
/// </summary>
public static class WellKnownErrors
{
    /// <summary>
    /// Represents the error code used when multiple results are combined and one or more failures occur.
    /// </summary>
    public const string CombinedFailuresCode = "Result.CombinedErrors";

    /// <summary>
    /// Gets the error instance returned when an uninitialized default result is accessed.
    /// </summary>
    /// <remarks>
    /// Constructed as a sentinel error so static initialization never captures an ambient
    /// <see cref="System.Diagnostics.Activity.Current"/> and <see cref="Error.TraceId"/> remains
    /// <see langword="null"/>.
    /// </remarks>
    public static readonly Error UninitializedError = Error.CreateSentinel(
        "Result.Uninitialized",
        "Cannot access an uninitialized default Result.",
        ErrorType.Unexpected,
        ErrorSeverity.Critical,
        ErrorRetryability.NotApplicable);
}

