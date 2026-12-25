// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using EricksonLopez.Result;
using MediatR;

namespace EricksonLopez.Result.MediatR;

/// <summary>
/// Represents a MediatR pipeline behavior that catches unhandled exceptions in request handlers
/// and wraps them as <see cref="Result"/> failures instead of propagating the exception.
/// </summary>
/// <typeparam name="TRequest">The MediatR request type.</typeparam>
/// <typeparam name="TResponse">The response type (must be <see cref="Result"/> or <see cref="Result{T}"/>).</typeparam>
/// <remarks>
/// <para>
/// This behavior intercepts unhandled non-fatal exceptions thrown by inner handlers and converts them into
/// <see cref="Result.Failure(Error)"/> using a configurable error factory. When no custom factory is provided,
/// it emits a sanitized <see cref="ErrorType.Unexpected"/> error with code <c>"Handler.UnexpectedException"</c>
/// and description <c>"An unexpected handler error occurred."</c>, preventing internal exception details from leaking.
/// </para>
/// <para>
/// Registration:
/// <code>
/// services.AddTransient(typeof(IPipelineBehavior&lt;,&gt;), typeof(ResultExceptionBehavior&lt;,&gt;));
/// </code>
/// </para>
/// <para>
/// Scope: This behavior only activates when <typeparamref name="TResponse"/> is <see cref="Result"/>
/// or <see cref="Result{T}"/>. Non-Result responses pass through unmodified.
/// </para>
/// <para>
/// Performance: The failure factory delegate is compiled once per closed generic
/// <typeparamref name="TResponse"/> type and cached statically. Subsequent invocations
/// use the cached delegate with zero reflection overhead.
/// </para>
/// <para>
/// Native AOT and trimming: Uses <c>Expression.Lambda.Compile()</c> and
/// <c>MakeGenericMethod()</c> at static initialization to build a cached failure delegate.
/// Dynamic code generation is required, so this package is incompatible with Native AOT and trimming.
/// </para>
/// </remarks>
[RequiresDynamicCode(
    "ResultExceptionBehavior uses Expression.Lambda.Compile() and MakeGenericMethod at static initialization " +
    "to build a cached Result failure delegate. This requires dynamic code generation and is not compatible " +
    "with NativeAOT. MediatR itself (IsAotCompatible=false) already requires dynamic code.")]
[RequiresUnreferencedCode(
    "ResultExceptionBehavior uses MakeGenericMethod to call Result.Failure<T>(Error) at static initialization. " +
    "The generic method Result.Failure<TValue> must be preserved by the linker. " +
    "MediatR itself (IsAotCompatible=false) is not compatible with trimming.")]
