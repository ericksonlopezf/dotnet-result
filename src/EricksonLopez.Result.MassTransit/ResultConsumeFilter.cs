// Copyright © Erickson Lopez. MIT License.
using System;
using System.Threading.Tasks;
using MassTransit;

namespace EricksonLopez.Result.MassTransit;

/// <summary>
/// Represents a MassTransit consume filter that coordinates domain <see cref="Result"/> outcomes,
/// triggering transport retries on transient failures and publishing structured <see cref="ResultFault"/>
/// messages when consumers signal permanent domain failures.
/// </summary>
/// <typeparam name="TMessage">The consumed message type.</typeparam>
public sealed class ResultConsumeFilter<TMessage> : IFilter<ConsumeContext<TMessage>>
    where TMessage : class
{
    private readonly Func<ConsumeContext<TMessage>, Error, Task>? _onFault;
    private readonly bool _includeExceptionDetails;

    /// <summary>
    /// Initializes a new instance of the <see cref="ResultConsumeFilter{TMessage}"/> class with default settings.
    /// </summary>
    public ResultConsumeFilter()
        : this(onFault: null, includeExceptionDetails: false)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ResultConsumeFilter{TMessage}"/> class.
    /// </summary>
    /// <param name="onFault">An optional custom fault handler delegate.</param>
    public ResultConsumeFilter(Func<ConsumeContext<TMessage>, Error, Task>? onFault)
        : this(onFault, includeExceptionDetails: false)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ResultConsumeFilter{TMessage}"/> class.
    /// </summary>
    /// <param name="onFault">An optional custom fault handler delegate.</param>
    /// <param name="includeExceptionDetails">Whether unhandled exception messages are copied into fault descriptions.</param>
    public ResultConsumeFilter(Func<ConsumeContext<TMessage>, Error, Task>? onFault, bool includeExceptionDetails)
    {
        _onFault = onFault;
        _includeExceptionDetails = includeExceptionDetails;
    }

    /// <summary>
    /// Invokes the consume filter pipeline, coordinating transient retry faults, <see cref="ResultFault"/>
    /// publication, and optional fault callbacks for consumed <see cref="IResultOutcome"/> payloads.
    /// </summary>
    /// <param name="context">The consume context for the current message.</param>
    /// <param name="next">The next pipe filter in the consume pipeline.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous filter execution.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="context"/> or <paramref name="next"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The consumer produced an uninitialized <see langword="default"/> <see cref="Result"/>.</exception>
    /// <exception cref="OperationCanceledException">Message consumption was canceled.</exception>
    /// <exception cref="ResultTransientFaultException">The consumer returned a transient or retryable <see cref="Error"/>.</exception>
    public async Task Send(ConsumeContext<TMessage> context, IPipe<ConsumeContext<TMessage>> next)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(next);

        context.AddOrUpdatePayload(() => this, _ => this);

        try
        {
            await next.Send(context).ConfigureAwait(false);
        }
        catch (ResultTransientFaultException)
        {
            throw;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex) when (!IsFatalException(ex))
        {
            if (_onFault is not null)
            {
                string description = _includeExceptionDetails
                    ? ex.Message
                    : "An unhandled exception occurred while consuming the message.";
                var error = Error.Unexpected("Consumer.Fault", description);
                await _onFault(context, error).ConfigureAwait(false);
            }

            throw;
        }

        if (context.TryGetPayload<IResultOutcome>(out var outcome))
        {
            await DispatchOutcomeAsync(context, outcome, _onFault).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Registers diagnostic probe metadata for this consume filter in the MassTransit probe tree.
    /// </summary>
    /// <param name="context">The probe context receiving filter inspection details.</param>
    /// <exception cref="ArgumentNullException"><paramref name="context"/> is <see langword="null"/>.</exception>
    public void Probe(ProbeContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.CreateFilterScope("resultConsumeFilter");
    }

    internal static async Task DispatchOutcomeAsync(
        ConsumeContext<TMessage> context,
        IResultOutcome outcome,
        Func<ConsumeContext<TMessage>, Error, Task>? onFault)
    {
        if (outcome.IsUninitialized)
        {
            throw new InvalidOperationException("MassTransit consumer returned an uninitialized default Result.");
        }

        if (outcome.IsSuccess)
        {
            return;
        }

        var error = outcome.Error ?? WellKnownErrors.UninitializedError;
        if (onFault is not null)
        {
            await onFault(context, error).ConfigureAwait(false);
        }

        if (error.IsRetryable || error.Retryability == ErrorRetryability.Transient)
        {
            throw new ResultTransientFaultException(error);
        }

        await context.Publish(ResultFault.FromError(error), context.CancellationToken).ConfigureAwait(false);
    }

    private static bool IsFatalException(Exception ex)
        => ex is OutOfMemoryException
            or AccessViolationException
            or StackOverflowException
            or AppDomainUnloadedException
            or BadImageFormatException
            or InvalidProgramException;
}
