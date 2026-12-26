// Copyright © Erickson Lopez. MIT License.
using System;
using System.Threading.Tasks;
using AwesomeAssertions;
using MassTransit;
using MassTransit.Configuration;
using NSubstitute;
using Xunit;

namespace EricksonLopez.Result.MassTransit.Tests;

public class MassTransitResultTests
{
    [Fact]
    public void ResultFault_FromError_Maps_All_Properties()
    {
        var error = Error.Create("Order.Invalid", "Quantity must be positive")
            .WithType(ErrorType.Validation)
            .WithSeverity(ErrorSeverity.Warning)
            .WithRetryability(ErrorRetryability.Permanent)
            .WithDescriptionKey("orders.invalid_qty")
            .WithTraceId("trace-xyz")
            .WithCorrelationId("corr-xyz")
            .WithMetadata("Field", "Quantity")
            .Build();

        var fault = ResultFault.FromError(error);

        fault.Code.Should().Be("Order.Invalid");
        fault.Description.Should().Be("Quantity must be positive");
        fault.Type.Should().Be("Validation");
        fault.Severity.Should().Be("Warning");
        fault.Retryability.Should().Be("Permanent");
        fault.TraceId.Should().Be("trace-xyz");
        fault.CorrelationId.Should().Be("corr-xyz");
        fault.DescriptionKey.Should().Be("orders.invalid_qty");
        fault.Metadata["Field"].Should().Be("Quantity");
    }

    [Fact]
    public async Task ResultConsumeFilter_Passes_Context_Through_Next_Pipe()
    {
        var filter = new ResultConsumeFilter<TestMessage>();
        var context = Substitute.For<ConsumeContext<TestMessage>>();
        var next = Substitute.For<IPipe<ConsumeContext<TestMessage>>>();

        await filter.Send(context, next);

        await next.Received(1).Send(context);
    }

    [Fact]
    public void ResultConsumeFilter_Probe_Creates_Filter_Scope()
    {
        var filter = new ResultConsumeFilter<TestMessage>();
        var probeContext = Substitute.For<ProbeContext>();

        filter.Probe(probeContext);

        probeContext.Received(1).CreateFilterScope("resultConsumeFilter");
    }

    [Fact]
    public async Task ResultConsumeFilter_Invokes_OnFault_When_Exception_Thrown()
    {
        bool faultCalled = false;
        var filter = new ResultConsumeFilter<TestMessage>((ctx, err) =>
        {
            faultCalled = true;
            err.Code.Should().Be("Consumer.Fault");
            return Task.CompletedTask;
        });

        var context = Substitute.For<ConsumeContext<TestMessage>>();
        var next = Substitute.For<IPipe<ConsumeContext<TestMessage>>>();
        next.Send(context).Returns(Task.FromException(new InvalidOperationException("Handler exploded")));

        await Assert.ThrowsAsync<InvalidOperationException>(() => filter.Send(context, next));
        faultCalled.Should().BeTrue();
    }

    [Fact]
    public async Task ResultConsumeFilter_Throws_On_Null_Arguments()
    {
        var filter = new ResultConsumeFilter<TestMessage>();
        var context = Substitute.For<ConsumeContext<TestMessage>>();
        var next = Substitute.For<IPipe<ConsumeContext<TestMessage>>>();

        await Assert.ThrowsAsync<ArgumentNullException>(() => filter.Send(null!, next));
        await Assert.ThrowsAsync<ArgumentNullException>(() => filter.Send(context, null!));
        Assert.Throws<ArgumentNullException>(() => filter.Probe(null!));
    }

    [Fact]
    public void ResultFault_Default_Constructor_Sets_Defaults_And_Properties_Work()
    {
        var fault = new ResultFault
        {
            Code = "C",
            Description = "D",
            Type = "Failure",
            Severity = "Error",
            Retryability = "Transient",
            TraceId = "trace-123",
            CorrelationId = "corr-456",
            DescriptionKey = "key-1",
            Metadata = new System.Collections.Generic.Dictionary<string, object> { ["k"] = "v" }
        };

        fault.Code.Should().Be("C");
        fault.Description.Should().Be("D");
        fault.Type.Should().Be("Failure");
        fault.Severity.Should().Be("Error");
        fault.Retryability.Should().Be("Transient");
        fault.TraceId.Should().Be("trace-123");
        fault.CorrelationId.Should().Be("corr-456");
        fault.DescriptionKey.Should().Be("key-1");
        fault.Metadata["k"].Should().Be("v");
    }

    [Fact]
    public void ResultFault_Throws_When_Null_Error()
    {
        Assert.Throws<ArgumentNullException>(() => new ResultFault(null!));
        Assert.Throws<ArgumentNullException>(() => ResultFault.FromError(null!));
    }

    [Fact]
    public void UseResultFilter_Registers_Filter_On_Configurator()
    {
        var configurator = Substitute.For<IConsumePipeConfigurator>();

        configurator.UseResultFilter<TestMessage>();

        configurator.Received(1).AddPipeSpecification(Arg.Any<IPipeSpecification<ConsumeContext<TestMessage>>>());

        Assert.Throws<ArgumentNullException>(() => ResultConsumePipeConfiguratorExtensions.UseResultFilter<TestMessage>(null!));
    }