public sealed class ResultExceptionBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    // Cache the failure factory delegate per closed generic TResponse type.
    // This is a static field on the closed generic type, so each ResultExceptionBehavior<TReq, Result<T>>
    // gets its own cache slot — no dictionary lookup needed at runtime.
    private static readonly Func<Error, TResponse>? CachedFailureFactory = BuildFailureFactory();

    private readonly Func<Exception, Error>? _errorFactory;

    /// <summary>
    /// Initializes a new instance of the <see cref="ResultExceptionBehavior{TRequest, TResponse}"/> class using the default error factory.
    /// </summary>
    public ResultExceptionBehavior() : this(null) { }

    /// <summary>
    /// Initializes a new instance of the <see cref="ResultExceptionBehavior{TRequest, TResponse}"/> class with a custom error factory.
    /// </summary>
    /// <param name="errorFactory">
    /// Optional factory to create an <see cref="Error"/> from an unhandled <see cref="Exception"/>.
    /// When <see langword="null"/>, creates a sanitized <see cref="Error.Unexpected(string, string)"/> with
    /// code <c>"Handler.UnexpectedException"</c> and description <c>"An unexpected handler error occurred."</c>.
    /// </param>
    public ResultExceptionBehavior(Func<Exception, Error>? errorFactory)
    {
        _errorFactory = errorFactory;
    }

    /// <summary>
    /// Invokes the next MediatR pipeline handler, converting unhandled non-fatal exceptions into failed
    /// <see cref="Result"/> or <see cref="Result{TValue}"/> responses when <typeparamref name="TResponse"/> is a Result type.
    /// </summary>
    /// <param name="request">The incoming MediatR request.</param>
    /// <param name="next">The delegate invoking the next behavior or request handler in the pipeline.</param>
    /// <param name="cancellationToken">A token monitored for cancellation requests before and during execution.</param>
    /// <returns>
    /// A <see cref="Task{TResult}"/> representing the asynchronous operation. The task result contains
    /// the handler response, or a failed Result wrapping the mapped or default unexpected <see cref="Error"/>.
    /// </returns>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was canceled before or during handler execution.</exception>
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Only intercept if the response is a Result type (cached factory is non-null)
        if (CachedFailureFactory is null)
            // Stryker disable once Boolean : ConfigureAwait(false) equivalent mutation
            return await next(cancellationToken).ConfigureAwait(false);

        try
        {
            // Stryker disable once Boolean : ConfigureAwait(false) equivalent mutation
            return await next(cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            throw; // Don't catch cancellation — let it propagate
        }
        catch (Exception ex) when (!IsFatalException(ex))
        {
            var error = _errorFactory?.Invoke(ex)
                ?? Error.Unexpected(
                    "Handler.UnexpectedException",
                    "An unexpected handler error occurred.");

            return CachedFailureFactory(error);
        }
    }

    private static bool IsFatalException(Exception ex)
        => ex is OutOfMemoryException
            or AccessViolationException
            or StackOverflowException
            or AppDomainUnloadedException
            or BadImageFormatException
            or InvalidProgramException;

    /// <summary>
    /// Builds a compiled delegate that creates a failure response from an <see cref="Error"/>.
    /// </summary>
    /// <returns>A delegate that creates a failure response, or <see langword="null"/> if <typeparamref name="TResponse"/> is not a result type.</returns>
    /// <remarks>
    /// <para>
    /// For <c>TResponse == Result</c>: returns <c>error => (TResponse)(object)Result.Failure(error)</c>.
    /// </para>
    /// <para>
    /// For <c>TResponse == Result&lt;T&gt;</c>: compiles an Expression that calls
    /// <c>Result.Failure&lt;T&gt;(error)</c> directly — no <c>MakeGenericMethod</c>,
    /// no <c>MethodInfo.Invoke</c>, no <c>object[]</c> boxing at call time.
    /// The expression is compiled once and cached for all subsequent invocations.
    /// </para>
    /// </remarks>
    [RequiresUnreferencedCode(
        "BuildFailureFactory uses MakeGenericMethod to call Result.Failure<T>(Error) at static initialization. " +
        "The generic method Result.Failure<TValue> must be preserved by the linker. " +
        "MediatR itself (IsAotCompatible=false) is not compatible with trimming.")]
    [RequiresDynamicCode(
        "ResultExceptionBehavior uses Expression.Lambda.Compile() and MakeGenericMethod at static initialization " +
        "to build a cached Result failure delegate. This requires dynamic code generation and is not compatible " +
        "with NativeAOT. MediatR itself (IsAotCompatible=false) already requires dynamic code, so this " +
        "package is only intended for use in reflection-based runtimes.")]
    private static Func<Error, TResponse>? BuildFailureFactory()
    {
        var responseType = typeof(TResponse);

        // Non-generic Result
        if (responseType == typeof(Result))
        {
            return static error => (TResponse)(object)Result.Failure(error);
        }

        // Generic Result<T>
        if (responseType.IsGenericType && responseType.GetGenericTypeDefinition() == typeof(Result<>))
        {
            var valueType = responseType.GetGenericArguments()[0];

            // Build: (Error error) => Result.Failure<T>(error)
            // Using Expression trees to compile a direct call without per-invocation reflection.
            var errorParam = Expression.Parameter(typeof(Error));
            var failureMethod = typeof(Result)
                .GetMethod(nameof(Result.Failure), 1, new[] { typeof(Error) })!
                .MakeGenericMethod(valueType);

            var callExpr = Expression.Call(failureMethod, errorParam);
            // Result.Failure<T> returns Result<T> which IS TResponse, so we can cast directly.
            var castExpr = Expression.Convert(callExpr, typeof(TResponse));
            var lambda = Expression.Lambda<Func<Error, TResponse>>(castExpr, errorParam);

            return lambda.Compile();
        }

        // Not a Result type — return null to signal "don't intercept"
        return null;
    }
}




