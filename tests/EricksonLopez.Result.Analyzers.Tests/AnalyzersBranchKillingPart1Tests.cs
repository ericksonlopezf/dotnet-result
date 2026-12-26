// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Xunit;

namespace EricksonLopez.Result.Analyzers.Tests;

public sealed class AnalyzersBranchKillingPart1Tests
{
    [Fact]
    public async Task BoolOperatorUsageCodeFix_EquivalenceKey_IsExact()
    {
        const string source = @"
public class C
{
    public int M(Result<int> r) => r ? 1 : 0;
}";
        var actions = await AnalyzerTestHelper.GetCodeActionsAsync<BoolOperatorUsageAnalyzer, BoolOperatorUsageCodeFix>(source, "RESULT013");
        var action = Assert.Single(actions);
        action.EquivalenceKey.Should().Be("UseIsSuccess");
        var fixedCode = await AnalyzerTestHelper.ApplyCodeFixAsync<BoolOperatorUsageAnalyzer, BoolOperatorUsageCodeFix>(source, "RESULT013");
        fixedCode.Should().Contain("r.IsSuccess");
    }

    [Fact]
    public async Task HashSetErrorEqualityCodeFix_CoversAliasUsing_NestedCalls_CreateBuilder_And_NamedComparerSlots()
    {
        // Alias using + enclosing invocation (Consume(new HashSet<Error>())) + explicit comparer: null + named keyComparer: null
        const string source1 = @"
// using EricksonLopez.Result;
using R = EricksonLopez.Result;
using System.Collections.Immutable;
public class C
{
    private static void Consume(object o) { }
    public void M()
    {
        Consume(new HashSet<R.Error>());
    }
}";
        var actions1 = await AnalyzerTestHelper.GetCodeActionsAsync<HashSetErrorEqualityAnalyzer, HashSetErrorEqualityCodeFix>(source1, "RESULT007");
        actions1.Select(a => a.EquivalenceKey).Should().ContainInOrder("UseStrictComparer", "UseDefaultComparer");
        var fixed1 = await AnalyzerTestHelper.ApplyCodeFixAsync<HashSetErrorEqualityAnalyzer, HashSetErrorEqualityCodeFix>(source1, "RESULT007");
        fixed1.Should().Contain("new HashSet<R.Error>(global::EricksonLopez.Result.ErrorEqualityComparer.Strict)");
        fixed1.Should().NotContain("Consume(new HashSet<R.Error>(),");

        const string sourceBuilder = @"
using System.Collections.Immutable;
public class C
{
    public void M()
    {
        _ = ImmutableHashSet.CreateBuilder<Error>();
    }
}";
        var fixedBuilder = await AnalyzerTestHelper.ApplyCodeFixAsync<HashSetErrorEqualityAnalyzer, HashSetErrorEqualityCodeFix>(sourceBuilder, "RESULT007");
        fixedBuilder.Should().Contain("ImmutableHashSet.CreateBuilder<Error>(ErrorEqualityComparer.Strict)");

        const string sourceNamed = @"
public class C
{
    public void M()
    {
        _ = new Dictionary<Error, int>(comparer: null, capacity: 10);
    }
}";
        var fixedNamed = await AnalyzerTestHelper.ApplyCodeFixAsync<HashSetErrorEqualityAnalyzer, HashSetErrorEqualityCodeFix>(sourceNamed, "RESULT007");
        fixedNamed.Should().Contain("comparer: ErrorEqualityComparer.Strict, capacity: 10");

        const string sourceImmNamed = @"
using System.Collections.Immutable;
public class C
{
    public void M()
    {
        _ = ImmutableDictionary.CreateRange<Error, int>(keyComparer: null, items: Array.Empty<KeyValuePair<Error, int>>());
    }
}";
        var fixedImmNamed = await AnalyzerTestHelper.ApplyCodeFixAsync<HashSetErrorEqualityAnalyzer, HashSetErrorEqualityCodeFix>(sourceImmNamed, "RESULT007");
        fixedImmNamed.Should().Contain("keyComparer: ErrorEqualityComparer.Strict, items:");

        const string sourceNonComparerFirst = @"
public class C
{
    public void M()
    {
        _ = new Dictionary<Error, int>(new Dictionary<Error, int>(), null);
    }
}";
        var fixedNonComp = await AnalyzerTestHelper.ApplyCodeFixAsync<HashSetErrorEqualityAnalyzer, HashSetErrorEqualityCodeFix>(sourceNonComparerFirst, "RESULT007");
        fixedNonComp.Should().Contain("new Dictionary<Error, int>(new Dictionary<Error, int>(), ErrorEqualityComparer.Strict)");
    }

