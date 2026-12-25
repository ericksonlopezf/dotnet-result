// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Threading.Tasks.Sources;
using AwesomeAssertions;
using Xunit;

namespace EricksonLopez.Result.Tests.Audit;

public sealed class Wave1AuditRegressionTests
{
    [Fact]
    public void Error_Sentinel_UnderActiveActivity_NeverCapturesAmbientTraceId()
    {
        using var activity = new Activity("StaticInitSimulation").Start();
        var sentinel = Error.Sentinel("Catalog.OutOfStock", "Item is out of stock.", ErrorType.Domain, ErrorSeverity.Warning, ErrorRetryability.Permanent);

        sentinel.TraceId.Should().BeNull();
        sentinel.Code.Should().Be("Catalog.OutOfStock");
        sentinel.Type.Should().Be(ErrorType.Domain);
        sentinel.Severity.Should().Be(ErrorSeverity.Warning);
        sentinel.Retryability.Should().Be(ErrorRetryability.Permanent);
    }

    [Fact]
    public void ErrorBuilder_WithInnerError_And_WithInnerErrors_RejectNullElements_And_MetadataRejectsWhitespaceKeys()
    {
        var builder = Error.Create("Root.Err", "Root description");

        Assert.Throws<ArgumentNullException>(() => builder.WithInnerError(null!));
        Assert.Throws<ArgumentNullException>(() => builder.WithInnerErrors((IEnumerable<Error>)null!));
        Assert.Throws<ArgumentException>(() => builder.WithInnerErrors(new Error[] { Error.Failure("Ok", "Ok"), null! }));
        Assert.Throws<ArgumentException>(() => builder.WithInnerErrors(ImmutableArray.Create<Error>(Error.Failure("Ok", "Ok"), null!)));
        Assert.Throws<ArgumentException>(() => builder.WithMetadata("   ", "val"));
        Assert.Throws<ArgumentException>(() => builder.WithMetadata(new[] { new KeyValuePair<string, object>("", "val") }));
    }

    [Fact]
    public void Error_NotFound_ValidatesNullCode_And_EntityNotFound_FormatsDeterministically()
    {
        Assert.Throws<ArgumentNullException>(() => Error.NotFound(null!, "missing"));
        Assert.Throws<ArgumentException>(() => Error.NotFound("   ", "missing"));

        var entityErr = Error.EntityNotFound("Order", 42);
        entityErr.Code.Should().Be("Order.NotFound");
        entityErr.Type.Should().Be(ErrorType.NotFound);
        entityErr.Description.Should().Contain("42");
    }

    [Fact]
    public void Error_Equals_And_StrictEquals_SupportDeepHierarchies_BeyondDepth32_WithoutThrowing()
    {
        Error chainA = Error.Failure("Leaf", "Same leaf").WithMetadata("k", "v");
        Error chainB = Error.Failure("Leaf", "Same leaf").WithMetadata("k", "v");
        Error chainDiff = Error.Failure("Leaf", "Different leaf").WithMetadata("k", "v");

        for (int i = 1; i <= 80; i++)
        {
            chainA = Error.Create($"Node.{i}", $"Desc {i}").WithInnerError(chainA).Build();
            chainB = Error.Create($"Node.{i}", $"Desc {i}").WithInnerError(chainB).Build();
            chainDiff = Error.Create($"Node.{i}", $"Desc {i}").WithInnerError(chainDiff).Build();
        }

        chainA.Equals(chainB).Should().BeTrue();
        chainA.StrictEquals(chainB).Should().BeTrue();
        chainA.GetHashCode().Should().Be(chainB.GetHashCode());

        chainA.Equals(chainDiff).Should().BeFalse();
        chainA.StrictEquals(chainDiff).Should().BeFalse();

        var set = new HashSet<Error> { chainA };
        set.Contains(chainB).Should().BeTrue();
        set.Contains(chainDiff).Should().BeFalse();
    }

