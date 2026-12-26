// Copyright © Erickson Lopez. MIT License.
using System.Diagnostics;
using EricksonLopez.Result;

namespace EricksonLopez.Result.OpenTelemetry;

/// <summary>
/// Provides extension methods for recording <see cref="Result"/> and <see cref="Result{T}"/> outcomes as OpenTelemetry activities.
/// </summary>
/// <remarks>
/// Tag names follow the OpenTelemetry Semantic Conventions (<c>error.type</c> and <c>ericksonlopez.result.*</c>).
/// If you use static metrics without DI, call <see cref="ResultMetrics.StaticTrackSuccess(string)"/> or
/// <see cref="ResultMetrics.StaticTrackFailure(string, string, string)"/> separately rather than mixing DI and static meters.
/// </remarks>
public static class ResultActivityExtensions
{
    /// <summary>
    /// Specifies the name of the ActivitySource identifying Result tracing operations.
    /// </summary>
    public const string ActivitySourceName = "EricksonLopez.Result";

    /// <summary>
    /// Gets the <see cref="ActivitySource"/> for creating Result-related spans.
    /// </summary>
    public static readonly ActivitySource ResultSource = new(ActivitySourceName, ResultMetrics.AssemblyVersion);

    private const string AttrErrorType = "error.type";
    private const string AttrErrorCode = "ericksonlopez.result.error.code";
    private const string AttrErrorSeverity = "ericksonlopez.result.error.severity";
    private const string AttrErrorRetryability = "ericksonlopez.result.error.retryability";
    private const string AttrOperationName = "ericksonlopez.result.operation.name";
    private const string AttrOutcome = "ericksonlopez.result.outcome";

    /// <summary>
    /// Records the result outcome to an <see cref="Activity"/> and updates optional <see cref="ResultMetrics"/>.
    /// </summary>
    /// <param name="result">The result to record, passed by readonly reference.</param>
    /// <param name="operationName">The logical operation name recorded on activity tags and metric dimensions.</param>
    /// <param name="targetActivity">An explicit <see cref="Activity"/> to enrich, or <see langword="null"/> to use <see cref="Activity.Current"/>.</param>
    /// <param name="metrics">Optional <see cref="ResultMetrics"/> instance to increment.</param>
    /// <returns>The original <paramref name="result"/> unchanged for fluent chaining.</returns>
    public static Result TraceOutcome(
        this in Result result,
        string operationName,
        Activity? targetActivity = null,
        ResultMetrics? metrics = null)
        => TraceOutcome(in result, operationName, targetActivity, metrics, options: null);

    /// <summary>
    /// Records the result outcome to an <see cref="Activity"/> using custom <see cref="ResultTraceOptions"/>.
    /// </summary>
    /// <param name="result">The result to record, passed by readonly reference.</param>
    /// <param name="operationName">The logical operation name recorded on activity tags and metric dimensions.</param>
    /// <param name="targetActivity">An explicit <see cref="Activity"/> to enrich, or <see langword="null"/> to use <see cref="Activity.Current"/>.</param>
    /// <param name="metrics">Optional <see cref="ResultMetrics"/> instance to increment.</param>
    /// <param name="options">Optional tracing policy overrides, or <see langword="null"/> for secure defaults.</param>
    /// <returns>The original <paramref name="result"/> unchanged for fluent chaining.</returns>
    public static Result TraceOutcome(
        this in Result result,
        string operationName,
        Activity? targetActivity,
        ResultMetrics? metrics,
        ResultTraceOptions? options)
    {
        var activity = targetActivity ?? Activity.Current;

        if (result.IsUninitialized)
        {
            activity?.SetStatus(ActivityStatusCode.Error, "Result is uninitialized");
            activity?.SetTag(AttrOperationName, operationName);
            activity?.SetTag(AttrOutcome, "uninitialized");
            metrics?.TrackFailure(operationName, "Result.Uninitialized", "uninitialized");
            return result;
        }

        if (result.IsFailure)
        {
            RecordFailureCore(result.Error, operationName, activity, metrics, options);
        }
        else
        {
            RecordSuccessCore(operationName, activity, metrics, options);
        }

        return result;
    }

    /// <summary>
    /// Records only a failure outcome to an <see cref="Activity"/> and updates optional failure metrics.
    /// </summary>
    /// <param name="result">The result to inspect, passed by readonly reference.</param>
    /// <param name="operationName">The logical operation name recorded on activity tags and metric dimensions.</param>
    /// <param name="targetActivity">An explicit <see cref="Activity"/> to enrich, or <see langword="null"/> to use <see cref="Activity.Current"/>.</param>
    /// <param name="metrics">Optional <see cref="ResultMetrics"/> instance to increment on failure.</param>
    /// <returns>The original <paramref name="result"/> unchanged for fluent chaining.</returns>
    public static Result TraceOnFailure(
        this in Result result,
        string operationName,
        Activity? targetActivity = null,
        ResultMetrics? metrics = null)
        => TraceOnFailure(in result, operationName, targetActivity, metrics, options: null);

