// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace EricksonLopez.Result.Tests.Audit;

public sealed class CoreErrorAndResultRemainingBranchTests
{
    private sealed class CustomOutcomeStub : IResultOutcome
    {
        public bool IsSuccess => true;
        public bool IsFailure => false;
        public bool IsUninitialized => false;
        public Error? Error => null;
        public object? RawValue => null;
    }

    [Fact]
    public void Error_WhitespaceGuardsNullInnerElementsDeepRecursionAndToString_BehavesAsExpected()
    {
        // Whitespace guards on static factories & builder & Error.WithMetadata
        Assert.Throws<ArgumentException>("code", () => Error.Sentinel("   ", "desc"));
        Assert.Throws<ArgumentException>("description", () => Error.Sentinel("Code", "   "));
        Assert.Throws<ArgumentException>("description", () => Error.NotFound("Code", "   "));
        Assert.Throws<ArgumentException>("entityName", () => Error.EntityNotFound("   ", 1));
        Assert.Throws<ArgumentException>("key", () => Error.Failure("C", "D").WithMetadata("   ", 1));
        Assert.Throws<ArgumentException>("kvp.Key", () => Error.Validation("C", "D", new Dictionary<string, object> { ["   "] = 1 }));
        Assert.Throws<ArgumentException>("kvp.Key", () => Error.Failure("C", "D").WithMetadata((IReadOnlyDictionary<string, object>)new Dictionary<string, object> { ["   "] = 1 }));
        Assert.Throws<ArgumentException>("kvp.Key", () => Error.Failure("C", "D").WithMetadata(new[] { new KeyValuePair<string, object>("   ", 1) }));
        var validMeta = Error.Failure("C", "D").WithMetadata(new[] { new KeyValuePair<string, object>("k", 1) });
        Assert.Equal(1, validMeta.Metadata["k"]);
        var errWithEmpty = Error.Failure("C", "D").WithMetadata("k", 1);
        Assert.Equal(1, errWithEmpty.Metadata["k"]);

        Assert.Throws<ArgumentException>("innerErrors", () => Error.Create("C", "D").WithInnerErrors(ImmutableArray.Create<Error>(new Error[] { null! })));
        var exIEnum = Assert.Throws<ArgumentException>("innerErrors", () => Error.Create("C", "D").WithInnerErrors((IEnumerable<Error>)new Error[] { null! }));
        Assert.Contains("Inner errors collection cannot contain null elements.", exIEnum.Message);

        // RequestId Guid overload on Error
        var guid = Guid.NewGuid();
        var eReq = Error.Failure("C", "D").WithRequestId((Guid?)guid);
        Assert.Equal(guid.ToString(), eReq.Metadata[Error.RequestIdMetadataKey]);
        var eNoReq = Error.Failure("C", "D").WithRequestId((Guid?)null);
        Assert.False(eNoReq.HasMetadata);

        // ToString / ToDetailedString: simple fast-path vs metadata redaction, sorted keys, newline/null sanitization, multi inner errors, depth >= 4
        var plain = Error.Failure("C1", "Desc");
        Assert.Equal("[Failure] C1: Desc", plain.ToString());

        var dirty = Error.Failure("C\r\n\0", "D\r\n\0")
            .WithTraceId("tr\n1")
            .WithCorrelationId("cr\r2")
            .WithMetadata("zKey", "val\0x")
            .WithMetadata("aKey", "alpha")
            .WithMetadata("nullKey", null!)
            .WithMetadata("pwd", "secret123")
            .WithMetadata("attemptedValue", "secretVal")
            .WithMetadata("comparisonValue", "secretCmp");
        var detailed = dirty.ToDetailedString(includeMetadata: true);
        Assert.Contains("[Failure] C   : D   ", detailed);
        Assert.Contains("TraceId=tr 1", detailed);
        Assert.Contains("CorrelationId=cr 2", detailed);
        Assert.Contains(" | Metadata={aKey=alpha, ", detailed);
        Assert.Contains("attemptedValue=[REDACTED]", detailed);
        Assert.Contains("comparisonValue=[REDACTED]", detailed);
        Assert.Contains("nullKey=, ", detailed);
        Assert.Contains("pwd=[REDACTED]", detailed);
        Assert.Contains("zKey=val x}", detailed);
        Assert.DoesNotContain("secret123", detailed);

        var noMetaDetailed = dirty.ToDetailedString(includeMetadata: false);
        Assert.DoesNotContain("Metadata={", noMetaDetailed);

        // Multi inner errors & depth >= 4 truncation
        var leaf = Error.Validation("Leaf", "Leaf desc");
        var d5 = leaf;
        for (int i = 0; i < 5; i++)
        {
            d5 = Error.Failure($"N{i}", $"D{i}", d5);
        }
        var d5Text = d5.ToString();
        Assert.Contains(" | InnerErrors=[1 nested]", d5Text);

        var multiInner = Error.Failure("Outer", "Outer desc", Error.Validation("E1", "D1"), Error.Validation("E2", "D2"));
        Assert.Contains(" | InnerErrors=[[Validation] E1: D1; [Validation] E2: D2]", multiInner.ToString());

        // Deep recursion >= MaxRecursionDepth (32) equality, differing inner count inside iterative branch, & ReferenceEquals inner arrays
        Error deepA = Error.Validation("Deep", "Leaf");
        Error deepB = Error.Validation("Deep", "Leaf");
        Error deepDiffCount = Error.Failure("Deep", "Leaf", Error.Validation("C1", "D1"), Error.Validation("C2", "D2"));
        Error deepOneCount = Error.Failure("Deep", "Leaf", Error.Validation("C1", "D1"));
        for (int i = 0; i < 34; i++)
        {
            deepA = Error.Failure("Wrap", "W", deepA);
            deepB = Error.Failure("Wrap", "W", deepB);
            deepDiffCount = Error.Failure("Wrap", "W", deepDiffCount);
            deepOneCount = Error.Failure("Wrap", "W", deepOneCount);
        }
        Assert.True(deepA.Equals(deepB));
        Assert.True(ErrorEqualityComparer.Strict.Equals(deepA, deepB));
        Assert.False(deepOneCount.Equals(deepDiffCount));
        Assert.False(ErrorEqualityComparer.Strict.Equals(deepOneCount, deepDiffCount));

        // Different inner error counts & same ReferenceEquals inner error
        var sharedInner = Error.Validation("Shared", "S");
        var outer1 = Error.Failure("O", "D", sharedInner);
        var outer2 = Error.Failure("O", "D", sharedInner);
        var outerTwoInners = Error.Failure("O", "D", sharedInner, Error.Validation("Extra", "E"));
        Assert.True(outer1.Equals(outer2));
        Assert.True(ErrorEqualityComparer.Strict.Equals(outer1, outer2));
        Assert.False(outer1.Equals(outerTwoInners));
        Assert.False(ErrorEqualityComparer.Strict.Equals(outer1, outerTwoInners));

        // Hash codes must distinguish Code, Type, InnerErrors length, null Error in EqualityComparer, and Strict metadata key sorting
        Assert.NotEqual(Error.Failure("A", "D").GetHashCode(), Error.Failure("B", "D").GetHashCode());
        Assert.NotEqual(Error.Failure("A", "D").GetHashCode(), Error.Validation("A", "D").GetHashCode());
        Assert.NotEqual(outer1.GetHashCode(), outerTwoInners.GetHashCode());
        Assert.Throws<ArgumentNullException>("obj", () => ErrorEqualityComparer.Default.GetHashCode(null!));
        Assert.Throws<ArgumentNullException>("obj", () => ErrorEqualityComparer.Strict.GetHashCode(null!));

        var metaOrder1 = Error.Failure("M", "D").WithMetadata("b", 2).WithMetadata("a", 1);
        var metaOrder2 = Error.Failure("M", "D").WithMetadata("a", 1).WithMetadata("b", 2);
        Assert.Equal(ErrorEqualityComparer.Strict.GetHashCode(metaOrder1), ErrorEqualityComparer.Strict.GetHashCode(metaOrder2));
    }