    [Fact]
    public void UseResultFilter_With_Custom_OnFault_Registers_Filter_On_Configurator()
    {
        var configurator = Substitute.For<IConsumePipeConfigurator>();
        System.Func<ConsumeContext<TestMessage>, Error, Task> onFault = (ctx, err) => Task.CompletedTask;

        configurator.UseResultFilter(onFault);

        configurator.Received(1).AddPipeSpecification(Arg.Any<IPipeSpecification<ConsumeContext<TestMessage>>>());
    }

    [Fact]
    public async Task ResultConsumeFilter_PublishesResultFault_OnPermanentFailure_And_ThrowsTransientFault_OnTransientFailure()
    {
        var filter = new ResultConsumeFilter<TestMessage>();

        // 1. Permanent domain failure -> publishes ResultFault and does not throw
        var (permContext, getPermFault) = CreateTestConsumeContext(new TestMessage());
        var permPipe = Substitute.For<IPipe<ConsumeContext<TestMessage>>>();
        permPipe.Send(permContext).Returns(async _ =>
        {
            var consumer = new StubResultConsumer(Result.Failure(
                Error.Validation("Order.Invalid", "Invalid quantity").WithRetryability(ErrorRetryability.Permanent)));
            await consumer.Consume(permContext);
        });

        await filter.Send(permContext, permPipe);
        var publishedFault = getPermFault();
        publishedFault.Should().NotBeNull();
        publishedFault!.Code.Should().Be("Order.Invalid");

        // 2. Transient infrastructure failure -> throws ResultTransientFaultException to trigger MassTransit retry
        var (transContext, getTransFault) = CreateTestConsumeContext(new TestMessage());
        var transPipe = Substitute.For<IPipe<ConsumeContext<TestMessage>>>();
        transPipe.Send(transContext).Returns(async _ =>
        {
            var consumer = new StubResultConsumer(Result.Failure(
                Error.Unavailable("Db.Timeout", "Database busy")));
            await consumer.Consume(transContext);
        });

        var transientEx = await Assert.ThrowsAsync<ResultTransientFaultException>(() => filter.Send(transContext, transPipe));
        transientEx.Error.Code.Should().Be("Db.Timeout");
        getTransFault().Should().BeNull();

        // 3. Uninitialized default(Result) -> throws InvalidOperationException
        var (uninitContext, _) = CreateTestConsumeContext(new TestMessage());
        var uninitPipe = Substitute.For<IPipe<ConsumeContext<TestMessage>>>();
        uninitPipe.Send(uninitContext).Returns(async _ =>
        {
            var consumer = new StubResultConsumer(default);
            await consumer.Consume(uninitContext);
        });

        await Assert.ThrowsAsync<InvalidOperationException>(() => filter.Send(uninitContext, uninitPipe));
    }

    private static (ConsumeContext<TestMessage> Context, Func<ResultFault?> GetPublishedFault) CreateTestConsumeContext(TestMessage message)
    {
        var payloads = new System.Collections.Generic.Dictionary<Type, object>();
        ResultFault? publishedFault = null;

        var ctx = Substitute.For<ConsumeContext<TestMessage>>();
        ctx.Message.Returns(message);
        ctx.CancellationToken.Returns(System.Threading.CancellationToken.None);

        ctx.AddOrUpdatePayload(
                Arg.Any<PayloadFactory<ResultConsumeFilter<TestMessage>>>(),
                Arg.Any<UpdatePayloadFactory<ResultConsumeFilter<TestMessage>>>())
            .Returns(call =>
            {
                var val = payloads.TryGetValue(typeof(ResultConsumeFilter<TestMessage>), out var existing)
                    ? call.ArgAt<UpdatePayloadFactory<ResultConsumeFilter<TestMessage>>>(1)((ResultConsumeFilter<TestMessage>)existing)
                    : call.ArgAt<PayloadFactory<ResultConsumeFilter<TestMessage>>>(0)();
                payloads[typeof(ResultConsumeFilter<TestMessage>)] = val;
                return val;
            });

        ctx.AddOrUpdatePayload(
                Arg.Any<PayloadFactory<IResultOutcome>>(),
                Arg.Any<UpdatePayloadFactory<IResultOutcome>>())
            .Returns(call =>
            {
                var val = payloads.TryGetValue(typeof(IResultOutcome), out var existing)
                    ? call.ArgAt<UpdatePayloadFactory<IResultOutcome>>(1)((IResultOutcome)existing)
                    : call.ArgAt<PayloadFactory<IResultOutcome>>(0)();
                payloads[typeof(IResultOutcome)] = val;
                return val;
            });

        ctx.TryGetPayload(out Arg.Any<ResultConsumeFilter<TestMessage>?>())
            .Returns(call =>
            {
                if (payloads.TryGetValue(typeof(ResultConsumeFilter<TestMessage>), out var val))
                {
                    call[0] = (ResultConsumeFilter<TestMessage>)val;
                    return true;
                }
                call[0] = null;
                return false;
            });

        ctx.TryGetPayload(out Arg.Any<IResultOutcome?>())
            .Returns(call =>
            {
                if (payloads.TryGetValue(typeof(IResultOutcome), out var val))
                {
                    call[0] = (IResultOutcome)val;
                    return true;
                }
                call[0] = null;
                return false;
            });

        ctx.Publish(Arg.Do<ResultFault>(f => publishedFault = f), Arg.Any<System.Threading.CancellationToken>())
            .Returns(Task.CompletedTask);

        return (ctx, () => publishedFault);
    }

    private sealed class StubResultConsumer(Result outcome) : ResultConsumer<TestMessage>
    {
        protected override Task<Result> ConsumeResult(ConsumeContext<TestMessage> context) => Task.FromResult(outcome);
    }
}