    [Fact]
    public async Task DefaultResultReturnCodeFix_CoversAliasUsing_ArrowExpressions_And_ExactKeys()
    {
        const string sourceAliasVal = @"
// using EricksonLopez.Result;
using R = EricksonLopez.Result;
public class C
{
    public R.Result<int> GetVal() => default;
}";
        var actionsVal = await AnalyzerTestHelper.GetCodeActionsAsync<DefaultResultReturnAnalyzer, DefaultResultReturnCodeFix>(sourceAliasVal, "RESULT012");
        actionsVal.Select(a => a.EquivalenceKey).Should().ContainInOrder("ReturnResultSuccess", "ReturnResultFailure");
        actionsVal[0].Title.Should().Be("Return Result.Success(default(int)!)");
        actionsVal[1].Title.Should().Be("Return Result.Failure<int>(...)");

        var fixedVal = await AnalyzerTestHelper.ApplyCodeFixAsync<DefaultResultReturnAnalyzer, DefaultResultReturnCodeFix>(sourceAliasVal, "RESULT012");
        fixedVal.Should().Contain("global::EricksonLopez.Result.Result.Success(default(int)!)");

        const string sourceAliasVoid = @"
// using EricksonLopez.Result;
using R = EricksonLopez.Result;
public class C
{
    public R.Result GetVoid() { return default; }
}";
        var actionsVoid = await AnalyzerTestHelper.GetCodeActionsAsync<DefaultResultReturnAnalyzer, DefaultResultReturnCodeFix>(sourceAliasVoid, "RESULT012");
        actionsVoid.Select(a => a.EquivalenceKey).Should().ContainInOrder("ReturnResultSuccess", "ReturnResultFailure");
        actionsVoid[0].Title.Should().Be("Return Result.Success()");
        var fixedVoid = await AnalyzerTestHelper.ApplyCodeFixAsync<DefaultResultReturnAnalyzer, DefaultResultReturnCodeFix>(sourceAliasVoid, "RESULT012");
        fixedVoid.Should().Contain("return global::EricksonLopez.Result.Result.Success();");

        const string sourceRef = @"
// using EricksonLopez.Result;
using R = EricksonLopez.Result;
public class C
{
    public R.Result<string> GetRef() => default;
}";
        var actionsRef = await AnalyzerTestHelper.GetCodeActionsAsync<DefaultResultReturnAnalyzer, DefaultResultReturnCodeFix>(sourceRef, "RESULT012");
        var refAction = Assert.Single(actionsRef);
        refAction.EquivalenceKey.Should().Be("ReturnResultFailure");
        refAction.Title.Should().Be("Return Result.Failure<string>(...)");
        var fixedRef = await AnalyzerTestHelper.ApplyCodeFixAsync<DefaultResultReturnAnalyzer, DefaultResultReturnCodeFix>(sourceRef, "RESULT012");
        fixedRef.Should().Contain("global::EricksonLopez.Result.Result.Failure<string>(global::EricksonLopez.Result.Error.Failure(\"Error.Code\", \"Error description\"))");

        const string sourceTwoParam = @"
public class C
{
    public EricksonLopez.Result.Generic.Result<int, string> GetTwo() => default;
}";
        var actionsTwo = await AnalyzerTestHelper.GetCodeActionsAsync<DefaultResultReturnAnalyzer, DefaultResultReturnCodeFix>(sourceTwoParam, "RESULT012");
        var twoAction = Assert.Single(actionsTwo);
        twoAction.EquivalenceKey.Should().Be("ReturnResultSuccess");
        twoAction.Title.Should().Be("Return Result.Success(default(int)!)");
        var fixedTwo = await AnalyzerTestHelper.ApplyCodeFixAsync<DefaultResultReturnAnalyzer, DefaultResultReturnCodeFix>(sourceTwoParam, "RESULT012");
        fixedTwo.Should().Contain("global::EricksonLopez.Result.Generic.Result<int, string>.Success(default(int)!)");
    }

