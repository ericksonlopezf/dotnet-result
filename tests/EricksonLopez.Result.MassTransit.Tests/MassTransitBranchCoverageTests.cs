// Copyright © Erickson Lopez. MIT License.
using System;
using System.Threading.Tasks;
using AwesomeAssertions;
using MassTransit;
using NSubstitute;
using Xunit;

namespace EricksonLopez.Result.MassTransit.Tests;

public sealed class MassTransitBranchCoverageTests
{
    public sealed record SampleMsg(string Id);

    [Fact]
    public void ResultTransientFaultException_And_ResultFault_CoverAllConstructorsAndNullBranches()
    {
        var ex0 = new ResultTransientFaultException();
        ex0.Error.Code.Should().Be("Consumer.TransientFault");

        var ex1 = new ResultTransientFaultException("Custom transient");
        ex1.Error.Description.Should().Be("Custom transient");

        var ex1Blank = new ResultTransientFaultException("   ");
        ex1Blank.Error.Description.Should().Be("A transient domain error occurred.");

        var inner = new InvalidOperationException("inner");
        var ex2 = new ResultTransientFaultException("Wrapped", inner);
        ex2.InnerException.Should().BeSameAs(inner);

        var ex2Blank = new ResultTransientFaultException("", inner);
        ex2Blank.Error.Description.Should().Be("A transient domain error occurred.");

        Action nullErr = () => _ = new ResultTransientFaultException((Error)null!);
        nullErr.Should().Throw<ArgumentNullException>();

        var fault = ResultFault.FromError(
            Error.Custom(
                "MT.Val",
                "Invalid",
                ErrorType.Validation,
                metadata: new System.Collections.Generic.Dictionary<string, object>
                {
                    ["password"] = "x",
                    ["passwd"] = "x",
                    ["pwd"] = "x",
                    ["secret"] = "x",
                    ["token"] = "x",
                    ["apikey"] = "x",
                    ["api_key"] = "x",
                    ["api-key"] = "x",
                    ["authorization"] = "x",
                    ["connectionstring"] = "x",
                    ["connection_string"] = "x",
                    ["credential"] = "x",
                    ["privatekey"] = "x",
                    ["private_key"] = "x",
                    ["safeTenant"] = "tenant-1"
                }).WithCorrelationId("c-1"));
        fault.Code.Should().Be("MT.Val");
        fault.CorrelationId.Should().Be("c-1");
        fault.Metadata.ContainsKey("safeTenant").Should().BeTrue();
        fault.Metadata.ContainsKey("password").Should().BeFalse();
    }

