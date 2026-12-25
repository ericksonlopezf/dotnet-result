// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Threading;
using System.Threading.Tasks;
using EricksonLopez.Result;
using FluentValidation.Results;

namespace EricksonLopez.Result.FluentValidation;

/// <summary>
/// Provides extension methods for converting FluentValidation <see cref="ValidationResult"/>
/// to <see cref="Result"/> and <see cref="Result{T}"/>.
/// </summary>
/// <remarks>
/// <para>
/// Converts validation failures into structured <see cref="Error"/> instances with:
/// <list type="bullet">
///   <item><description><see cref="ErrorType.Validation"/> type.</description></item>
///   <item><description>Error code from <see cref="ValidationFailure.ErrorCode"/> (or property name fallback).</description></item>
///   <item><description>Description from <see cref="ValidationFailure.ErrorMessage"/>.</description></item>
///   <item><description>Inner errors for each individual validation failure.</description></item>
///   <item><description>Metadata with property name, attempted value, and severity.</description></item>
/// </list>
/// </para>
/// <para>
/// ErrorCode behavior: FluentValidation sets <see cref="ValidationFailure.ErrorCode"/>
/// to the validator type name by default (for example, <c>"NotEmptyValidator"</c>,
/// <c>"GreaterThanValidator"</c>). This does not follow the <c>"Domain.Property"</c>
/// naming convention used by the rest of this library. When using default FluentValidation
/// validators, the generated error codes will be validator type names, not domain codes.
/// </para>
/// <para>
/// To produce domain-consistent error codes (e.g., <c>"Order.Customer.Required"</c>),
/// use FluentValidation's <c>.WithErrorCode()</c> extension on each rule:
/// <code>
/// RuleFor(x => x.Customer)
///     .NotEmpty()
///     .WithErrorCode("Order.Customer.Required");
/// </code>
/// Without <c>.WithErrorCode()</c>, the fallback is <c>"Validation.{PropertyName}"</c>
/// (e.g., <c>"Validation.Customer"</c>), which is better than a validator type name
/// but still not a fully qualified domain code.
/// </para>
/// <para>
/// Note: <see cref="ValidationFailure.CustomState"/> is not propagated to error
/// metadata. Use <c>ValidationFailure.CustomState</c> if you need structured data from
/// validators and access it before conversion, or set metadata via <c>.WithState()</c>
/// with a <see cref="Dictionary{TKey,TValue}"/> and
/// convert via a custom overload.
/// </para>
/// </remarks>
public static class FluentValidationResultExtensions
{
    /// <summary>
    /// Converts a <see cref="ValidationResult"/> to a non-generic <see cref="Result"/>.
    /// Returns <see cref="Result.Success()"/> if valid, or a structured validation failure if not.
    /// </summary>
    /// <param name="validationResult">The FluentValidation result to convert.</param>
    /// <returns>A <see cref="Result"/> representing the validation outcome.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="validationResult"/> is <see langword="null"/>.</exception>
    /// <example>
    /// <code>
    /// var validator = new OrderValidator();
    /// var result = validator.Validate(order).ToValidationResult();
    ///
    /// return result.Match(
    ///     onSuccess: () => "Valid",
    ///     onFailure: error => $"Invalid: {error.Description}"
    /// );
    /// </code>
    /// </example>
    public static Result ToValidationResult(this ValidationResult validationResult)
    {
        ArgumentNullException.ThrowIfNull(validationResult);
        if (validationResult.IsValid)
            return Result.Success();

        return Result.Failure(CreateValidationError(validationResult));
    }

    /// <summary>
    /// Converts a <see cref="ValidationResult"/> to a <see cref="Result{T}"/>.
    /// Returns <see cref="Result.Success{T}(T)"/> with the provided value if valid,
    /// or a structured validation failure if not.
    /// </summary>
    /// <typeparam name="T">The type of the value to wrap on success.</typeparam>
    /// <param name="validationResult">The FluentValidation result to convert.</param>
    /// <param name="value">The value to wrap in the result if validation succeeds.</param>
    /// <returns>A <see cref="Result{T}"/> representing the validation outcome.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="validationResult"/> is <see langword="null"/>.</exception>
    /// <example>
    /// <code>
    /// var validator = new OrderValidator();
    /// var result = validator.Validate(order).ToValidationResult(order);
    ///
    /// return result.Map(o => ProcessOrder(o));
    /// </code>
    /// </example>
    public static Result<T> ToValidationResult<T>(this ValidationResult validationResult, T value)
    {
        ArgumentNullException.ThrowIfNull(validationResult);
        if (validationResult.IsValid)
            return Result.Success(value);

        return Result.Failure<T>(CreateValidationError(validationResult));
    }