    [Fact]
    public async Task ErrorBuilderDiscardedReturnCodeFix_CoversQueryRangeVar_PostDeclarationLocal_And_LocalFuncParam()
    {
        const string source = @"
public class C
{
    public void M()
    {
        Error.Create(""A"", ""B"").WithType(ErrorType.Validation);
        var builder = 1;
        _ = builder;
        static void Local(int builder2) { }
    }
}";
        var fixed1 = await AnalyzerTestHelper.ApplyCodeFixAsync<ErrorBuilderDiscardedReturnAnalyzer, ErrorBuilderDiscardedReturnCodeFix>(source, "RESULT003");
        fixed1.Should().Contain("var builder3 = Error.Create(\"A\", \"B\").WithType(ErrorType.Validation);");

        const string sourceQueryAndLocal = @"
using System;
using System.Linq;
public class C
{
    public void M2()
    {
        var q = from builder in new[] { 1 }
                select (Action)(() =>
                {
                    Error.Create(""A"", ""B"").WithType(ErrorType.Validation);
                    static void Helper(int builder2) { }
                    Helper(builder);
                });
        _ = q.ToList();
    }
}";
        var fixed2 = await AnalyzerTestHelper.ApplyCodeFixAsync<ErrorBuilderDiscardedReturnAnalyzer, ErrorBuilderDiscardedReturnCodeFix>(sourceQueryAndLocal, "RESULT003");
        fixed2.Should().Contain("var builder3 = Error.Create(\"A\", \"B\").WithType(ErrorType.Validation);");
    }