    [Fact]
    public void ErrorBuilder_AllUninitializedAndNullOrEmptyHelpers_BehaveAsExpected()
    {
        ErrorBuilder uninit = default;
        Assert.Throws<InvalidOperationException>(() => uninit.WithCategory(null));
        Assert.Throws<InvalidOperationException>(() => uninit.WithIsRetryable(true));
        Assert.Throws<InvalidOperationException>(() => uninit.WithSuggestedAction(null));
        Assert.Throws<InvalidOperationException>(() => uninit.WithDocumentationUrl(null));
        Assert.Throws<InvalidOperationException>(() => uninit.WithValidationErrors(null));
        Assert.Throws<InvalidOperationException>(() => uninit.WithRequestId((string?)null));
        Assert.Throws<InvalidOperationException>(() => uninit.WithRequestId((Guid?)null));
        Assert.Throws<InvalidOperationException>(() => uninit.WithSdkVersion(null));
        Assert.Throws<InvalidOperationException>(() => uninit.WithDetails(null));

        var built = Error.Create("EB.Code", "EB.Desc")
            .WithCategory("   ")
            .WithIsRetryable(false)
            .WithSuggestedAction("   ")
            .WithDocumentationUrl("   ")
            .WithValidationErrors(null)
            .WithRequestId("   ")
            .WithSdkVersion("   ")
            .WithDetails(null)
            .Build();
        Assert.Equal(ErrorRetryability.Permanent, built.Retryability);
        Assert.Single(built.Metadata);
        Assert.False((bool)built.Metadata[Error.IsRetryableMetadataKey]);

        var builtWithValues = Error.Create("EB.Code", "EB.Desc")
            .WithCategory("auth")
            .WithIsRetryable(true)
            .WithSuggestedAction("retry")
            .WithDocumentationUrl("https://example.com")
            .WithValidationErrors("v")
            .WithRequestId("req-1")
            .WithSdkVersion("4.0.0")
            .WithDetails("det")
            .Build();
        Assert.Equal(ErrorRetryability.Transient, builtWithValues.Retryability);
        Assert.Equal("auth", builtWithValues.Metadata[Error.CategoryMetadataKey]);
        Assert.Equal("retry", builtWithValues.Metadata[Error.SuggestedActionMetadataKey]);
        Assert.Equal("https://example.com", builtWithValues.Metadata[Error.DocumentationUrlMetadataKey]);
        Assert.Equal("v", builtWithValues.Metadata[Error.ValidationErrorsMetadataKey]);
        Assert.Equal("req-1", builtWithValues.Metadata[Error.RequestIdMetadataKey]);
        Assert.Equal("4.0.0", builtWithValues.Metadata[Error.SdkVersionMetadataKey]);
        Assert.Equal("det", builtWithValues.Metadata[Error.DetailsMetadataKey]);
    }