    [Fact]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "CA2201:Do not raise reserved exception types", Justification = "Adversarial verification that fatal CLR exceptions are never swallowed by ResultConsumeFilter.")]
    public async Task ResultConsumeFilter_RethrowsTransient_Cancellation_And_InvokesOnFaultCallback()
    {
        Error? capturedFault = null;
        var filter = new ResultConsumeFilter<SampleMsg>(
            onFault: (_, err) =>
            {
                capturedFault = err;
                return Task.CompletedTask;
            },
            includeExceptionDetails: true);

        var context = Substitute.For<ConsumeContext<SampleMsg>>();

        // 1. ResultTransientFaultException rethrows directly without wrapping as Consumer.Fault
        var transientPipe = Substitute.For<IPipe<ConsumeContext<SampleMsg>>>();
        transientPipe.Send(context).Returns<Task>(_ => throw new ResultTransientFaultException());
        await Assert.ThrowsAsync<ResultTransientFaultException>(() => filter.Send(context, transientPipe));
        capturedFault.Should().BeNull();

        // 2. OperationCanceledException rethrows directly
        var cancelPipe = Substitute.For<IPipe<ConsumeContext<SampleMsg>>>();
        cancelPipe.Send(context).Returns<Task>(_ => throw new OperationCanceledException());
        await Assert.ThrowsAsync<OperationCanceledException>(() => filter.Send(context, cancelPipe));

        // 3. Non-fatal exception invokes _onFault with includeExceptionDetails=true and rethrows
        var boomPipe = Substitute.For<IPipe<ConsumeContext<SampleMsg>>>();
        boomPipe.Send(context).Returns<Task>(_ => throw new InvalidOperationException("db offline"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => filter.Send(context, boomPipe));
        capturedFault.Should().NotBeNull();
        capturedFault!.Description.Should().Be("db offline");

        // 4. Outcome dispatch via public filter.Send (Success outcome + Permanent Failure outcome invoking _onFault)
        var okPipe = Substitute.For<IPipe<ConsumeContext<SampleMsg>>>();
        IResultOutcome okOutcome = Result.Success();
        context.TryGetPayload(out Arg.Any<IResultOutcome>()!).Returns(ci =>
        {
            ci[0] = okOutcome;
            return true;
        });
        await filter.Send(context, okPipe);

        IResultOutcome failOutcome = Result.Failure(Error.Validation("MT.Perm", "Bad"));
        context.TryGetPayload(out Arg.Any<IResultOutcome>()!).Returns(ci =>
        {
            ci[0] = failOutcome;
            return true;
        });
        await filter.Send(context, okPipe);
        capturedFault!.Code.Should().Be("MT.Perm");

        // 5. Fatal CLR exceptions bypass _onFault filter guard and rethrow directly
        foreach (Exception fatal in new Exception[]
        {
            new OutOfMemoryException(),
            new AccessViolationException(),
            new AppDomainUnloadedException(),
            new BadImageFormatException(),
            new InvalidProgramException()
        })
        {
            capturedFault = null;
            var fatalPipe = Substitute.For<IPipe<ConsumeContext<SampleMsg>>>();
            fatalPipe.Send(context).Returns<Task>(_ => throw fatal);
            var thrown = await Assert.ThrowsAnyAsync<Exception>(() => filter.Send(context, fatalPipe));
            thrown.Should().BeSameAs(fatal);
            capturedFault.Should().BeNull();
        }
    }

    private sealed class TestResultConsumer(Result outcome) : ResultConsumer<SampleMsg>
    {
        protected override Task<Result> ConsumeResult(ConsumeContext<SampleMsg> context) => Task.FromResult(outcome);
    }

    [Fact]
    public async Task ResultConsumer_ResultConsumeFilterDefaults_And_ResultFault_CoverRemainingBranches()
    {
        var defaultFault = new ResultFault();
        defaultFault.Code.Should().BeEmpty();
        defaultFault.Description.Should().BeEmpty();
        defaultFault.Type.Should().BeEmpty();
        defaultFault.Severity.Should().BeEmpty();
        defaultFault.Retryability.Should().BeEmpty();
        defaultFault.Metadata.Should().BeEmpty();

        var errNonSensitivePwdSubstring = Error.Validation("MT.Pwd", "Bad")
            .WithMetadata("my_pwd_hint", "ok")
            .WithMetadata("pwd", "secret123");
        var faultPwd = ResultFault.FromError(errNonSensitivePwdSubstring);
        faultPwd.Metadata.ContainsKey("my_pwd_hint").Should().BeTrue();
        faultPwd.Metadata.ContainsKey("pwd").Should().BeFalse();

        var exDefault = new ResultTransientFaultException();
        exDefault.Message.Should().Contain("transient");
        var exErr = new ResultTransientFaultException(Error.Unavailable("MT.Code42", "Down"));
        exErr.Message.Should().Contain("MT.Code42");
        var exBlank2 = new ResultTransientFaultException(" ", new InvalidOperationException("inner"));
        exBlank2.Error.Description.Should().Be("A transient domain error occurred.");
        var exCustom2 = new ResultTransientFaultException("Custom transient description", new InvalidOperationException("inner"));
        exCustom2.Error.Description.Should().Be("Custom transient description");

        // Parameterless filter & single-arg ctor must NOT expose exception details
        Error? onFaultErr = null;
        var singleArgFilter = new ResultConsumeFilter<SampleMsg>((_, e) => { onFaultErr = e; return Task.CompletedTask; });
        var ctx = Substitute.For<ConsumeContext<SampleMsg>>();
        var failPipe = Substitute.For<IPipe<ConsumeContext<SampleMsg>>>();
        failPipe.Send(ctx).Returns<Task>(_ => throw new InvalidOperationException("secret-broker-msg"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => singleArgFilter.Send(ctx, failPipe));
        onFaultErr!.Description.Should().Be("An unhandled exception occurred while consuming the message.");

        var defaultFilter = new ResultConsumeFilter<SampleMsg>();
        await Assert.ThrowsAsync<InvalidOperationException>(() => defaultFilter.Send(ctx, failPipe));

        // Verify Probe uses exact filter scope name and Send handles Success outcome + IsRetryable override
        var probeCtx = Substitute.For<ProbeContext>();
        defaultFilter.Probe(probeCtx);
        probeCtx.Received(1).CreateFilterScope("resultConsumeFilter");

        bool successOnFaultCalled = false;
        var successFilter = new ResultConsumeFilter<SampleMsg>((_, _) => { successOnFaultCalled = true; return Task.CompletedTask; });
        var successCtx = Substitute.For<ConsumeContext<SampleMsg>>();
        successCtx.TryGetPayload(out Arg.Any<IResultOutcome>()!).Returns(ci =>
        {
            ci[0] = (IResultOutcome)Result.Success();
            return true;
        });
        var okPipe = Substitute.For<IPipe<ConsumeContext<SampleMsg>>>();
        await successFilter.Send(successCtx, okPipe);
        successOnFaultCalled.Should().BeFalse();
        await successCtx.DidNotReceive().Publish(Arg.Any<ResultFault>(), Arg.Any<System.Threading.CancellationToken>());

        var splitRetryable = Error.Create("MT.Split1", "D")
            .WithRetryability(ErrorRetryability.Permanent)
            .WithMetadata("isRetryable", true)
            .Build();
        var splitCtx = Substitute.For<ConsumeContext<SampleMsg>>();
        splitCtx.TryGetPayload(out Arg.Any<IResultOutcome>()!).Returns(ci =>
        {
            ci[0] = (IResultOutcome)Result.Failure(splitRetryable);
            return true;
        });
        await Assert.ThrowsAsync<ResultTransientFaultException>(() => defaultFilter.Send(splitCtx, okPipe));

        // Verify Send registers ResultConsumeFilter<TMessage> payload on ConsumeContext
        ResultConsumeFilter<SampleMsg>? capturedFilter = null;
        var payloadCtx = Substitute.For<ConsumeContext<SampleMsg>>();
        payloadCtx.AddOrUpdatePayload(
            Arg.Any<PayloadFactory<ResultConsumeFilter<SampleMsg>>>(),
            Arg.Any<UpdatePayloadFactory<ResultConsumeFilter<SampleMsg>>>())
            .Returns(ci =>
            {
                capturedFilter = ci.ArgAt<PayloadFactory<ResultConsumeFilter<SampleMsg>>>(0)();
                return capturedFilter!;
            });
        await defaultFilter.Send(payloadCtx, okPipe);
        capturedFilter.Should().BeSameAs(defaultFilter);

        // Verify UseResultFilter extension registers filter and guards null configurator
        Assert.Throws<ArgumentNullException>("configurator", () => ((IConsumePipeConfigurator)null!).UseResultFilter<SampleMsg>());
        var pipeCfg = Substitute.For<IConsumePipeConfigurator>();
        pipeCfg.UseResultFilter<SampleMsg>();
        pipeCfg.ReceivedCalls().Should().ContainSingle(c => c.GetMethodInfo().Name == "AddPipeSpecification");

        // ResultConsumer: null context guard, standalone publish vs deferred when filter payload is active, uninitialized throws
        var consumer = new TestResultConsumer(Result.Failure(Error.Validation("MT.Perm", "Bad")));
        await Assert.ThrowsAsync<ArgumentNullException>("context", () => consumer.Consume(null!));

        var ctxNoFilter = Substitute.For<ConsumeContext<SampleMsg>>();
        ctxNoFilter.TryGetPayload(out Arg.Any<ResultConsumeFilter<SampleMsg>>()!).Returns(false);
        await consumer.Consume(ctxNoFilter);
        await ctxNoFilter.Received(1).Publish(Arg.Is<ResultFault>(f => f.Code == "MT.Perm"), Arg.Any<System.Threading.CancellationToken>());

        var ctxWithFilter = Substitute.For<ConsumeContext<SampleMsg>>();
        ctxWithFilter.TryGetPayload(out Arg.Any<ResultConsumeFilter<SampleMsg>>()!).Returns(ci =>
        {
            ci[0] = defaultFilter;
            return true;
        });
        await consumer.Consume(ctxWithFilter);
        await ctxWithFilter.DidNotReceive().Publish(Arg.Any<ResultFault>(), Arg.Any<System.Threading.CancellationToken>());

        var uninitConsumer = new TestResultConsumer(default(Result));
        var uninitCtx = Substitute.For<ConsumeContext<SampleMsg>>();
        var exUninit = await Assert.ThrowsAsync<InvalidOperationException>(() => uninitConsumer.Consume(uninitCtx));
        exUninit.Message.Should().Contain("uninitialized");
    }
}