    [Fact]
    public async Task ClosureCaptureCodeFix_CoversStaticLocalFunc_ReadWriteCombo_7Captures_ZeroParam_StaticInvocation_And_BaseGenericThis()
    {
        // 1. Static local function alongside read capture should allow fix; read+write combo should NOT allow fix
        const string sourceStaticLocal = @"
public class C
{
    public Result<int> M(Result<int> r)
    {
        int x = 10;
        static int Helper(int v) => v + 1;
        return r.Map(v => Helper(v) + x);
    }
}";
        var fixedStaticLocal = await AnalyzerTestHelper.ApplyCodeFixAsync<ClosureCaptureAnalyzer, ClosureCaptureCodeFix>(sourceStaticLocal, "RESULT004");
        fixedStaticLocal.Should().Contain("r.Map(x, static (state, v) => Helper(v) + state)");

        const string sourceReadAndWrite = @"
public class C
{
    public Result<int> M(Result<int> r)
    {
        int readOnly = 1;
        int mutated = 0;
        return r.Map(v => { mutated++; return v + readOnly; });
    }
}";
        var actionsRw = await AnalyzerTestHelper.GetCodeActionsAsync<ClosureCaptureAnalyzer, ClosureCaptureCodeFix>(sourceReadAndWrite, "RESULT004");
        actionsRw.Should().BeEmpty();

        // 2. Exactly 7 captures allowed vs 8 disallowed
        const string source7 = @"
public class C
{
    public Result<int> M(Result<int> r)
    {
        int a1 = 1, a2 = 2, a3 = 3, a4 = 4, a5 = 5, a6 = 6, a7 = 7;
        return r.Map(v => v + a1 + a2 + a3 + a4 + a5 + a6 + a7);
    }
}";
        var fixed7 = await AnalyzerTestHelper.ApplyCodeFixAsync<ClosureCaptureAnalyzer, ClosureCaptureCodeFix>(source7, "RESULT004");
        fixed7.Should().Contain("r.Map((a1, a2, a3, a4, a5, a6, a7), static (state, v) =>");

        const string source8 = @"
public class C
{
    public Result<int> M(Result<int> r)
    {
        int a1 = 1, a2 = 2, a3 = 3, a4 = 4, a5 = 5, a6 = 6, a7 = 7, a8 = 8;
        return r.Map(v => v + a1 + a2 + a3 + a4 + a5 + a6 + a7 + a8);
    }
}";
        (await AnalyzerTestHelper.GetCodeActionsAsync<ClosureCaptureAnalyzer, ClosureCaptureCodeFix>(source8, "RESULT004")).Should().BeEmpty();

        // 3. Zero-parameter parenthesized lambda () => outer + static extension invocation syntax
        const string sourceZeroParam = @"
public class C
{
    public Result<int> M(Result r)
    {
        int outer = 5;
        return r.Map(() => outer);
    }
}";
        var fixedZero = await AnalyzerTestHelper.ApplyCodeFixAsync<ClosureCaptureAnalyzer, ClosureCaptureCodeFix>(sourceZeroParam, "RESULT004");
        fixedZero.Should().Contain("r.Map(outer, static (state) => state)");

        const string sourceStaticCall = @"
public class C
{
    public Result<int> M(Result<int> r)
    {
        int outer = 5;
        return ResultSyncExtensions.Map(r, x => x + outer);
    }
}";
        var fixedStatic = await AnalyzerTestHelper.ApplyCodeFixAsync<ClosureCaptureAnalyzer, ClosureCaptureCodeFix>(sourceStaticCall, "RESULT004");
        fixedStatic.Should().Contain("ResultSyncExtensions.Map(r, outer, static (state, x) => x + state)");

        // 4. Implicit this with base class + generic method invocation + local var + self parameter
        const string sourceBaseGeneric = @"
public class BaseC
{
    protected T Echo<T>(T v) => v;
}
public class DerivedC : BaseC
{
    public Result<int> M(Result<int> r)
    {
        int k = 3;
        return r.Map(v => Echo<int>(v) + k);
    }
}";
        var fixedBaseGeneric = await AnalyzerTestHelper.ApplyCodeFixAsync<ClosureCaptureAnalyzer, ClosureCaptureCodeFix>(sourceBaseGeneric, "RESULT004");
        fixedBaseGeneric.Should().Contain("r.Map((k, self: this), static (state, v) => state.self.Echo<int>(v) + state.k)");

        const string sourceSelfOnly = @"
public class BaseC
{
    protected T Echo<T>(T v) => v;
}
public class DerivedC : BaseC
{
    public Result<int> M(Result<int> r) => r.Map(v => Echo<int>(v));
}";
        var fixedSelfOnly = await AnalyzerTestHelper.ApplyCodeFixAsync<ClosureCaptureAnalyzer, ClosureCaptureCodeFix>(sourceSelfOnly, "RESULT004");
        fixedSelfOnly.Should().Contain("r.Map(this, static (self, v) => self.Echo<int>(v))");
    }

