// Copyright © Erickson Lopez. MIT License.

namespace EricksonLopez.Result;

/// <summary>
/// Provides stable, AOT-safe PascalCase string representations of error-related enums without reflection or boxing.
/// </summary>
public static class ErrorEnumStrings
{
    /// <summary>
    /// Returns the PascalCase string representation for an <see cref="ErrorType"/> value.
    /// </summary>
    /// <param name="type">The error type value to convert.</param>
    /// <returns>The PascalCase string representation of <paramref name="type"/>.</returns>
    public static string ErrorTypeToString(ErrorType type) => type switch
    {
        ErrorType.Failure => "Failure",
        ErrorType.Validation => "Validation",
        ErrorType.NotFound => "NotFound",
        ErrorType.Conflict => "Conflict",
        ErrorType.Unauthorized => "Unauthorized",
        ErrorType.Forbidden => "Forbidden",
        ErrorType.Unavailable => "Unavailable",
        ErrorType.Unexpected => "Unexpected",
        ErrorType.Domain => "Domain",
        ErrorType.Infrastructure => "Infrastructure",
        ErrorType.Custom => "Custom",
        _ => "Failure"
    };

    /// <summary>
    /// Returns the PascalCase string representation for an <see cref="ErrorSeverity"/> value.
    /// </summary>
    /// <param name="severity">The error severity value to convert.</param>
    /// <returns>The PascalCase string representation of <paramref name="severity"/>.</returns>
    public static string ErrorSeverityToString(ErrorSeverity severity) => severity switch
    {
        ErrorSeverity.Info => "Info",
        ErrorSeverity.Warning => "Warning",
        ErrorSeverity.Error => "Error",
        ErrorSeverity.Critical => "Critical",
        _ => "Error"
    };

    /// <summary>
    /// Returns the PascalCase string representation for an <see cref="ErrorRetryability"/> value.
    /// </summary>
    /// <param name="retryability">The error retryability value to convert.</param>
    /// <returns>The PascalCase string representation of <paramref name="retryability"/>.</returns>
    public static string ErrorRetryabilityToString(ErrorRetryability retryability) => retryability switch
    {
        ErrorRetryability.NotApplicable => "NotApplicable",
        ErrorRetryability.Transient => "Transient",
        ErrorRetryability.Permanent => "Permanent",
        _ => "NotApplicable"
    };
}
