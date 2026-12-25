// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics;
using System.Threading.Tasks;
using EricksonLopez.Result;

namespace EricksonLopez.Result.OpenTelemetry;

/// <summary>
/// Provides asynchronous extension methods for recording <see cref="Result"/> and <see cref="Result{T}"/> outcomes
/// as OpenTelemetry activities and metrics in async pipelines.
/// </summary>
public static class ResultActivityAsyncExtensions
{

    /// <summary>
    /// Asynchronously awaits <paramref name="resultTask"/> and records its outcome to an <see cref="Activity"/> and optional <see cref="ResultMetrics"/>.
    /// </summary>
    /// <param name="resultTask">The task producing the <see cref="Result"/> to trace.</param>
    /// <param name="operationName">The logical operation name recorded on activity tags and metric dimensions.</param>
    /// <param name="targetActivity">An explicit <see cref="Activity"/> to enrich, or <see langword="null"/> to use <see cref="Activity.Current"/>.</param>
    /// <param name="metrics">Optional <see cref="ResultMetrics"/> instance to increment.</param>
    /// <returns>A <see cref="Task{TResult}"/> representing the asynchronous operation. The task result contains the awaited <see cref="Result"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> is <see langword="null"/>.</exception>
    public static Task<Result> TraceOutcome(
        this Task<Result> resultTask,
        string operationName,
        Activity? targetActivity = null,
        ResultMetrics? metrics = null)
        => TraceOutcome(resultTask, operationName, targetActivity, metrics, options: null);

    /// <summary>
    /// Asynchronously awaits <paramref name="resultTask"/> and records its outcome to an <see cref="Activity"/> using custom <see cref="ResultTraceOptions"/>.
    /// </summary>
    /// <param name="resultTask">The task producing the <see cref="Result"/> to trace.</param>
    /// <param name="operationName">The logical operation name recorded on activity tags and metric dimensions.</param>
    /// <param name="targetActivity">An explicit <see cref="Activity"/> to enrich, or <see langword="null"/> to use <see cref="Activity.Current"/>.</param>
    /// <param name="metrics">Optional <see cref="ResultMetrics"/> instance to increment.</param>
    /// <param name="options">Optional tracing policy overrides, or <see langword="null"/> for secure defaults.</param>
    /// <returns>A <see cref="Task{TResult}"/> representing the asynchronous operation. The task result contains the awaited <see cref="Result"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> is <see langword="null"/>.</exception>
    public static Task<Result> TraceOutcome(
        this Task<Result> resultTask,
        string operationName,
        Activity? targetActivity,
        ResultMetrics? metrics,
        ResultTraceOptions? options)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        if (resultTask.IsCompletedSuccessfully)
        // Stryker disable once Block : Equivalent fast-path check; async core produces identical result
        {
            return Task.FromResult(resultTask.Result.TraceOutcome(operationName, targetActivity, metrics, options));
        }