    [Fact]
    public void Error_ToString_RedactsSensitiveMetadataKeys_AndSanitizesControlCharacters()
    {
        var err = Error.Failure("Auth.Failed", "Login failed\r\nFORGED_LOG")
            .WithMetadata("username", "alice")
            .WithMetadata("password", "s3cr3t!")
            .WithMetadata("api_key", "key-12345");

        string rendered = err.ToString();
        rendered.Should().Contain("username=alice");
        rendered.Should().Contain("password=[REDACTED]");
        rendered.Should().Contain("api_key=[REDACTED]");
        rendered.Should().NotContain("s3cr3t!");
        rendered.Should().NotContain("key-12345");
        rendered.Should().NotContain("\r");
        rendered.Should().NotContain("\n");

        string noMeta = err.ToDetailedString(includeMetadata: false);
        noMeta.Should().NotContain("Metadata=");
    }

    [Fact]
    public void Bind_Recover_Combine_Ensure_TryState_EnforceInitializedAndNullContracts()
    {
        Assert.Throws<InvalidOperationException>(() => Result.Success().Bind(static () => default(Result)));
        Assert.Throws<InvalidOperationException>(() => Result.Success(10).Bind(static _ => default(Result<int>)));
        Assert.Throws<InvalidOperationException>(() => Result.Failure(Error.Failure("E", "D")).Recover(static _ => default));
        Assert.Throws<InvalidOperationException>(() => Result.Failure<int>(Error.Failure("E", "D")).Recover(static _ => default));

        Assert.Throws<ArgumentNullException>(() => Result.Failure(Error.Failure("E", "D")).Ensure(static () => true, (Error)null!));
        Assert.Throws<ArgumentNullException>(() => Result.Combine((Result[])null!));
        Assert.Throws<ArgumentNullException>(() => Result.Combine<int>((Result<int>[])null!));

        var enumerableCombined = Result.Combine((IEnumerable<Result>)new List<Result>
        {
            Result.Success(),
            Result.Failure(Error.Failure("E1", "D1")),
            Result.Failure(Error.Failure("E2", "D2"))
        });
        enumerableCombined.IsFailure.Should().BeTrue();
        enumerableCombined.Error.InnerErrors.Length.Should().Be(2);

        var ensureState = Result.Success().Ensure(42, static s => s < 0, static s => Error.Validation("Val.State", $"Invalid {s}"));
        ensureState.IsFailure.Should().BeTrue();
        ensureState.Error.Description.Should().Be("Invalid 42");

        var tryState = Result.Try(21, static s => s * 2, static (s, ex) => Error.Failure($"Op.{s}", ex.Message));
        tryState.IsSuccess.Should().BeTrue();
        tryState.Value.Should().Be(42);
    }

    [Fact]
    public async Task ValueTask_FastPath_ConsumesPooledValueTaskSource_BeforeThrowingOnPreCanceledToken()
    {
        var pooledSource = new PooledResultValueTaskSource();
        pooledSource.Complete(Result.Success(99));
        var valueTask = pooledSource.CreateValueTask();

        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.ThrowsAsync<OperationCanceledException>(async () =>
            await valueTask.Map(static x => x + 1, cts.Token));

        // Prove GetResult was called so the pooled IValueTaskSource token is cleanly released and reusable!
        pooledSource.WasConsumed.Should().BeTrue();
        pooledSource.Reset();
    }

    private sealed class PooledResultValueTaskSource : IValueTaskSource<Result<int>>
    {
        private ManualResetValueTaskSourceCore<Result<int>> _core;

        public bool WasConsumed { get; private set; }

        public void Complete(Result<int> result) => _core.SetResult(result);

        public void Reset()
        {
            WasConsumed = false;
            _core.Reset();
        }

        public ValueTask<Result<int>> CreateValueTask() => new(this, _core.Version);

        public Result<int> GetResult(short token)
        {
            WasConsumed = true;
            return _core.GetResult(token);
        }

        public ValueTaskSourceStatus GetStatus(short token) => _core.GetStatus(token);

        public void OnCompleted(Action<object?> continuation, object? state, short token, ValueTaskSourceOnCompletedFlags flags)
            => _core.OnCompleted(continuation, state, token, flags);
    }
}