    /// <summary>
    /// Records only a failure outcome to an <see cref="Activity"/> using custom <see cref="ResultTraceOptions"/>.
    /// </summary>
    /// <param name="result">The result to inspect, passed by readonly reference.</param>
    /// <param name="operationName">The logical operation name recorded on activity tags and metric dimensions.</param>
    /// <param name="targetActivity">An explicit <see cref="Activity"/> to enrich, or <see langword="null"/> to use <see cref="Activity.Current"/>.</param>
    /// <param name="metrics">Optional <see cref="ResultMetrics"/> instance to increment on failure.</param>
    /// <param name="options">Optional tracing policy overrides, or <see langword="null"/> for secure defaults.</param>
    /// <returns>The original <paramref name="result"/> unchanged for fluent chaining.</returns>
    public static Result TraceOnFailure(
        this in Result result,
        string operationName,
        Activity? targetActivity,
        ResultMetrics? metrics,
        ResultTraceOptions? options)
    {
        if (!result.IsFailure)
        {
            return result;
        }

        RecordFailureCore(result.Error, operationName, targetActivity ?? Activity.Current, metrics, options);
        return result;
    }

    /// <summary>
    /// Records only a success outcome to an <see cref="Activity"/> and updates optional success metrics.
    /// </summary>
    /// <param name="result">The result to inspect, passed by readonly reference.</param>
    /// <param name="operationName">The logical operation name recorded on activity tags and metric dimensions.</param>
    /// <param name="targetActivity">An explicit <see cref="Activity"/> to enrich, or <see langword="null"/> to use <see cref="Activity.Current"/>.</param>
    /// <param name="metrics">Optional <see cref="ResultMetrics"/> instance to increment on success.</param>
    /// <returns>The original <paramref name="result"/> unchanged for fluent chaining.</returns>
    public static Result TraceOnSuccess(
        this in Result result,
        string operationName,
        Activity? targetActivity = null,
        ResultMetrics? metrics = null)
        => TraceOnSuccess(in result, operationName, targetActivity, metrics, options: null);

    /// <summary>
    /// Records only a success outcome to an <see cref="Activity"/> using custom <see cref="ResultTraceOptions"/>.
    /// </summary>
    /// <param name="result">The result to inspect, passed by readonly reference.</param>
    /// <param name="operationName">The logical operation name recorded on activity tags and metric dimensions.</param>
    /// <param name="targetActivity">An explicit <see cref="Activity"/> to enrich, or <see langword="null"/> to use <see cref="Activity.Current"/>.</param>
    /// <param name="metrics">Optional <see cref="ResultMetrics"/> instance to increment on success.</param>
    /// <param name="options">Optional tracing policy overrides, or <see langword="null"/> for secure defaults.</param>
    /// <returns>The original <paramref name="result"/> unchanged for fluent chaining.</returns>
    public static Result TraceOnSuccess(
        this in Result result,
        string operationName,
        Activity? targetActivity,
        ResultMetrics? metrics,
        ResultTraceOptions? options)
    {
        if (!result.IsSuccess)
        {
            return result;
        }

        RecordSuccessCore(operationName, targetActivity ?? Activity.Current, metrics, options);
        return result;
    }

    /// <summary>
    /// Records the typed result outcome to an <see cref="Activity"/> and updates optional <see cref="ResultMetrics"/>.
    /// </summary>
    /// <typeparam name="T">The result value type.</typeparam>
    /// <param name="result">The result to record, passed by readonly reference.</param>
    /// <param name="operationName">The logical operation name recorded on activity tags and metric dimensions.</param>
    /// <param name="targetActivity">An explicit <see cref="Activity"/> to enrich, or <see langword="null"/> to use <see cref="Activity.Current"/>.</param>
    /// <param name="metrics">Optional <see cref="ResultMetrics"/> instance to increment.</param>
    /// <returns>The original <paramref name="result"/> unchanged for fluent chaining.</returns>
    public static Result<T> TraceOutcome<T>(
        this in Result<T> result,
        string operationName,
        Activity? targetActivity = null,
        ResultMetrics? metrics = null)
        => TraceOutcome(in result, operationName, targetActivity, metrics, options: null);