    /// <summary>
    /// Validates an object using the provided validator and returns a <see cref="Result"/>.
    /// </summary>
    /// <typeparam name="T">The type of the object to validate.</typeparam>
    /// <param name="validator">The FluentValidation validator.</param>
    /// <param name="instance">The object to validate.</param>
    /// <returns>A <see cref="Result"/> representing the validation outcome.</returns>
    /// <remarks>
    /// Named <c>ValidateToResult</c> instead of <c>Validate</c> to avoid method resolution
    /// ambiguity with FluentValidation's own <c>IValidator&lt;T&gt;.Validate(T)</c> when both
    /// the <c>FluentValidation</c> and <c>EricksonLopez.Result.FluentValidation</c> namespaces
    /// are imported.
    /// </remarks>
    public static Result ValidateToResult<T>(this global::FluentValidation.IValidator<T> validator, T instance)
    {
        var validationResult = validator.Validate(instance);
        return validationResult.ToValidationResult();
    }

    /// <summary>
    /// Validates an object using the provided validator and returns a <see cref="Result{T}"/>
    /// wrapping the validated instance on success.
    /// </summary>
    /// <typeparam name="T">The type of the object to validate.</typeparam>
    /// <param name="validator">The FluentValidation validator.</param>
    /// <param name="instance">The object to validate.</param>
    /// <returns>A <see cref="Result{T}"/> wrapping <paramref name="instance"/> on success, or a validation failure.</returns>
    public static Result<T> ValidateToResultWithValue<T>(this global::FluentValidation.IValidator<T> validator, T instance)
    {
        var validationResult = validator.Validate(instance);
        return validationResult.ToValidationResult(instance);
    }

    /// <summary>
    /// Validates an object asynchronously and returns a <see cref="Result"/>.
    /// </summary>
    /// <typeparam name="T">The type of the object to validate.</typeparam>
    /// <param name="validator">The FluentValidation validator.</param>
    /// <param name="instance">The object to validate.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the validation operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains a <see cref="Result"/> representing the validation outcome.</returns>
    /// <remarks>
    /// Named <c>ValidateToResultAsync</c> instead of <c>ValidateAsync</c> to avoid method resolution
    /// ambiguity with FluentValidation's own <c>IValidator&lt;T&gt;.ValidateAsync(T)</c>.
    /// </remarks>
    public static async Task<Result> ValidateToResultAsync<T>(
        this global::FluentValidation.IValidator<T> validator,
        T instance,
        CancellationToken cancellationToken = default)
    {
        // Stryker disable once Boolean : ConfigureAwait(false) equivalent mutation
        var validationResult = await validator.ValidateAsync(instance, cancellationToken).ConfigureAwait(false);
        return validationResult.ToValidationResult();
    }

    /// <summary>
    /// Validates an object asynchronously and returns a <see cref="Result{T}"/>
    /// wrapping the validated instance on success.
    /// </summary>
    /// <typeparam name="T">The type of the object to validate.</typeparam>
    /// <param name="validator">The FluentValidation validator.</param>
    /// <param name="instance">The object to validate.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the validation operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains a <see cref="Result{T}"/> wrapping <paramref name="instance"/> on success, or a validation failure.</returns>
    public static async Task<Result<T>> ValidateToResultWithValueAsync<T>(
        this global::FluentValidation.IValidator<T> validator,
        T instance,
        CancellationToken cancellationToken = default)
    {
        // Stryker disable once Boolean : ConfigureAwait(false) equivalent mutation
        var validationResult = await validator.ValidateAsync(instance, cancellationToken).ConfigureAwait(false);
        return validationResult.ToValidationResult(instance);
    }

    /// <summary>
    /// Integrates validation into a Result pipeline. Validates the value of a successful
    /// <see cref="Result{T}"/> and returns a validation failure if invalid.
    /// </summary>
    /// <typeparam name="T">The type of the value to validate.</typeparam>
    /// <param name="result">The result containing the value to validate, passed by readonly reference.</param>
    /// <param name="validator">The FluentValidation validator.</param>
    /// <returns>The original result if valid, or a validation failure result.</returns>
    /// <exception cref="InvalidOperationException"><paramref name="result"/> is an uninitialized <see langword="default"/> value.</exception>
    /// <example>
    /// <code>
    /// var result = await GetOrderAsync()
    ///     .EnsureValid(new OrderValidator())
    ///     .Map(order => ProcessOrder(order));
    /// </code>
    /// </example>
    public static Result<T> EnsureValid<T>(this in Result<T> result, global::FluentValidation.IValidator<T> validator)
    {
        if (result.IsUninitialized) throw new System.InvalidOperationException("Cannot operate on an uninitialized default Result<TValue>. Always construct Result<TValue> via Result.Success(value) or Result.Failure(error).");
        if (result.IsFailure) return result;

        var validationResult = validator.Validate(result.Value);
        if (validationResult.IsValid) return result;

        return Result.Failure<T>(CreateValidationError(validationResult));
    }