    [Fact]
    public async Task Result_CombineValidateAllEnsureHashCodeAndOutcomeContracts_BehavesAsExpected()
    {
        var e1 = Error.Validation("E1", "D1");
        var e2 = Error.Validation("E2", "D2");
        var e3 = Error.Validation("E3", "D3");
        var e4 = Error.Validation("E4", "D4");
        var e5 = Error.Validation("E5", "D5");
        var f1 = Result.Failure(e1);
        var f2 = Result.Failure(e2);
        var f3 = Result.Failure(e3);
        var f4 = Result.Failure(e4);
        var f5 = Result.Failure(e5);

        // Combine multi-failure ordering and descriptions across 2, 3, 4, 5, and span overloads
        var c2 = Result.Combine(f1, f2);
        Assert.Equal("2 errors occurred", c2.Error.Description);
        Assert.Equal(new[] { e1, e2 }, c2.Error.InnerErrors);

        var c3 = Result.Combine(f1, f2, f3);
        Assert.Equal("3 errors occurred", c3.Error.Description);
        Assert.Equal(new[] { e1, e2, e3 }, c3.Error.InnerErrors);

        var c4 = Result.Combine(f1, f2, f3, f4);
        Assert.Equal("4 errors occurred", c4.Error.Description);
        Assert.Equal(new[] { e1, e2, e3, e4 }, c4.Error.InnerErrors);

        var c5 = Result.Combine(f1, f2, f3, f4, f5);
        Assert.Equal("5 errors occurred", c5.Error.Description);
        Assert.Equal(new[] { e1, e2, e3, e4, e5 }, c5.Error.InnerErrors);

        var cSpan = Result.Combine(new[] { f1, f2, f3 });
        Assert.Equal("3 errors occurred", cSpan.Error.Description);

        var cGenericSpan = Result.Combine(new[] { Result.Failure<int>(e1), Result.Failure<int>(e2) });
        Assert.Equal("2 errors occurred", cGenericSpan.Error.Description);

        // ValidateAll null validators arrays + multi-failure descriptions across sync & async variants
        Assert.Throws<ArgumentNullException>("validators", () => Result.ValidateAll((Func<Result>[])null!));
        Assert.Throws<ArgumentNullException>("validators", () => Result.ValidateAll(1, (Func<int, Result>[])null!));

        var vs = Result.ValidateAll(1, _ => f1, _ => f2);
        Assert.Equal("2 validation errors occurred", vs.Error.Description);

        var va1 = await Result.ValidateAllAsync(new Func<CancellationToken, Task<Result>>[] { _ => Task.FromResult(f1), _ => Task.FromResult(f2) });
        Assert.Equal("2 validation errors occurred", va1.Error.Description);

        var va2 = await Result.ValidateAllAsync(1, new Func<int, CancellationToken, Task<Result>>[] { (_, _) => Task.FromResult(f1), (_, _) => Task.FromResult(f2) });
        Assert.Equal("2 validation errors occurred", va2.Error.Description);

        var vv1 = await Result.ValidateAllAsync(new Func<CancellationToken, ValueTask<Result>>[] { _ => ValueTask.FromResult(f1), _ => ValueTask.FromResult(f2) });
        Assert.Equal("2 validation errors occurred", vv1.Error.Description);

        var vv2 = await Result.ValidateAllAsync(1, new Func<int, CancellationToken, ValueTask<Result>>[] { (_, _) => ValueTask.FromResult(f1), (_, _) => ValueTask.FromResult(f2) });
        Assert.Equal("2 validation errors occurred", vv2.Error.Description);

        var vp1 = await Result.ValidateAllParallelAsync(new Func<CancellationToken, Task<Result>>[] { _ => Task.FromResult(f1), _ => Task.FromResult(f2) });
        Assert.Equal("2 validation errors occurred", vp1.Error.Description);

        var vp2 = await Result.ValidateAllParallelAsync(1, new Func<int, CancellationToken, Task<Result>>[] { (_, _) => Task.FromResult(f1), (_, _) => Task.FromResult(f2) });
        Assert.Equal("2 validation errors occurred", vp2.Error.Description);

        // Result.MapError null guards (L1233, L1247)
        Assert.Throws<ArgumentNullException>("mapper", () => Result.Success().MapError(null!));
        Assert.Throws<ArgumentNullException>("mapper", () => Result.Success().MapError(1, null!));

        // Result.Ensure with state + errorFactory (both true and false predicate branches)
        Assert.True(Result.Success().Ensure(42, _ => true, s => Error.Validation("S", s.ToString())).IsSuccess);
        var ensuredFail = Result.Success().Ensure(42, _ => false, s => Error.Validation("S", s.ToString()));
        Assert.True(ensuredFail.IsFailure);
        Assert.Equal("42", ensuredFail.Error.Description);

        // IResultOutcome default interface method + Error on Success + GetHashCode on Failure / null TValue
        IResultOutcome successOutcome = Result.Success();
        IResultOutcome successGenericOutcome = Result.Success(42);
        Assert.Null(successOutcome.Error);
        Assert.Null(successGenericOutcome.Error);

        Assert.NotEqual(Result.Success().GetHashCode(), Result.Failure(e1).GetHashCode());
        Assert.NotEqual(Result.Success<string?>(null).GetHashCode(), Result.Success<string?>("x").GetHashCode());
        Assert.False(((IResultOutcome)Result.Success<string?>(null)).TryGetRawValue<int>(out _));

        IResultOutcome stub = new CustomOutcomeStub();
        Assert.True(stub.TryGetRawValue<string>(out var stubStr));
        Assert.Null(stubStr);
        Assert.False(stub.TryGetRawValue<int>(out _));
    }
}