    /// <summary>
    /// Records the typed result outcome to an <see cref="Activity"/> using custom <see cref="ResultTraceOptions"/>.
    /// </summary>
    /// <typeparam name="T">The result value type.</typeparam>
    /// <param name="result">The result to record, passed by readonly reference.</param>
    /// <param name="operationName">The logical operation name recorded on activity tags and metric dimensions.</param>
    /// <param name="targetActivity">An explicit <see cref="Activity"/> to enrich, or <see langword="null"/> to use <see cref="Activity.Current"/>.</param>
    /// <param name="metrics">Optional <see cref="ResultMetrics"/> instance to increment.</param>
    /// <param name="options">Optional tracing policy overrides, or <see langword="null"/> for secure defaults.</param>
    /// <returns>The original <paramref name="result"/> unchanged for fluent chaining.</returns>
    public static Result<T> TraceOutcome<T>(
        this in Result<T> result,
        string operationName,
        Activity? targetActivity,
        ResultMetrics? metrics,
        ResultTraceOptions? options)
    {
        var activity = targetActivity ?? Activity.Current;

        if (result.IsUninitialized)
        {
            activity?.SetStatus(ActivityStatusCode.Error, "Result is uninitialized");
            activity?.SetTag(AttrOperationName, operationName);
            activity?.SetTag(AttrOutcome, "uninitialized");
            metrics?.TrackFailure(operationName, "Result.Uninitialized", "uninitialized");
            return result;
        }

        if (result.IsFailure)
        {
            RecordFailureCore(result.Error, operationName, activity, metrics, options);
        }
        else
        {
            RecordSuccessCore(operationName, activity, metrics, options);
        }

        return result;
    }

    /// <summary>
    /// Records only a failure outcome on <see cref="Result{T}"/> to an <see cref="Activity"/>.
    /// </summary>
    /// <typeparam name="T">The result value type.</typeparam>
    /// <param name="result">The result to inspect, passed by readonly reference.</param>
    /// <param name="operationName">The logical operation name recorded on activity tags and metric dimensions.</param>
    /// <param name="targetActivity">An explicit <see cref="Activity"/> to enrich, or <see langword="null"/> to use <see cref="Activity.Current"/>.</param>
    /// <param name="metrics">Optional <see cref="ResultMetrics"/> instance to increment on failure.</param>
    /// <returns>The original <paramref name="result"/> unchanged for fluent chaining.</returns>
    public static Result<T> TraceOnFailure<T>(
        this in Result<T> result,
        string operationName,
        Activity? targetActivity = null,
        ResultMetrics? metrics = null)
        => TraceOnFailure(in result, operationName, targetActivity, metrics, options: null);

    /// <summary>
    /// Records only a failure outcome on <see cref="Result{T}"/> using custom <see cref="ResultTraceOptions"/>.
    /// </summary>
    /// <typeparam name="T">The result value type.</typeparam>
    /// <param name="result">The result to inspect, passed by readonly reference.</param>
    /// <param name="operationName">The logical operation name recorded on activity tags and metric dimensions.</param>
    /// <param name="targetActivity">An explicit <see cref="Activity"/> to enrich, or <see langword="null"/> to use <see cref="Activity.Current"/>.</param>
    /// <param name="metrics">Optional <see cref="ResultMetrics"/> instance to increment on failure.</param>
    /// <param name="options">Optional tracing policy overrides, or <see langword="null"/> for secure defaults.</param>
    /// <returns>The original <paramref name="result"/> unchanged for fluent chaining.</returns>
    public static Result<T> TraceOnFailure<T>(
        this in Result<T> result,
        string operationName,
        Activity? targetActivity,
        ResultMetrics? metrics,
        ResultTraceOptions? options)
    {
        if (!result.IsFailure)
        {
            return result;
        }

        RecordFailureCore(result.Error, operationName, targetActivity ?? Activity.Current, metrics, options);
        return result;
    }

    /// <summary>
    /// Records only a success outcome on <see cref="Result{T}"/> to an <see cref="Activity"/>.
    /// </summary>
    /// <typeparam name="T">The result value type.</typeparam>
    /// <param name="result">The result to inspect, passed by readonly reference.</param>
    /// <param name="operationName">The logical operation name recorded on activity tags and metric dimensions.</param>
    /// <param name="targetActivity">An explicit <see cref="Activity"/> to enrich, or <see langword="null"/> to use <see cref="Activity.Current"/>.</param>
    /// <param name="metrics">Optional <see cref="ResultMetrics"/> instance to increment on success.</param>
    /// <returns>The original <paramref name="result"/> unchanged for fluent chaining.</returns>
    public static Result<T> TraceOnSuccess<T>(
        this in Result<T> result,
        string operationName,
        Activity? targetActivity = null,
        ResultMetrics? metrics = null)
        => TraceOnSuccess(in result, operationName, targetActivity, metrics, options: null);