    /// <summary>
    /// Integrates validation asynchronously into a Result pipeline.
    /// </summary>
    /// <typeparam name="T">The type of the value to validate.</typeparam>
    /// <param name="resultTask">The task returning the result containing the value to validate.</param>
    /// <param name="validator">The FluentValidation validator.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the validation operation.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains the original result if valid, or a validation failure result.</returns>
    /// <exception cref="InvalidOperationException">The awaited result is an uninitialized <see langword="default"/> value.</exception>
    public static async Task<Result<T>> EnsureValidAsync<T>(
        this Task<Result<T>> resultTask,
        global::FluentValidation.IValidator<T> validator,
        CancellationToken cancellationToken = default)
    {
        // Stryker disable once Boolean : ConfigureAwait(false) equivalent mutation
        var result = await resultTask.ConfigureAwait(false);
        if (result.IsUninitialized) throw new System.InvalidOperationException("Cannot operate on an uninitialized default Result<TValue>. Always construct Result<TValue> via Result.Success(value) or Result.Failure(error).");
        if (result.IsFailure) return result;

        // Stryker disable once Boolean : ConfigureAwait(false) equivalent mutation
        var validationResult = await validator.ValidateAsync(result.Value, cancellationToken).ConfigureAwait(false);
        if (validationResult.IsValid) return result;

        return Result.Failure<T>(CreateValidationError(validationResult));
    }


    private static Error CreateValidationError(ValidationResult validationResult)
    {
        var failures = validationResult.Errors;
        var innerErrors = new Error[failures.Count];

        for (int i = 0; i < failures.Count; i++)
        {
            var failure = failures[i];
            var errorCode = !string.IsNullOrWhiteSpace(failure.ErrorCode)
                ? failure.ErrorCode
                : string.IsNullOrWhiteSpace(failure.PropertyName)
                    ? "Validation.Model"
                    : $"Validation.{failure.PropertyName}";

            bool sensitiveProperty = IsSensitivePropertyName(failure.PropertyName);
            var builder = Error.Create(errorCode, failure.ErrorMessage)
                .WithType(ErrorType.Validation)
                .WithSeverity(MapSeverity(failure.Severity))
                .WithMetadata("propertyName", failure.PropertyName ?? string.Empty);

            if (failure.AttemptedValue is not null)
            {
                var value = sensitiveProperty ? "[REDACTED]" : failure.AttemptedValue;
                builder = builder.WithMetadata("attemptedValue", value);
            }

            if (failure.FormattedMessagePlaceholderValues != null)
            {
                bool sensitiveComparison = failure.FormattedMessagePlaceholderValues.TryGetValue("ComparisonProperty", out var comparisonProp)
                    && IsSensitivePropertyName(comparisonProp?.ToString());

                foreach (var kvp in failure.FormattedMessagePlaceholderValues)
                {
                    if (kvp.Value is not null && kvp.Key is not ("PropertyName" or "PropertyValue"))
                    {
                        object safePlaceholderValue = (kvp.Key == "ComparisonValue" && (sensitiveProperty || sensitiveComparison))
                            || IsSensitivePropertyName(kvp.Key)
                            ? "[REDACTED]"
                            : kvp.Value;
                        builder = builder.WithMetadata($"placeholder.{kvp.Key}", safePlaceholderValue);
                    }
                }
            }

            innerErrors[i] = builder.Build();
        }

        return Error.Create(
                "Validation.Failed",
                $"{failures.Count} validation error(s) occurred.")
            .WithType(ErrorType.Validation)
            .WithSeverity(ErrorSeverity.Warning)
            .WithInnerErrors(innerErrors)
            .Build();
    }

    private static ErrorSeverity MapSeverity(global::FluentValidation.Severity severity) => severity switch
    {
        global::FluentValidation.Severity.Error => ErrorSeverity.Error,
        global::FluentValidation.Severity.Warning => ErrorSeverity.Warning,
        global::FluentValidation.Severity.Info => ErrorSeverity.Info,
        _ => ErrorSeverity.Error
    };

    private static bool IsSensitivePropertyName(string? propertyName)
    {
        if (string.IsNullOrEmpty(propertyName)) return false;
        return propertyName.Contains("password", StringComparison.OrdinalIgnoreCase)
            || propertyName.Contains("passwd", StringComparison.OrdinalIgnoreCase)
            || string.Equals(propertyName, "pwd", StringComparison.OrdinalIgnoreCase)
            || propertyName.Contains("token", StringComparison.OrdinalIgnoreCase)
            || propertyName.Contains("secret", StringComparison.OrdinalIgnoreCase)
            || propertyName.Contains("creditcard", StringComparison.OrdinalIgnoreCase)
            || propertyName.Contains("cardnumber", StringComparison.OrdinalIgnoreCase)
            || propertyName.Contains("cvv", StringComparison.OrdinalIgnoreCase)
            || propertyName.Contains("ssn", StringComparison.OrdinalIgnoreCase)
            || propertyName.Contains("pin", StringComparison.OrdinalIgnoreCase)
            || propertyName.Contains("apikey", StringComparison.OrdinalIgnoreCase)
            || propertyName.Contains("api_key", StringComparison.OrdinalIgnoreCase)
            || propertyName.Contains("credential", StringComparison.OrdinalIgnoreCase)
            || propertyName.Contains("connectionstring", StringComparison.OrdinalIgnoreCase)
            || propertyName.Contains("privatekey", StringComparison.OrdinalIgnoreCase)
            || propertyName.Contains("auth", StringComparison.OrdinalIgnoreCase);
    }
}