        return TraceOutcomeCore(resultTask, operationName, targetActivity, metrics, options);
        static async Task<Result> TraceOutcomeCore(Task<Result> t, string op, Activity? act, ResultMetrics? m, ResultTraceOptions? opts)
            => (await t.ConfigureAwait(false)).TraceOutcome(op, act, m, opts);
    }

    /// <summary>
    /// Asynchronously awaits <paramref name="resultTask"/> and records failure details to an <see cref="Activity"/> and optional <see cref="ResultMetrics"/>.
    /// </summary>
    /// <param name="resultTask">The task producing the <see cref="Result"/> to inspect.</param>
    /// <param name="operationName">The logical operation name recorded on activity tags and metric dimensions.</param>
    /// <param name="targetActivity">An explicit <see cref="Activity"/> to enrich, or <see langword="null"/> to use <see cref="Activity.Current"/>.</param>
    /// <param name="metrics">Optional <see cref="ResultMetrics"/> instance to increment on failure.</param>
    /// <returns>A <see cref="Task{TResult}"/> representing the asynchronous operation. The task result contains the awaited <see cref="Result"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> is <see langword="null"/>.</exception>
    public static Task<Result> TraceOnFailure(
        this Task<Result> resultTask,
        string operationName,
        Activity? targetActivity = null,
        ResultMetrics? metrics = null)
        => TraceOnFailure(resultTask, operationName, targetActivity, metrics, options: null);

    /// <summary>
    /// Asynchronously awaits <paramref name="resultTask"/> and records failure details to an <see cref="Activity"/> using custom <see cref="ResultTraceOptions"/>.
    /// </summary>
    /// <param name="resultTask">The task producing the <see cref="Result"/> to inspect.</param>
    /// <param name="operationName">The logical operation name recorded on activity tags and metric dimensions.</param>
    /// <param name="targetActivity">An explicit <see cref="Activity"/> to enrich, or <see langword="null"/> to use <see cref="Activity.Current"/>.</param>
    /// <param name="metrics">Optional <see cref="ResultMetrics"/> instance to increment on failure.</param>
    /// <param name="options">Optional tracing policy overrides, or <see langword="null"/> for secure defaults.</param>
    /// <returns>A <see cref="Task{TResult}"/> representing the asynchronous operation. The task result contains the awaited <see cref="Result"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> is <see langword="null"/>.</exception>
    public static Task<Result> TraceOnFailure(
        this Task<Result> resultTask,
        string operationName,
        Activity? targetActivity,
        ResultMetrics? metrics,
        ResultTraceOptions? options)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        if (resultTask.IsCompletedSuccessfully)
        // Stryker disable once Block : Equivalent fast-path check; async core produces identical result
        {
            return Task.FromResult(resultTask.Result.TraceOnFailure(operationName, targetActivity, metrics, options));
        }

        return TraceOnFailureCore(resultTask, operationName, targetActivity, metrics, options);
        static async Task<Result> TraceOnFailureCore(Task<Result> t, string op, Activity? act, ResultMetrics? m, ResultTraceOptions? opts)
            => (await t.ConfigureAwait(false)).TraceOnFailure(op, act, m, opts);
    }

    /// <summary>
    /// Asynchronously awaits <paramref name="resultTask"/> and records success details to an <see cref="Activity"/> and optional <see cref="ResultMetrics"/>.
    /// </summary>
    /// <param name="resultTask">The task producing the <see cref="Result"/> to inspect.</param>
    /// <param name="operationName">The logical operation name recorded on activity tags and metric dimensions.</param>
    /// <param name="targetActivity">An explicit <see cref="Activity"/> to enrich, or <see langword="null"/> to use <see cref="Activity.Current"/>.</param>
    /// <param name="metrics">Optional <see cref="ResultMetrics"/> instance to increment on success.</param>
    /// <returns>A <see cref="Task{TResult}"/> representing the asynchronous operation. The task result contains the awaited <see cref="Result"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> is <see langword="null"/>.</exception>
    public static Task<Result> TraceOnSuccess(
        this Task<Result> resultTask,
        string operationName,
        Activity? targetActivity = null,
        ResultMetrics? metrics = null)
        => TraceOnSuccess(resultTask, operationName, targetActivity, metrics, options: null);

    /// <summary>
    /// Asynchronously awaits <paramref name="resultTask"/> and records success details to an <see cref="Activity"/> using custom <see cref="ResultTraceOptions"/>.
    /// </summary>
    /// <param name="resultTask">The task producing the <see cref="Result"/> to inspect.</param>
    /// <param name="operationName">The logical operation name recorded on activity tags and metric dimensions.</param>
    /// <param name="targetActivity">An explicit <see cref="Activity"/> to enrich, or <see langword="null"/> to use <see cref="Activity.Current"/>.</param>
    /// <param name="metrics">Optional <see cref="ResultMetrics"/> instance to increment on success.</param>
    /// <param name="options">Optional tracing policy overrides, or <see langword="null"/> for secure defaults.</param>
    /// <returns>A <see cref="Task{TResult}"/> representing the asynchronous operation. The task result contains the awaited <see cref="Result"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> is <see langword="null"/>.</exception>
    public static Task<Result> TraceOnSuccess(
        this Task<Result> resultTask,
        string operationName,
        Activity? targetActivity,
        ResultMetrics? metrics,
        ResultTraceOptions? options)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        if (resultTask.IsCompletedSuccessfully)
        // Stryker disable once Block : Equivalent fast-path check; async core produces identical result
        {
            return Task.FromResult(resultTask.Result.TraceOnSuccess(operationName, targetActivity, metrics, options));
        }

        return TraceOnSuccessCore(resultTask, operationName, targetActivity, metrics, options);
        static async Task<Result> TraceOnSuccessCore(Task<Result> t, string op, Activity? act, ResultMetrics? m, ResultTraceOptions? opts)
            => (await t.ConfigureAwait(false)).TraceOnSuccess(op, act, m, opts);
    }


    /// <summary>
    /// Asynchronously awaits <paramref name="resultTask"/> and records its outcome to an <see cref="Activity"/> and optional <see cref="ResultMetrics"/>.
    /// </summary>
    /// <typeparam name="T">The result value type.</typeparam>
    /// <param name="resultTask">The task producing the <see cref="Result{T}"/> to trace.</param>
    /// <param name="operationName">The logical operation name recorded on activity tags and metric dimensions.</param>
    /// <param name="targetActivity">An explicit <see cref="Activity"/> to enrich, or <see langword="null"/> to use <see cref="Activity.Current"/>.</param>
    /// <param name="metrics">Optional <see cref="ResultMetrics"/> instance to increment.</param>
    /// <returns>A <see cref="Task{TResult}"/> representing the asynchronous operation. The task result contains the awaited <see cref="Result{T}"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> is <see langword="null"/>.</exception>
    public static Task<Result<T>> TraceOutcome<T>(
        this Task<Result<T>> resultTask,
        string operationName,
        Activity? targetActivity = null,
        ResultMetrics? metrics = null)
        => TraceOutcome(resultTask, operationName, targetActivity, metrics, options: null);

    /// <summary>
    /// Asynchronously awaits <paramref name="resultTask"/> and records its outcome to an <see cref="Activity"/> using custom <see cref="ResultTraceOptions"/>.
    /// </summary>
    /// <typeparam name="T">The result value type.</typeparam>
    /// <param name="resultTask">The task producing the <see cref="Result{T}"/> to trace.</param>
    /// <param name="operationName">The logical operation name recorded on activity tags and metric dimensions.</param>
    /// <param name="targetActivity">An explicit <see cref="Activity"/> to enrich, or <see langword="null"/> to use <see cref="Activity.Current"/>.</param>
    /// <param name="metrics">Optional <see cref="ResultMetrics"/> instance to increment.</param>
    /// <param name="options">Optional tracing policy overrides, or <see langword="null"/> for secure defaults.</param>
    /// <returns>A <see cref="Task{TResult}"/> representing the asynchronous operation. The task result contains the awaited <see cref="Result{T}"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> is <see langword="null"/>.</exception>
    public static Task<Result<T>> TraceOutcome<T>(
        this Task<Result<T>> resultTask,
        string operationName,
        Activity? targetActivity,
        ResultMetrics? metrics,
        ResultTraceOptions? options)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        if (resultTask.IsCompletedSuccessfully)
        // Stryker disable once Block : Equivalent fast-path check; async core produces identical result
        {
            return Task.FromResult(resultTask.Result.TraceOutcome(operationName, targetActivity, metrics, options));
        }

        return TraceOutcomeCore(resultTask, operationName, targetActivity, metrics, options);
        static async Task<Result<T>> TraceOutcomeCore(Task<Result<T>> t, string op, Activity? act, ResultMetrics? m, ResultTraceOptions? opts)
            => (await t.ConfigureAwait(false)).TraceOutcome(op, act, m, opts);
    }

    /// <summary>
    /// Asynchronously awaits <paramref name="resultTask"/> and records failure details to an <see cref="Activity"/> and optional <see cref="ResultMetrics"/>.
    /// </summary>
    /// <typeparam name="T">The result value type.</typeparam>
    /// <param name="resultTask">The task producing the <see cref="Result{T}"/> to inspect.</param>
    /// <param name="operationName">The logical operation name recorded on activity tags and metric dimensions.</param>
    /// <param name="targetActivity">An explicit <see cref="Activity"/> to enrich, or <see langword="null"/> to use <see cref="Activity.Current"/>.</param>
    /// <param name="metrics">Optional <see cref="ResultMetrics"/> instance to increment on failure.</param>
    /// <returns>A <see cref="Task{TResult}"/> representing the asynchronous operation. The task result contains the awaited <see cref="Result{T}"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> is <see langword="null"/>.</exception>
    public static Task<Result<T>> TraceOnFailure<T>(
        this Task<Result<T>> resultTask,
        string operationName,
        Activity? targetActivity = null,
        ResultMetrics? metrics = null)
        => TraceOnFailure(resultTask, operationName, targetActivity, metrics, options: null);

    /// <summary>
    /// Asynchronously awaits <paramref name="resultTask"/> and records failure details to an <see cref="Activity"/> using custom <see cref="ResultTraceOptions"/>.
    /// </summary>
    /// <typeparam name="T">The result value type.</typeparam>
    /// <param name="resultTask">The task producing the <see cref="Result{T}"/> to inspect.</param>
    /// <param name="operationName">The logical operation name recorded on activity tags and metric dimensions.</param>
    /// <param name="targetActivity">An explicit <see cref="Activity"/> to enrich, or <see langword="null"/> to use <see cref="Activity.Current"/>.</param>
    /// <param name="metrics">Optional <see cref="ResultMetrics"/> instance to increment on failure.</param>
    /// <param name="options">Optional tracing policy overrides, or <see langword="null"/> for secure defaults.</param>
    /// <returns>A <see cref="Task{TResult}"/> representing the asynchronous operation. The task result contains the awaited <see cref="Result{T}"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> is <see langword="null"/>.</exception>
    public static Task<Result<T>> TraceOnFailure<T>(
        this Task<Result<T>> resultTask,
        string operationName,
        Activity? targetActivity,
        ResultMetrics? metrics,
        ResultTraceOptions? options)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        if (resultTask.IsCompletedSuccessfully)
        // Stryker disable once Block : Equivalent fast-path check; async core produces identical result
        {
            return Task.FromResult(resultTask.Result.TraceOnFailure(operationName, targetActivity, metrics, options));
        }

        return TraceOnFailureCore(resultTask, operationName, targetActivity, metrics, options);
        static async Task<Result<T>> TraceOnFailureCore(Task<Result<T>> t, string op, Activity? act, ResultMetrics? m, ResultTraceOptions? opts)
            => (await t.ConfigureAwait(false)).TraceOnFailure(op, act, m, opts);
    }

    /// <summary>
    /// Asynchronously awaits <paramref name="resultTask"/> and records success details to an <see cref="Activity"/> and optional <see cref="ResultMetrics"/>.
    /// </summary>
    /// <typeparam name="T">The result value type.</typeparam>
    /// <param name="resultTask">The task producing the <see cref="Result{T}"/> to inspect.</param>
    /// <param name="operationName">The logical operation name recorded on activity tags and metric dimensions.</param>
    /// <param name="targetActivity">An explicit <see cref="Activity"/> to enrich, or <see langword="null"/> to use <see cref="Activity.Current"/>.</param>
    /// <param name="metrics">Optional <see cref="ResultMetrics"/> instance to increment on success.</param>
    /// <returns>A <see cref="Task{TResult}"/> representing the asynchronous operation. The task result contains the awaited <see cref="Result{T}"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> is <see langword="null"/>.</exception>
    public static Task<Result<T>> TraceOnSuccess<T>(
        this Task<Result<T>> resultTask,
        string operationName,
        Activity? targetActivity = null,
        ResultMetrics? metrics = null)
        => TraceOnSuccess(resultTask, operationName, targetActivity, metrics, options: null);

    /// <summary>
    /// Asynchronously awaits <paramref name="resultTask"/> and records success details to an <see cref="Activity"/> using custom <see cref="ResultTraceOptions"/>.
    /// </summary>
    /// <typeparam name="T">The result value type.</typeparam>
    /// <param name="resultTask">The task producing the <see cref="Result{T}"/> to inspect.</param>
    /// <param name="operationName">The logical operation name recorded on activity tags and metric dimensions.</param>
    /// <param name="targetActivity">An explicit <see cref="Activity"/> to enrich, or <see langword="null"/> to use <see cref="Activity.Current"/>.</param>
    /// <param name="metrics">Optional <see cref="ResultMetrics"/> instance to increment on success.</param>
    /// <param name="options">Optional tracing policy overrides, or <see langword="null"/> for secure defaults.</param>
    /// <returns>A <see cref="Task{TResult}"/> representing the asynchronous operation. The task result contains the awaited <see cref="Result{T}"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resultTask"/> is <see langword="null"/>.</exception>
    public static Task<Result<T>> TraceOnSuccess<T>(
        this Task<Result<T>> resultTask,
        string operationName,
        Activity? targetActivity,
        ResultMetrics? metrics,
        ResultTraceOptions? options)
    {
        ArgumentNullException.ThrowIfNull(resultTask);
        if (resultTask.IsCompletedSuccessfully)
        // Stryker disable once Block : Equivalent fast-path check; async core produces identical result
        {
            return Task.FromResult(resultTask.Result.TraceOnSuccess(operationName, targetActivity, metrics, options));
        }

        return TraceOnSuccessCore(resultTask, operationName, targetActivity, metrics, options);
        static async Task<Result<T>> TraceOnSuccessCore(Task<Result<T>> t, string op, Activity? act, ResultMetrics? m, ResultTraceOptions? opts)
            => (await t.ConfigureAwait(false)).TraceOnSuccess(op, act, m, opts);
    }


    /// <summary>
    /// Asynchronously awaits <paramref name="resultTask"/> and records its outcome to an <see cref="Activity"/> and optional <see cref="ResultMetrics"/>.
    /// </summary>
    /// <param name="resultTask">The value task producing the <see cref="Result"/> to trace.</param>
    /// <param name="operationName">The logical operation name recorded on activity tags and metric dimensions.</param>
    /// <param name="targetActivity">An explicit <see cref="Activity"/> to enrich, or <see langword="null"/> to use <see cref="Activity.Current"/>.</param>
    /// <param name="metrics">Optional <see cref="ResultMetrics"/> instance to increment.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the awaited <see cref="Result"/>.</returns>
    public static ValueTask<Result> TraceOutcome(
        this ValueTask<Result> resultTask,
        string operationName,
        Activity? targetActivity = null,
        ResultMetrics? metrics = null)
        => TraceOutcome(resultTask, operationName, targetActivity, metrics, options: null);

    /// <summary>
    /// Asynchronously awaits <paramref name="resultTask"/> and records its outcome to an <see cref="Activity"/> using custom <see cref="ResultTraceOptions"/>.
    /// </summary>
    /// <param name="resultTask">The value task producing the <see cref="Result"/> to trace.</param>
    /// <param name="operationName">The logical operation name recorded on activity tags and metric dimensions.</param>
    /// <param name="targetActivity">An explicit <see cref="Activity"/> to enrich, or <see langword="null"/> to use <see cref="Activity.Current"/>.</param>
    /// <param name="metrics">Optional <see cref="ResultMetrics"/> instance to increment.</param>
    /// <param name="options">Optional tracing policy overrides, or <see langword="null"/> for secure defaults.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the awaited <see cref="Result"/>.</returns>
    public static ValueTask<Result> TraceOutcome(
        this ValueTask<Result> resultTask,
        string operationName,
        Activity? targetActivity,
        ResultMetrics? metrics,
        ResultTraceOptions? options)
    {
        if (resultTask.IsCompletedSuccessfully)
        // Stryker disable once Block : Equivalent fast-path check; async core produces identical result
        {
            return new ValueTask<Result>(resultTask.Result.TraceOutcome(operationName, targetActivity, metrics, options));
        }

        return new ValueTask<Result>(TraceOutcomeCore(resultTask, operationName, targetActivity, metrics, options));
        static async Task<Result> TraceOutcomeCore(ValueTask<Result> t, string op, Activity? act, ResultMetrics? m, ResultTraceOptions? opts)
            => (await t.ConfigureAwait(false)).TraceOutcome(op, act, m, opts);
    }

    /// <summary>
    /// Asynchronously awaits <paramref name="resultTask"/> and records failure details to an <see cref="Activity"/> and optional <see cref="ResultMetrics"/>.
    /// </summary>
    /// <param name="resultTask">The value task producing the <see cref="Result"/> to inspect.</param>
    /// <param name="operationName">The logical operation name recorded on activity tags and metric dimensions.</param>
    /// <param name="targetActivity">An explicit <see cref="Activity"/> to enrich, or <see langword="null"/> to use <see cref="Activity.Current"/>.</param>
    /// <param name="metrics">Optional <see cref="ResultMetrics"/> instance to increment on failure.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the awaited <see cref="Result"/>.</returns>
    public static ValueTask<Result> TraceOnFailure(
        this ValueTask<Result> resultTask,
        string operationName,
        Activity? targetActivity = null,
        ResultMetrics? metrics = null)
        => TraceOnFailure(resultTask, operationName, targetActivity, metrics, options: null);

    /// <summary>
    /// Asynchronously awaits <paramref name="resultTask"/> and records failure details to an <see cref="Activity"/> using custom <see cref="ResultTraceOptions"/>.
    /// </summary>
    /// <param name="resultTask">The value task producing the <see cref="Result"/> to inspect.</param>
    /// <param name="operationName">The logical operation name recorded on activity tags and metric dimensions.</param>
    /// <param name="targetActivity">An explicit <see cref="Activity"/> to enrich, or <see langword="null"/> to use <see cref="Activity.Current"/>.</param>
    /// <param name="metrics">Optional <see cref="ResultMetrics"/> instance to increment on failure.</param>
    /// <param name="options">Optional tracing policy overrides, or <see langword="null"/> for secure defaults.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the awaited <see cref="Result"/>.</returns>
    public static ValueTask<Result> TraceOnFailure(
        this ValueTask<Result> resultTask,
        string operationName,
        Activity? targetActivity,
        ResultMetrics? metrics,
        ResultTraceOptions? options)
    {
        if (resultTask.IsCompletedSuccessfully)
        // Stryker disable once Block : Equivalent fast-path check; async core produces identical result
        {
            return new ValueTask<Result>(resultTask.Result.TraceOnFailure(operationName, targetActivity, metrics, options));
        }

        return new ValueTask<Result>(TraceOnFailureCore(resultTask, operationName, targetActivity, metrics, options));
        static async Task<Result> TraceOnFailureCore(ValueTask<Result> t, string op, Activity? act, ResultMetrics? m, ResultTraceOptions? opts)
            => (await t.ConfigureAwait(false)).TraceOnFailure(op, act, m, opts);
    }

    /// <summary>
    /// Asynchronously awaits <paramref name="resultTask"/> and records success details to an <see cref="Activity"/> and optional <see cref="ResultMetrics"/>.
    /// </summary>
    /// <param name="resultTask">The value task producing the <see cref="Result"/> to inspect.</param>
    /// <param name="operationName">The logical operation name recorded on activity tags and metric dimensions.</param>
    /// <param name="targetActivity">An explicit <see cref="Activity"/> to enrich, or <see langword="null"/> to use <see cref="Activity.Current"/>.</param>
    /// <param name="metrics">Optional <see cref="ResultMetrics"/> instance to increment on success.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the awaited <see cref="Result"/>.</returns>
    public static ValueTask<Result> TraceOnSuccess(
        this ValueTask<Result> resultTask,
        string operationName,
        Activity? targetActivity = null,
        ResultMetrics? metrics = null)
        => TraceOnSuccess(resultTask, operationName, targetActivity, metrics, options: null);

    /// <summary>
    /// Asynchronously awaits <paramref name="resultTask"/> and records success details to an <see cref="Activity"/> using custom <see cref="ResultTraceOptions"/>.
    /// </summary>
    /// <param name="resultTask">The value task producing the <see cref="Result"/> to inspect.</param>
    /// <param name="operationName">The logical operation name recorded on activity tags and metric dimensions.</param>
    /// <param name="targetActivity">An explicit <see cref="Activity"/> to enrich, or <see langword="null"/> to use <see cref="Activity.Current"/>.</param>
    /// <param name="metrics">Optional <see cref="ResultMetrics"/> instance to increment on success.</param>
    /// <param name="options">Optional tracing policy overrides, or <see langword="null"/> for secure defaults.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the awaited <see cref="Result"/>.</returns>
    public static ValueTask<Result> TraceOnSuccess(
        this ValueTask<Result> resultTask,
        string operationName,
        Activity? targetActivity,
        ResultMetrics? metrics,
        ResultTraceOptions? options)
    {
        if (resultTask.IsCompletedSuccessfully)
        // Stryker disable once Block : Equivalent fast-path check; async core produces identical result
        {
            return new ValueTask<Result>(resultTask.Result.TraceOnSuccess(operationName, targetActivity, metrics, options));
        }

        return new ValueTask<Result>(TraceOnSuccessCore(resultTask, operationName, targetActivity, metrics, options));
        static async Task<Result> TraceOnSuccessCore(ValueTask<Result> t, string op, Activity? act, ResultMetrics? m, ResultTraceOptions? opts)
            => (await t.ConfigureAwait(false)).TraceOnSuccess(op, act, m, opts);
    }


    /// <summary>
    /// Asynchronously awaits <paramref name="resultTask"/> and records its outcome to an <see cref="Activity"/> and optional <see cref="ResultMetrics"/>.
    /// </summary>
    /// <typeparam name="T">The result value type.</typeparam>
    /// <param name="resultTask">The value task producing the <see cref="Result{T}"/> to trace.</param>
    /// <param name="operationName">The logical operation name recorded on activity tags and metric dimensions.</param>
    /// <param name="targetActivity">An explicit <see cref="Activity"/> to enrich, or <see langword="null"/> to use <see cref="Activity.Current"/>.</param>
    /// <param name="metrics">Optional <see cref="ResultMetrics"/> instance to increment.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the awaited <see cref="Result{T}"/>.</returns>
    public static ValueTask<Result<T>> TraceOutcome<T>(
        this ValueTask<Result<T>> resultTask,
        string operationName,
        Activity? targetActivity = null,
        ResultMetrics? metrics = null)
        => TraceOutcome(resultTask, operationName, targetActivity, metrics, options: null);

    /// <summary>
    /// Asynchronously awaits <paramref name="resultTask"/> and records its outcome to an <see cref="Activity"/> using custom <see cref="ResultTraceOptions"/>.
    /// </summary>
    /// <typeparam name="T">The result value type.</typeparam>
    /// <param name="resultTask">The value task producing the <see cref="Result{T}"/> to trace.</param>
    /// <param name="operationName">The logical operation name recorded on activity tags and metric dimensions.</param>
    /// <param name="targetActivity">An explicit <see cref="Activity"/> to enrich, or <see langword="null"/> to use <see cref="Activity.Current"/>.</param>
    /// <param name="metrics">Optional <see cref="ResultMetrics"/> instance to increment.</param>
    /// <param name="options">Optional tracing policy overrides, or <see langword="null"/> for secure defaults.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the awaited <see cref="Result{T}"/>.</returns>
    public static ValueTask<Result<T>> TraceOutcome<T>(
        this ValueTask<Result<T>> resultTask,
        string operationName,
        Activity? targetActivity,
        ResultMetrics? metrics,
        ResultTraceOptions? options)
    {
        if (resultTask.IsCompletedSuccessfully)
        // Stryker disable once Block : Equivalent fast-path check; async core produces identical result
        {
            return new ValueTask<Result<T>>(resultTask.Result.TraceOutcome(operationName, targetActivity, metrics, options));
        }

        return new ValueTask<Result<T>>(TraceOutcomeCore(resultTask, operationName, targetActivity, metrics, options));
        static async Task<Result<T>> TraceOutcomeCore(ValueTask<Result<T>> t, string op, Activity? act, ResultMetrics? m, ResultTraceOptions? opts)
            => (await t.ConfigureAwait(false)).TraceOutcome(op, act, m, opts);
    }

    /// <summary>
    /// Asynchronously awaits <paramref name="resultTask"/> and records failure details to an <see cref="Activity"/> and optional <see cref="ResultMetrics"/>.
    /// </summary>
    /// <typeparam name="T">The result value type.</typeparam>
    /// <param name="resultTask">The value task producing the <see cref="Result{T}"/> to inspect.</param>
    /// <param name="operationName">The logical operation name recorded on activity tags and metric dimensions.</param>
    /// <param name="targetActivity">An explicit <see cref="Activity"/> to enrich, or <see langword="null"/> to use <see cref="Activity.Current"/>.</param>
    /// <param name="metrics">Optional <see cref="ResultMetrics"/> instance to increment on failure.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the awaited <see cref="Result{T}"/>.</returns>
    public static ValueTask<Result<T>> TraceOnFailure<T>(
        this ValueTask<Result<T>> resultTask,
        string operationName,
        Activity? targetActivity = null,
        ResultMetrics? metrics = null)
        => TraceOnFailure(resultTask, operationName, targetActivity, metrics, options: null);

    /// <summary>
    /// Asynchronously awaits <paramref name="resultTask"/> and records failure details to an <see cref="Activity"/> using custom <see cref="ResultTraceOptions"/>.
    /// </summary>
    /// <typeparam name="T">The result value type.</typeparam>
    /// <param name="resultTask">The value task producing the <see cref="Result{T}"/> to inspect.</param>
    /// <param name="operationName">The logical operation name recorded on activity tags and metric dimensions.</param>
    /// <param name="targetActivity">An explicit <see cref="Activity"/> to enrich, or <see langword="null"/> to use <see cref="Activity.Current"/>.</param>
    /// <param name="metrics">Optional <see cref="ResultMetrics"/> instance to increment on failure.</param>
    /// <param name="options">Optional tracing policy overrides, or <see langword="null"/> for secure defaults.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the awaited <see cref="Result{T}"/>.</returns>
    public static ValueTask<Result<T>> TraceOnFailure<T>(
        this ValueTask<Result<T>> resultTask,
        string operationName,
        Activity? targetActivity,
        ResultMetrics? metrics,
        ResultTraceOptions? options)
    {
        if (resultTask.IsCompletedSuccessfully)
        // Stryker disable once Block : Equivalent fast-path check; async core produces identical result
        {
            return new ValueTask<Result<T>>(resultTask.Result.TraceOnFailure(operationName, targetActivity, metrics, options));
        }

        return new ValueTask<Result<T>>(TraceOnFailureCore(resultTask, operationName, targetActivity, metrics, options));
        static async Task<Result<T>> TraceOnFailureCore(ValueTask<Result<T>> t, string op, Activity? act, ResultMetrics? m, ResultTraceOptions? opts)
            => (await t.ConfigureAwait(false)).TraceOnFailure(op, act, m, opts);
    }

    /// <summary>
    /// Asynchronously awaits <paramref name="resultTask"/> and records success details to an <see cref="Activity"/> and optional <see cref="ResultMetrics"/>.
    /// </summary>
    /// <typeparam name="T">The result value type.</typeparam>
    /// <param name="resultTask">The value task producing the <see cref="Result{T}"/> to inspect.</param>
    /// <param name="operationName">The logical operation name recorded on activity tags and metric dimensions.</param>
    /// <param name="targetActivity">An explicit <see cref="Activity"/> to enrich, or <see langword="null"/> to use <see cref="Activity.Current"/>.</param>
    /// <param name="metrics">Optional <see cref="ResultMetrics"/> instance to increment on success.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the awaited <see cref="Result{T}"/>.</returns>
    public static ValueTask<Result<T>> TraceOnSuccess<T>(
        this ValueTask<Result<T>> resultTask,
        string operationName,
        Activity? targetActivity = null,
        ResultMetrics? metrics = null)
        => TraceOnSuccess(resultTask, operationName, targetActivity, metrics, options: null);

    /// <summary>
    /// Asynchronously awaits <paramref name="resultTask"/> and records success details to an <see cref="Activity"/> using custom <see cref="ResultTraceOptions"/>.
    /// </summary>
    /// <typeparam name="T">The result value type.</typeparam>
    /// <param name="resultTask">The value task producing the <see cref="Result{T}"/> to inspect.</param>
    /// <param name="operationName">The logical operation name recorded on activity tags and metric dimensions.</param>
    /// <param name="targetActivity">An explicit <see cref="Activity"/> to enrich, or <see langword="null"/> to use <see cref="Activity.Current"/>.</param>
    /// <param name="metrics">Optional <see cref="ResultMetrics"/> instance to increment on success.</param>
    /// <param name="options">Optional tracing policy overrides, or <see langword="null"/> for secure defaults.</param>
    /// <returns>A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) operation. The result contains the awaited <see cref="Result{T}"/>.</returns>
    public static ValueTask<Result<T>> TraceOnSuccess<T>(
        this ValueTask<Result<T>> resultTask,
        string operationName,
        Activity? targetActivity,
        ResultMetrics? metrics,
        ResultTraceOptions? options)
    {
        if (resultTask.IsCompletedSuccessfully)
        // Stryker disable once Block : Equivalent fast-path check; async core produces identical result
        {
            return new ValueTask<Result<T>>(resultTask.Result.TraceOnSuccess(operationName, targetActivity, metrics, options));
        }

        return new ValueTask<Result<T>>(TraceOnSuccessCore(resultTask, operationName, targetActivity, metrics, options));
        static async Task<Result<T>> TraceOnSuccessCore(ValueTask<Result<T>> t, string op, Activity? act, ResultMetrics? m, ResultTraceOptions? opts)
            => (await t.ConfigureAwait(false)).TraceOnSuccess(op, act, m, opts);
    }
}