    /// <summary>
    /// Records only a success outcome on <see cref="Result{T}"/> using custom <see cref="ResultTraceOptions"/>.
    /// </summary>
    /// <typeparam name="T">The result value type.</typeparam>
    /// <param name="result">The result to inspect, passed by readonly reference.</param>
    /// <param name="operationName">The logical operation name recorded on activity tags and metric dimensions.</param>
    /// <param name="targetActivity">An explicit <see cref="Activity"/> to enrich, or <see langword="null"/> to use <see cref="Activity.Current"/>.</param>
    /// <param name="metrics">Optional <see cref="ResultMetrics"/> instance to increment on success.</param>
    /// <param name="options">Optional tracing policy overrides, or <see langword="null"/> for secure defaults.</param>
    /// <returns>The original <paramref name="result"/> unchanged for fluent chaining.</returns>
    public static Result<T> TraceOnSuccess<T>(
        this in Result<T> result,
        string operationName,
        Activity? targetActivity,
        ResultMetrics? metrics,
        ResultTraceOptions? options)
    {
        if (!result.IsSuccess)
        {
            return result;
        }

        RecordSuccessCore(operationName, targetActivity ?? Activity.Current, metrics, options);
        return result;
    }

    private static void RecordFailureCore(
        Error error,
        string operationName,
        Activity? activity,
        ResultMetrics? metrics,
        ResultTraceOptions? options)
    {
        var errorType = ErrorTypeToOTelString(error.Type);

        if (activity is not null)
        {
            if (ShouldMarkSpanAsError(error, activity, options))
            {
                var statusDescription = options?.IncludeErrorDescriptionInStatus == true
                    ? error.Description
                    : error.Code;
                activity.SetStatus(ActivityStatusCode.Error, statusDescription);
            }

            activity.SetTag(AttrErrorType, errorType);
            activity.SetTag(AttrErrorCode, error.Code);
            activity.SetTag(AttrErrorSeverity, ErrorSeverityToString(error.Severity));
            activity.SetTag(AttrErrorRetryability, ErrorRetryabilityToString(error.Retryability));
            activity.SetTag(AttrOperationName, operationName);
            activity.SetTag(AttrOutcome, "failure");
        }

        metrics?.TrackFailure(operationName, error.Code, errorType);
    }

    private static void RecordSuccessCore(
        string operationName,
        Activity? activity,
        ResultMetrics? metrics,
        ResultTraceOptions? options)
    {
        if (activity is not null)
        {
            if (options?.SetOkStatusOnSuccess == true)
            {
                activity.SetStatus(ActivityStatusCode.Ok);
            }

            activity.SetTag(AttrOperationName, operationName);
            activity.SetTag(AttrOutcome, "success");
        }

        metrics?.TrackSuccess(operationName);
    }

    private static bool ShouldMarkSpanAsError(Error error, Activity activity, ResultTraceOptions? options)
    {
        if (options?.RecordClientErrorsAsActivityError == true || activity.Kind == ActivityKind.Client)
        {
            return true;
        }

        if (error.Severity >= ErrorSeverity.Error)
        {
            return true;
        }

        return error.Type is ErrorType.Failure
            or ErrorType.Unavailable
            or ErrorType.Unexpected
            or ErrorType.Infrastructure;
    }

    internal static string ErrorTypeToOTelString(ErrorType type) => type switch
    {
        ErrorType.Failure => "failure",
        ErrorType.Validation => "validation",
        ErrorType.NotFound => "not_found",
        ErrorType.Conflict => "conflict",
        ErrorType.Unauthorized => "unauthorized",
        ErrorType.Forbidden => "forbidden",
        ErrorType.Unavailable => "unavailable",
        ErrorType.Unexpected => "unexpected",
        ErrorType.Domain => "domain",
        ErrorType.Infrastructure => "infrastructure",
        ErrorType.Custom => "custom",
        _ => "_OTHER"
    };

    internal static string ErrorSeverityToString(ErrorSeverity severity) => severity switch
    {
        ErrorSeverity.Info => "info",
        ErrorSeverity.Warning => "warning",
        ErrorSeverity.Error => "error",
        ErrorSeverity.Critical => "critical",
        _ => "error"
    };

    internal static string ErrorRetryabilityToString(ErrorRetryability retryability) => retryability switch
    {
        ErrorRetryability.NotApplicable => "not_applicable",
        ErrorRetryability.Transient => "transient",
        ErrorRetryability.Permanent => "permanent",
        _ => "not_applicable"
    };
}
