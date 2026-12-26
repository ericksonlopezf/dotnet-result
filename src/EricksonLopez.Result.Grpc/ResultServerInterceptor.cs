// Copyright © Erickson Lopez. MIT License.
using System;
using System.Threading.Tasks;
using Grpc.Core;
using Grpc.Core.Interceptors;

namespace EricksonLopez.Result.Grpc;

/// <summary>
/// Represents a gRPC server interceptor that inspects handler results and unhandled exceptions,
/// converting domain <see cref="Error"/> failures and exceptions into standardized <see cref="RpcException"/> instances
/// with status codes and HTTP/2-safe metadata trailers.
/// </summary>
public sealed class ResultServerInterceptor : Interceptor
{
    private readonly bool _includeExceptionDetails;
    private readonly bool _includeMetadata;

    /// <summary>
    /// Initializes a new instance of the <see cref="ResultServerInterceptor"/> class with default security settings
    /// (exception details and error metadata redacted).
    /// </summary>
    public ResultServerInterceptor()
        : this(includeExceptionDetails: false, includeMetadata: false)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ResultServerInterceptor"/> class.
    /// </summary>
    /// <param name="includeExceptionDetails">Whether unhandled exception messages are included in outgoing gRPC status details.</param>
    /// <param name="includeMetadata">Whether non-sensitive <see cref="Error.Metadata"/> entries are emitted as gRPC trailers. Defaults to <see langword="false"/>.</param>
    public ResultServerInterceptor(bool includeExceptionDetails, bool includeMetadata = false)
    {
        _includeExceptionDetails = includeExceptionDetails;
        _includeMetadata = includeMetadata;
    }

    /// <summary>
    /// Intercepts unary server calls, translating failed or uninitialized <see cref="IResultOutcome"/>
    /// responses and unhandled non-fatal exceptions into <see cref="RpcException"/> instances.
    /// </summary>
    /// <typeparam name="TRequest">The gRPC request message type.</typeparam>
    /// <typeparam name="TResponse">The gRPC response message type.</typeparam>
    /// <param name="request">The incoming gRPC request message.</param>
    /// <param name="context">The server call context for the RPC invocation.</param>
    /// <param name="continuation">The next handler delegate in the server call pipeline.</param>
    /// <returns>A <see cref="Task{TResult}"/> representing the asynchronous operation. The task result contains the unary response.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="context"/> or <paramref name="continuation"/> is <see langword="null"/>.</exception>
    /// <exception cref="OperationCanceledException">The RPC invocation was canceled.</exception>
    /// <exception cref="RpcException">The handler returned a failed or uninitialized result, or threw an unhandled non-fatal exception.</exception>
    public override async Task<TResponse> UnaryServerHandler<TRequest, TResponse>(
        TRequest request,
        ServerCallContext context,
        UnaryServerMethod<TRequest, TResponse> continuation)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(continuation);

        try
        {
            var response = await continuation(request, context).ConfigureAwait(false);

            if (response is IResultOutcome outcome)
            {
                if (outcome.IsUninitialized)
                {
                    var uninitializedError = Error.Unexpected(
                        "Rpc.UninitializedResult",
                        "RPC handler returned an uninitialized default Result.");
                    throw uninitializedError.ToRpcException(includeMetadata: false);
                }

                if (outcome.IsFailure && outcome.Error is not null)
                {
                    throw outcome.Error.ToRpcException(includeMetadata: _includeMetadata);
                }
            }

            return response;
        }
        catch (RpcException)
        {
            throw;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex) when (!IsFatalException(ex))
        {
            string detail = _includeExceptionDetails
                ? ex.Message
                : "An unexpected RPC server error occurred.";
            var error = Error.Unexpected("Rpc.UnhandledException", detail);
            throw error.ToRpcException(includeMetadata: false);
        }
    }

    private static bool IsFatalException(Exception ex)
        => ex is OutOfMemoryException
            or AccessViolationException
            or StackOverflowException
            or AppDomainUnloadedException
            or BadImageFormatException
            or InvalidProgramException;
}