    [Fact]
    public async Task LargeResultValueAnalyzer_CoversIndexer_ExactEnvelopeSize_Enums_InlineArrays_And_RepeatedNestedStructs()
    {
        const string source = @"
using System.Runtime.CompilerServices;

public enum LongEnum : long { A = 1 }

public struct SmallPair { public int A; public byte B; } // size 8, align 4

[InlineArray(25)]
public struct ByteBuf25 { private byte _b; } // size 25, align 1 -> envelope = 8 + 25 + 1 = 34 -> 40 bytes

[InlineArray(4)]
public struct PairInline4 { private SmallPair _p; } // stride 8 * 4 = 32 -> envelope = 48 bytes

[InlineArray(4)]
public struct ByteInline4 { private byte _b; } // 4 bytes -> envelope = 16 bytes (OK)

public struct WithEnums { public byte B; public LongEnum E1, E2, E3; } // 1 + 24 -> 32 bytes -> envelope 48 bytes

public struct Pair16 { public long A, B; } // 16 bytes
public struct ReusedNested { public Pair16 First; public Pair16 Second; } // 32 bytes (visited.Remove needed!) -> envelope 48 bytes

[AttributeUsage(AttributeTargets.Struct)]
public sealed class CustomInlineAttribute(int len) : Attribute { public int Len { get; } = len; }

[CustomInline(10)]
public struct NotRealInline { public int A; }

public struct EmptyS { }

public class TestClass
{
    public Result<int> this[Result<ByteBuf25> idx] => Result.Success(0);
    public Result<PairInline4> GetInline() => default!;
    public Result<ByteInline4> GetSmallInline() => default!;
    public Result<WithEnums> GetEnums() => default!;
    public Result<ReusedNested> GetNested() => default!;
    public Result<NotRealInline> GetFakeInline() => default!;
    public Result<EmptyS> GetEmpty() => default!;
}";
        var diags = (await AnalyzerTestHelper.GetDiagnosticsAsync<LargeResultValueAnalyzer>(source))
            .Where(d => d.Id == "RESULT001")
            .ToList();

        diags.Should().Contain(d => d.GetMessage().Contains("ByteBuf25") && d.GetMessage().Contains("40"));
        diags.Should().Contain(d => d.GetMessage().Contains("PairInline4"));
        diags.Should().Contain(d => d.GetMessage().Contains("WithEnums"));
        diags.Should().Contain(d => d.GetMessage().Contains("ReusedNested"));
        diags.Should().NotContain(d => d.GetMessage().Contains("ByteInline4"));
        diags.Should().NotContain(d => d.GetMessage().Contains("NotRealInline"));
        diags.Should().NotContain(d => d.GetMessage().Contains("EmptyS"));
    }

    [Fact]
    public async Task ResultExceptionBehaviorMessageAnalyzer_CoversOtherTypes_OtherParams_StackTrace_StringConcat_And_MethodGroup()
    {
        const string source = @"
public static class ResultMediatRExtensions
{
    public static void AddResultExceptionBehavior(object services, Func<Exception, string> errorFactory, int other = 0) {}
    public static void AddOtherBehavior(object services, Func<Exception, string> errorFactory) {}
}

public class TestClass
{
    private static string SafeMapper(Exception ex) => ""Safe static message"";
    private static string LeakyMapper(Exception ex) => ex.StackTrace ?? ""fallback"";

    public void Configure(object services)
    {
        ResultMediatRExtensions.AddOtherBehavior(services, ex => ex.Message);
        ResultMediatRExtensions.AddResultExceptionBehavior(services, ex => ""Static"", 1 + 2);
        ResultMediatRExtensions.AddResultExceptionBehavior(services, ex => ex.StackTrace ?? """");
        ResultMediatRExtensions.AddResultExceptionBehavior(services, ex => ""Err: "" + ex);
        ResultMediatRExtensions.AddResultExceptionBehavior(services, SafeMapper);
        ResultMediatRExtensions.AddResultExceptionBehavior(services, LeakyMapper);
    }
}";
        var diags = (await AnalyzerTestHelper.GetDiagnosticsAsync<ResultExceptionBehaviorMessageAnalyzer>(source))
            .Where(d => d.Id == "RESULT010")
            .ToList();

        diags.Should().HaveCount(3);
    }
}
