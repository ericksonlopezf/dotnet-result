// Copyright © Erickson Lopez. MIT License.
using System;
using System.Threading.Tasks;
using MassTransit;

namespace EricksonLopez.Result.MassTransit;

/// <summary>
/// Base MassTransit consumer for handlers returning <see cref="Result"/> outcomes, coordinating
/// transient broker retries and permanent <see cref="ResultFault"/> publication.
/// </summary>
/// <typeparam name="TMessage">The consumed message type.</typeparam>
public abstract class ResultConsumer<TMessage> : IConsumer<TMessage>
    where TMessage : class
{
    /// <summary>
    /// Consumes the incoming message by delegating to <see cref="ConsumeResult"/> and dispatching
    /// any non-success outcome through the filter or directly.
    /// </summary>
    /// <param name="context">The MassTransit consume context.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous message consumption operation.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="context"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException"><see cref="ConsumeResult"/> returned an uninitialized <see langword="default"/> <see cref="Result"/>.</exception>
    /// <exception cref="ResultTransientFaultException"><see cref="ConsumeResult"/> returned a transient or retryable failure and no <see cref="ResultConsumeFilter{TMessage}"/> is active.</exception>
    public async Task Consume(ConsumeContext<TMessage> context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var result = await ConsumeResult(context).ConfigureAwait(false);
        context.AddOrUpdatePayload<IResultOutcome>(() => result, _ => result);

        // If ResultConsumeFilter<TMessage> is active in the consume pipeline, defer outcome handling to it.
        if (context.TryGetPayload<ResultConsumeFilter<TMessage>>(out _))
        {
            return;
        }

        await ResultConsumeFilter<TMessage>.DispatchOutcomeAsync(context, result, onFault: null).ConfigureAwait(false);
    }

    /// <summary>
    /// Processes the consumed message and returns a domain <see cref="Result"/> outcome.
    /// </summary>
    /// <param name="context">The MassTransit consume context.</param>
    /// <returns>The domain outcome of processing <typeparamref name="TMessage"/>.</returns>
    protected abstract Task<Result> ConsumeResult(ConsumeContext<TMessage> context);
}
