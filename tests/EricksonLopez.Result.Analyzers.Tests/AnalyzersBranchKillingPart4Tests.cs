// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using EricksonLopez.Result.Analyzers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Xunit;

namespace EricksonLopez.Result.Analyzers.Tests;

public sealed class AnalyzersBranchKillingPart4Tests
{
    private static readonly MetadataReference[] CachedMetadataReferences = BuildMetadataReferences();

    private static MetadataReference[] BuildMetadataReferences()
    {
        var refs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
        {
            if (!asm.IsDynamic && !string.IsNullOrEmpty(asm.Location))
            {
                refs.Add(asm.Location);
            }
        }

        refs.Add(typeof(Result).Assembly.Location);
        refs.Add(typeof(EricksonLopez.Result.Generic.Result<int, string>).Assembly.Location);
        refs.Add(typeof(EricksonLopez.Result.Maybe.Maybe<int>).Assembly.Location);
        refs.Add(typeof(EricksonLopez.Result.AspNetCore.ResultHttpOptions).Assembly.Location);
        refs.Add(typeof(FrozenSet).Assembly.Location);
        refs.Add(typeof(ImmutableHashSet).Assembly.Location);

        return refs.Select(r => MetadataReference.CreateFromFile(r)).ToArray();
    }

    private static async Task<ImmutableArray<Diagnostic>> RunAnalyzerAsync<TAnalyzer>(params string[] sources)
        where TAnalyzer : DiagnosticAnalyzer, new()
    {
        var syntaxTrees = sources
            .Select(s => CSharpSyntaxTree.ParseText(
                "using System;\nusing System.Collections.Generic;\nusing System.Collections.Immutable;\nusing System.Collections.Frozen;\nusing System.Linq;\nusing System.Threading;\nusing System.Threading.Tasks;\nusing EricksonLopez.Result;\n" + s,
                CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.Latest)))
            .ToArray();

        var compilation = CSharpCompilation.Create(
            "AnalyzerPart4TestAsm",
            syntaxTrees,
            CachedMetadataReferences,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        var compileErrors = compilation.GetDiagnostics()
            .Where(d => d.Severity == DiagnosticSeverity.Error)
            .ToArray();
        compileErrors.Should().BeEmpty("test fixture source must compile cleanly");

        var analyzer = new TAnalyzer();
        var withAnalyzers = compilation.WithAnalyzers(ImmutableArray.Create<DiagnosticAnalyzer>(analyzer));
        return await withAnalyzers.GetAnalyzerDiagnosticsAsync(CancellationToken.None);
    }

    [Fact]
    public async Task HashSetErrorEqualityAnalyzerAndCodeFix_NonLastNamedNullNonComparerNullAndValueTypeKeys_BehavesAsExpected()
    {
        // Analyzer: Key-based LINQ with Error as TKey (TypeArguments[1] == Error while TypeArguments[0] == int),
        // plus non-tracked 2-arg LINQ Zip(errors, nums), plus ImmutableHashSet.Create<Error>() label
        const string analyzerSource = @"
public class C
{
    public void M(int[] nums, Error[] errors)
    {
        _ = nums.DistinctBy(n => errors[0]);
        _ = nums.GroupBy(n => errors[0]);
        _ = nums.ToDictionary(n => errors[0]);
        _ = nums.Zip(errors, (n, e) => n).ToList();
        _ = ImmutableHashSet.Create<Error>();
    }
}";
        var diags = (await RunAnalyzerAsync<HashSetErrorEqualityAnalyzer>(analyzerSource))
            .Where(d => d.Id == "RESULT007")
            .ToList();
        diags.Should().HaveCount(4);
        diags.Should().Contain(d => d.GetMessage().Contains("'DistinctBy<Error>'"));
        diags.Should().Contain(d => d.GetMessage().Contains("'GroupBy<Error>'"));
        diags.Should().Contain(d => d.GetMessage().Contains("'ToDictionary<Error>'"));
        diags.Should().Contain(d => d.GetMessage().Contains("'ImmutableHashSet.Create<Error>'"));

        // CodeFix: comparer: null at index 0 (not last!), keyComparer: null at index 0, non-comparer null arg at last slot,
        // ImmutableHashSet.Create<Error>() with 0 args, ImmutableHashSet.CreateRange(errors), ImmutableDictionary.Create<Error, int>()
        const string sourceNamedComparerFirst = @"
public class C
{
    public void M(Error[] errors)
    {
        _ = errors.ToDictionary(comparer: null, keySelector: e => e, elementSelector: e => 1);
    }
}";
        var fixedCompFirst = await AnalyzerTestHelper.ApplyCodeFixAsync<HashSetErrorEqualityAnalyzer, HashSetErrorEqualityCodeFix>(sourceNamedComparerFirst, "RESULT007");
        fixedCompFirst.Should().Contain("comparer: ErrorEqualityComparer.Strict");

        const string sourceKeyCompFirst = @"
using System.Collections.Immutable;
public class C
{
    public void M(Error[] errors)
    {
        _ = errors.ToImmutableDictionary(keyComparer: null, keySelector: e => e, elementSelector: e => 1);
    }
}";
        var fixedKeyCompFirst = await AnalyzerTestHelper.ApplyCodeFixAsync<HashSetErrorEqualityAnalyzer, HashSetErrorEqualityCodeFix>(sourceKeyCompFirst, "RESULT007");
        fixedKeyCompFirst.Should().Contain("keyComparer: ErrorEqualityComparer.Strict");

        const string sourceNonComparerNullLast = @"
public class C
{
    public void M(Error[] errors)
    {
        _ = errors.Union((IEnumerable<Error>)null!);
    }
}";
        var fixedUnionNull = await AnalyzerTestHelper.ApplyCodeFixAsync<HashSetErrorEqualityAnalyzer, HashSetErrorEqualityCodeFix>(sourceNonComparerNullLast, "RESULT007");
        fixedUnionNull.Should().Contain("errors.Union((IEnumerable<Error>)null!, ErrorEqualityComparer.Strict)");

        const string sourceImmutableZeroArgs = @"
using System.Collections.Immutable;
public class C
{
    public void M()
    {
        _ = ImmutableHashSet.Create<Error>();
    }
}";
        var fixedZeroArgs = await AnalyzerTestHelper.ApplyCodeFixAsync<HashSetErrorEqualityAnalyzer, HashSetErrorEqualityCodeFix>(sourceImmutableZeroArgs, "RESULT007");
        fixedZeroArgs.Should().Contain("ImmutableHashSet.Create<Error>(ErrorEqualityComparer.Strict)");

        const string sourceImmutableCreateRange = @"
using System.Collections.Immutable;
public class C
{
    public void M(Error[] errors)
    {
        _ = ImmutableHashSet.CreateRange(errors);
    }
}";
        var fixedRange = await AnalyzerTestHelper.ApplyCodeFixAsync<HashSetErrorEqualityAnalyzer, HashSetErrorEqualityCodeFix>(sourceImmutableCreateRange, "RESULT007");
        fixedRange.Should().Contain("ImmutableHashSet.CreateRange(ErrorEqualityComparer.Strict, errors)");
    }

    [Fact]
    public async Task DefaultResultReturnAnalyzerAndCodeFix_ArrowTernaryAndWhenFalseAndFailureAction_BehavesAsExpected()
    {
        const string sourceWhenFalse = @"
public class C
{
    public Result<int> M(bool cond) => cond ? Result.Success(1) : default;
}";
        var diags = (await RunAnalyzerAsync<DefaultResultReturnAnalyzer>(sourceWhenFalse))
            .Where(d => d.Id == "RESULT012")
            .ToList();
        var single = Assert.Single(diags);
        var spanText = single.Location.SourceTree!.GetText().ToString(single.Location.SourceSpan);
        spanText.Should().Be("default");

        // CodeFix on ArrowExpressionClause containing ternary `default` (exercises ArrowExpressionClause branch in CodeFix!)
        var actions = await AnalyzerTestHelper.GetCodeActionsAsync<DefaultResultReturnAnalyzer, DefaultResultReturnCodeFix>(sourceWhenFalse, "RESULT012");
        actions.Should().HaveCount(2);
        var fixedArrowTernary = await AnalyzerTestHelper.ApplyCodeFixAsync<DefaultResultReturnAnalyzer, DefaultResultReturnCodeFix>(sourceWhenFalse, "RESULT012");
        fixedArrowTernary.Should().Contain("=> cond ? Result.Success(1) : Result.Success(default(int)!);");

        // Non-generic Failure action must NOT emit `<T>` and must emit Error.Failure
        var failAction = Assert.Single(actions, a => a.EquivalenceKey == "ReturnResultFailure");
        var ops = await failAction.GetOperationsAsync(CancellationToken.None);
        var applyOp = Assert.Single(ops.OfType<ApplyChangesOperation>());
        var text = (await applyOp.ChangedSolution.Projects.Single().Documents.Single().GetTextAsync()).ToString();
        text.Should().Contain("Result.Failure<int>(Error.Failure(\"Error.Code\", \"Error description\"))");
    }

    [Fact]
    public async Task DefaultResultBooleanConditionAnalyzer_ExactVariableNamesTerminationAndTypeAliasField_BehavesAsExpected()
    {
        const string source = @"
using ResAlias = EricksonLopez.Result.Result;

public class C
{
    private ResAlias _aliasedNew = new ResAlias();
    private ResAlias _aliasedOk = ResAlias.Success();
    private Result _sameTreeDefault = default;
    private Result _sameTreeImplicitNew = new();

    public void CheckExactMessages(bool cond)
    {
        // Only then sets default without return -> MUST diagnose onlyThenDefault
        Result onlyThenDefault = Result.Success();
        if (cond) { onlyThenDefault = default; }
        if (onlyThenDefault) { }

        // Then sets default AND returns (no else!) -> fallthrough MUST NOT diagnose thenDefaultReturns
        Result thenDefaultReturns = Result.Success();
        if (cond) { thenDefaultReturns = default; return; }
        if (thenDefaultReturns) { }

        // Aliased new ResAlias(), same-tree default, same-tree new() -> MUST diagnose all 3 (NOT _aliasedOk)
        if (_aliasedNew) { }
        if (_sameTreeDefault) { }
        if (_sameTreeImplicitNew) { }
        if (_aliasedOk) { }
    }
}";
        var msgs = (await RunAnalyzerAsync<DefaultResultBooleanConditionAnalyzer>(source))
            .Where(d => d.Id == "RESULT014")
            .Select(d => d.GetMessage())
            .ToList();

        msgs.Should().Contain(m => m.Contains("'onlyThenDefault'"));
        msgs.Should().Contain(m => m.Contains("'_aliasedNew'"));
        msgs.Should().Contain(m => m.Contains("'_sameTreeDefault'"));
        msgs.Should().Contain(m => m.Contains("'_sameTreeImplicitNew'"));
        msgs.Should().NotContain(m => m.Contains("thenDefaultReturns"));
        msgs.Should().NotContain(m => m.Contains("_aliasedOk"));
        msgs.Should().HaveCount(4);
    }

    [Fact]
    public async Task ClosureCaptureAnalyzerAndCodeFix_NonTrackedOverloadsStaticFieldsInParamRangeVarAndNoStateCancellationLambda_BehavesAsExpected()
    {
        // Non-tracked extension methods in Generic and Maybe namespaces must NOT emit RESULT004
        const string nonTrackedSource = @"
namespace EricksonLopez.Result.Generic
{
    public static class GenericExt
    {
        public static void Custom(this Result<int, string> r, Action a) => a();
    }
}
namespace EricksonLopez.Result.Maybe
{
    public static class MaybeExt
    {
        public static void Custom(this Maybe<int> m, Action a) => a();
    }
}
public class C
{
    public void M(
        EricksonLopez.Result.Generic.Result<int, string> gR,
        EricksonLopez.Result.Maybe.Maybe<int> m)
    {
        int outer = 1;
        EricksonLopez.Result.Generic.GenericExt.Custom(gR, () => _ = outer);
        EricksonLopez.Result.Maybe.MaybeExt.Custom(m, () => _ = outer);
    }
}";
        var nonTrackedDiags = (await RunAnalyzerAsync<ClosureCaptureAnalyzer>(nonTrackedSource))
            .Where(d => d.Id == "RESULT004")
            .ToList();
        nonTrackedDiags.Should().BeEmpty();

        // Direct lambda on Result.ValidateAll<int>(int, params ReadOnlySpan<Func<int, Result>>) which has NO TState overload -> CodeFix MUST NOT offer actions
        const string noStateValidateAll = @"
public class C
{
    public Result M()
    {
        int outer = 5;
        return Result.ValidateAll(1, x => x + outer > 0 ? Result.Success() : Result.Failure(Error.Validation(""A"", ""B"")));
    }
}";
        (await AnalyzerTestHelper.GetCodeActionsAsync<ClosureCaptureAnalyzer, ClosureCaptureCodeFix>(noStateValidateAll, "RESULT004"))
            .Should().BeEmpty();

        // `in int ro` parameter capture -> RefKind != None -> CodeFix MUST offer 0 actions
        const string inParamSource = @"
public class C
{
    public Result<int> M(Result<int> r, in int ro) => r.Map(v => v + ro);
}";
        (await AnalyzerTestHelper.GetCodeActionsAsync<ClosureCaptureAnalyzer, ClosureCaptureCodeFix>(inParamSource, "RESULT004"))
            .Should().BeEmpty();

        // Query range variable capture -> CodeFix MUST offer 0 actions
        const string rangeVarSource = @"
public class C
{
    public void M(Result<int> r)
    {
        _ = (from q in new[] { 1 } select r.Map(v => v + q)).ToList();
    }
}";
        (await AnalyzerTestHelper.GetCodeActionsAsync<ClosureCaptureAnalyzer, ClosureCaptureCodeFix>(rangeVarSource, "RESULT004"))
            .Should().BeEmpty();

        // Static field `_s` alongside local `outer`: MUST NOT capture `this`!
        const string staticFieldSource = @"
public class C
{
    private static int _s = 10;
    public Result<int> M(Result<int> r)
    {
        int outer = 5;
        return r.Map(v => v + outer + _s);
    }
}";
        var fixedStaticField = await AnalyzerTestHelper.ApplyCodeFixAsync<ClosureCaptureAnalyzer, ClosureCaptureCodeFix>(staticFieldSource, "RESULT004");
        fixedStaticField.Should().Contain("r.Map(outer, static (state, v) => v + state + _s)");
        fixedStaticField.Should().NotContain("this");

        // Multi-lambda Match where BOTH lambdas capture `outer` + keyword tuple element `@class`
        const string multiLambdaMatch = @"
public class C
{
    public int M(Result<int> r)
    {
        int @class = 2;
        int outer = 3;
        return r.Match(v => v + @class, e => outer);
    }
}";
        var fixedMatch = await AnalyzerTestHelper.ApplyCodeFixAsync<ClosureCaptureAnalyzer, ClosureCaptureCodeFix>(multiLambdaMatch, "RESULT004");
        fixedMatch.Should().Contain("static (state, v) =>");
        fixedMatch.Should().Contain("static (state, e) =>");
        fixedMatch.Should().Contain("@class:");
    }

    [Fact]
    public async Task EndpointFilterErrorBuilderDiscardedAndLargeResultValue_KillsRemainingTargetedMutants()
    {
        // EndpointFilterOpenApiAnalyzer: receiver is RouteGroupBuilder while return type is object,
        // derived SubGroup : RouteGroupBuilder, and same-namespace wrong-type NotGroup
        const string epSource = @"
namespace Microsoft.AspNetCore.Routing
{
    public class RouteGroupBuilder { }
    public class SubGroup : RouteGroupBuilder { }
    public class NotGroup { }
}
namespace EricksonLopez.Result.AspNetCore
{
    public static class EndpointExt
    {
        public static object AddResultEndpointFilter(this Microsoft.AspNetCore.Routing.RouteGroupBuilder g) => g;
        public static T AddResultEndpointFilter<T>(this T b) => b;
    }
}
public class C
{
    public void Configure(
        Microsoft.AspNetCore.Routing.RouteGroupBuilder group,
        Microsoft.AspNetCore.Routing.SubGroup sub,
        Microsoft.AspNetCore.Routing.NotGroup notGroup)
    {
        EricksonLopez.Result.AspNetCore.EndpointExt.AddResultEndpointFilter(group);
        EricksonLopez.Result.AspNetCore.EndpointExt.AddResultEndpointFilter(sub);
        EricksonLopez.Result.AspNetCore.EndpointExt.AddResultEndpointFilter(notGroup);
    }
}";
        var epDiags = (await RunAnalyzerAsync<EndpointFilterOpenApiAnalyzer>(epSource))
            .Where(d => d.Id == "RESULT008")
            .ToList();
        Assert.Single(epDiags);

        // ErrorBuilderDiscardedReturnCodeFix: sibling block `{ int builder = 1; }` forces VariableDeclarator scan + foreach local
        const string builderSource = @"
public class C
{
    public void M(int[] items)
    {
        foreach (var builder2 in items)
        {
            Error.Create(""A"", ""B"").WithType(ErrorType.Validation);
            {
                int builder = 1;
                _ = builder;
            }
        }
    }
}";
        var fixedBuilder = await AnalyzerTestHelper.ApplyCodeFixAsync<ErrorBuilderDiscardedReturnAnalyzer, ErrorBuilderDiscardedReturnCodeFix>(builderSource, "RESULT003");
        fixedBuilder.Should().Contain("var builder3 = Error.Create(\"A\", \"B\").WithType(ErrorType.Validation);");

        // LargeResultValueAnalyzer: Big24 has size=24, align=8 -> afterErrorRef = AlignUp(8, 8) = 8, total = 32 bytes!
        const string big24Source = @"
public struct Big24 { public long A, B, C; }
public class C
{
    public Result<Big24> GetBig() => default!;
}";
        var lrDiags = (await RunAnalyzerAsync<LargeResultValueAnalyzer>(big24Source))
            .Where(d => d.Id == "RESULT001")
            .ToList();
        var lrSingle = Assert.Single(lrDiags);
        lrSingle.GetMessage().Should().Contain("32 bytes");
    }

    [Fact]
    public async Task AdditionalBranchKillingCoverage_ReturnStatementReassignedDefaultTupleCaptureCreateBuilderAndSafeException_BehavesAsExpected()
    {
        // DefaultResultReturnCodeFix: ReturnStatementSyntax (block body) for Result<int> and non-generic Result (kills L47x3, L77)
        const string returnStmtGeneric = @"
public class C
{
    public Result<int> M()
    {
        return default;
    }
}";
        var fixedReturnGeneric = await AnalyzerTestHelper.ApplyCodeFixAsync<DefaultResultReturnAnalyzer, DefaultResultReturnCodeFix>(returnStmtGeneric, "RESULT012");
        fixedReturnGeneric.Should().Contain("return Result.Success(default(int)!);");

        const string returnStmtNonGeneric = @"
public class C
{
    public Result M()
    {
        return default;
    }
}";
        var fixedReturnNonGeneric = await AnalyzerTestHelper.ApplyCodeFixAsync<DefaultResultReturnAnalyzer, DefaultResultReturnCodeFix>(returnStmtNonGeneric, "RESULT012");
        fixedReturnNonGeneric.Should().Contain("return Result.Success();");
        fixedReturnNonGeneric.Should().NotContain("Result.Success<");

        // DefaultResultBooleanConditionAnalyzer: reassigned default->Success (L97), new Result() (L365/L454), explicit (Result) cast (L406/420/422)
        const string drbcSource = @"
public class C
{
    public void M()
    {
        Result reassigned = default;
        reassigned = Result.Success();
        if (reassigned) { }

        Result objCreated = new Result();
        if (objCreated) { }

        if ((Result)default(Result)) { }

        Result? nullableOk = Result.Success();
        if ((Result)nullableOk) { }
    }
}";
        var drbcMsgs = (await RunAnalyzerAsync<DefaultResultBooleanConditionAnalyzer>(drbcSource))
            .Where(d => d.Id == "RESULT014")
            .Select(d => d.GetMessage())
            .ToList();
        drbcMsgs.Should().NotContain(m => m.Contains("reassigned"));
        drbcMsgs.Should().NotContain(m => m.Contains("nullableOk"));
        drbcMsgs.Should().Contain(m => m.Contains("'objCreated'"));
        drbcMsgs.Should().Contain(m => m.Contains("'(Result)default(Result)'"));
        drbcMsgs.Should().HaveCount(2);

        // HashSetErrorEqualityCodeFix: ImmutableHashSet.CreateBuilder<Error>() (kills L142x2)
        const string createBuilderSource = @"
using System.Collections.Immutable;
public class C
{
    public void M()
    {
        _ = ImmutableHashSet.CreateBuilder<Error>();
    }
}";
        var fixedBuilder = await AnalyzerTestHelper.ApplyCodeFixAsync<HashSetErrorEqualityAnalyzer, HashSetErrorEqualityCodeFix>(createBuilderSource, "RESULT007");
        fixedBuilder.Should().Contain("ImmutableHashSet.CreateBuilder<Error>(ErrorEqualityComparer.Strict)");

        // ClosureCaptureCodeFix: 2 captured locals -> ValueTuple state (kills L298)
        const string twoCapturesSource = @"
public class C
{
    public Result<int> M(Result<int> r)
    {
        int a = 1;
        int b = 2;
        return r.Map(v => v + a + b);
    }
}";
        var fixedTwoCaptures = await AnalyzerTestHelper.ApplyCodeFixAsync<ClosureCaptureAnalyzer, ClosureCaptureCodeFix>(twoCapturesSource, "RESULT004");
        fixedTwoCaptures.Should().Contain("(a, b)");
        fixedTwoCaptures.Should().Contain("state.a + state.b");

        // ResultExceptionBehaviorMessageAnalyzer: safe handler produces 0 RESULT010, GetBaseException().Message produces 1 RESULT010
        const string safeExSource = @"
public static class ResultMediatRExtensions
{
    public static void AddResultExceptionBehavior(object services, Func<Exception, string> errorFactory) { }
}
public class C
{
    public void Safe(object services) => ResultMediatRExtensions.AddResultExceptionBehavior(services, ex => ""Constant message"");
    public void BaseMsg(object services) => ResultMediatRExtensions.AddResultExceptionBehavior(services, ex => ex.GetBaseException().Message);
}";
        var exDiags = (await RunAnalyzerAsync<ResultExceptionBehaviorMessageAnalyzer>(safeExSource))
            .Where(d => d.Id == "RESULT010")
            .ToList();
        Assert.Single(exDiags);
    }

    [Fact]
    public async Task AdditionalBranchKillingPart2_WalkerCapturesMultiTreeAndEmptyStruct_BehavesAsExpected()
    {
        // 1. DefaultResultBooleanConditionAnalyzer: (paren), ((((Result)default))), (Result)((Result)default), Helper same-tree/other-tree, dynamic
        const string drbcTree1 = @"
public class Wrapper<T>
{
    public static implicit operator bool(Wrapper<T> w) => true;
}
public class Helper
{
    public int Value { get; set; }
    public static implicit operator Result(Helper h) => Result.Success();
}
public partial class PartialFields
{
    private Result _otherTreeDefault = default;
    private Result _otherTreeOk = Result.Success();
    private Result _otherTreeNewResult = new Result();
    private Result _otherTreeHelperWithInit = new Helper { Value = 1 };
}
public class SingleTreeFields
{
    private Result _sameTreeHelper = new Helper();

    public void CheckSameTree()
    {
        if (_sameTreeHelper) { }
    }
}
public class C
{
    public void M()
    {
        Result paren = default;
        if ((paren)) { }

        if ((Result)(((Result)default(Result)))) { }

        Wrapper<int> w = new();
        if (w) { }

        dynamic dyn = true;
        if (dyn) { }

        int[] arr = default!;
        _ = arr;
    }
}";
        const string drbcTree2 = @"
public partial class PartialFields
{
    public void CheckOtherTree()
    {
        if (_otherTreeDefault) { }
        if (_otherTreeOk) { }
        if (_otherTreeNewResult) { }
        if (_otherTreeHelperWithInit) { }
    }
}";
        var drbcMsgs = (await RunAnalyzerAsync<DefaultResultBooleanConditionAnalyzer>(drbcTree1, drbcTree2))
            .Where(d => d.Id == "RESULT014")
            .Select(d => d.GetMessage())
            .ToList();
        drbcMsgs.Should().Contain(m => m.Contains("'paren'"));
        drbcMsgs.Should().Contain(m => m.Contains("'(Result)(((Result)default(Result)))'"));
        drbcMsgs.Should().Contain(m => m.Contains("'_otherTreeDefault'"));
        drbcMsgs.Should().Contain(m => m.Contains("'_otherTreeNewResult'"));
        drbcMsgs.Should().NotContain(m => m.Contains("_otherTreeOk"));
        drbcMsgs.Should().NotContain(m => m.Contains("_otherTreeHelperWithInit"));
        drbcMsgs.Should().NotContain(m => m.Contains("_sameTreeHelper"));
        drbcMsgs.Should().HaveCount(4);

        // 2. ClosureCaptureAnalyzer: Generic/Maybe same method name on wrong type, MaybeExtensions Task<Maybe<T>>.Map, non-tracked Maybe.Ensure
        const string closureAnalyzerSrc = @"
namespace EricksonLopez.Result.Generic
{
    public static class GenericExt2
    {
        public static void Map(this Result<int, string> r, Action a) => a();
    }
}
namespace EricksonLopez.Result.Maybe
{
    public static class MaybeExt2
    {
        public static void Map(this Maybe<int> m, Action a) => a();
    }
}
public class C
{
    public async Task M(
        EricksonLopez.Result.Generic.Result<int, string> gR,
        EricksonLopez.Result.Maybe.Maybe<int> m)
    {
        int outer = 7;
        EricksonLopez.Result.Generic.GenericExt2.Map(gR, () => _ = outer);
        EricksonLopez.Result.Maybe.MaybeExt2.Map(m, () => _ = outer);
        _ = m.Ensure(x => x + outer > 0);
        _ = await EricksonLopez.Result.Maybe.MaybeExtensions.Map(Task.FromResult(m), x => x + outer);
    }
}";
        var closureDiags = (await RunAnalyzerAsync<ClosureCaptureAnalyzer>(closureAnalyzerSrc))
            .Where(d => d.Id == "RESULT004")
            .ToList();
        Assert.Single(closureDiags);

        // 3. ClosureCaptureCodeFix: GenericNameSyntax on this + other + static + outer, plus nested local named `state`
        const string genericThisAndOuterSrc = @"
public class OtherHelper
{
    public int Helper<T>(int x) => x;
}
public class C
{
    private readonly OtherHelper _other = new();
    private int Helper<T>(int x) => x;
    private static int StaticHelper<T>(int x) => x;

    public Result<int> M(Result<int> r, C otherC)
    {
        int outer = 5;
        return r.Map(v => Helper<int>(v) + _other.Helper<int>(v) + otherC.Helper<int>(v) + StaticHelper<int>(v) + outer);
    }
}";
        var fixedGenericThis = await AnalyzerTestHelper.ApplyCodeFixAsync<ClosureCaptureAnalyzer, ClosureCaptureCodeFix>(genericThisAndOuterSrc, "RESULT004");
        fixedGenericThis.Should().Contain("(otherC, outer, self: this)");
        fixedGenericThis.Should().Contain("state.self.Helper<int>(v)");
        fixedGenericThis.Should().Contain("state.self._other.Helper<int>(v)");
        fixedGenericThis.Should().Contain("state.otherC.Helper<int>(v)");
        fixedGenericThis.Should().Contain("StaticHelper<int>(v)");

        const string innerStateLocalSrc = @"
public class C
{
    public Result<int> M(Result<int> r)
    {
        int outer = 5;
        return r.Map(v => { int state = 1; return v + outer + state; });
    }
}";
        var fixedInnerState = await AnalyzerTestHelper.ApplyCodeFixAsync<ClosureCaptureAnalyzer, ClosureCaptureCodeFix>(innerStateLocalSrc, "RESULT004");
        fixedInnerState.Should().Contain("static (state2, v) =>");

        // 4. HashSetErrorEqualityCodeFix: nested HashSet inside outer List collection initializer + ImmutableHashSet.Create<Error>(item)
        const string nestedCreationSrc = @"
public class C
{
    public void M()
    {
        var list = new List<HashSet<Error>> { new HashSet<Error>() };
        _ = list;
    }
}";
        var fixedNested = await AnalyzerTestHelper.ApplyCodeFixAsync<HashSetErrorEqualityAnalyzer, HashSetErrorEqualityCodeFix>(nestedCreationSrc, "RESULT007");
        fixedNested.Should().Contain("new HashSet<Error>(ErrorEqualityComparer.Strict)");
        fixedNested.Should().NotContain("new List<HashSet<Error>>(ErrorEqualityComparer.Strict)");

        // 5. EndpointFilterOpenApiAnalyzer: cast to RouteGroupBuilder wrapping receiver of fluent Produces* call (hits IConversionOperation loop)
        const string epConvSrc = @"
namespace Microsoft.AspNetCore.Routing
{
    public class RouteGroupBuilder { }
    public class SubGroup : RouteGroupBuilder { }
}
namespace EricksonLopez.Result.AspNetCore
{
    public static class EndpointExt
    {
        public static Microsoft.AspNetCore.Routing.RouteGroupBuilder ProducesOk(this Microsoft.AspNetCore.Routing.RouteGroupBuilder g) => g;
        public static Microsoft.AspNetCore.Routing.RouteGroupBuilder AddResultEndpointFilter(this Microsoft.AspNetCore.Routing.RouteGroupBuilder g) => g;
        public static object WithTags(this object b, string tag) => b;
        public static object AddResultEndpointFilter(this object b) => b;
    }
}
public class C
{
    public void Configure(Microsoft.AspNetCore.Routing.SubGroup sub)
    {
        EricksonLopez.Result.AspNetCore.EndpointExt.AddResultEndpointFilter(
            EricksonLopez.Result.AspNetCore.EndpointExt.ProducesOk((Microsoft.AspNetCore.Routing.RouteGroupBuilder)sub));
        EricksonLopez.Result.AspNetCore.EndpointExt.AddResultEndpointFilter(
            EricksonLopez.Result.AspNetCore.EndpointExt.WithTags((object)""ep"", ""v1""));
    }
}";
        var epConvDiags = (await RunAnalyzerAsync<EndpointFilterOpenApiAnalyzer>(epConvSrc))
            .Where(d => d.Id == "RESULT008")
            .ToList();
        Assert.Single(epConvDiags);

        // 6. ResultExceptionBehaviorMessageAnalyzer: non-behavior ctor with errorFactory param (L68), interpolation {ex.Message} (L154), binary + ex.Message (L171), method-ref Instance (L194)
        const string exExtraSrc = @"
public static class ResultMediatRExtensions
{
    public static void AddResultExceptionBehavior(object services, Func<Exception, string> errorFactory) { }
}
public class CustomNonBehavior
{
    public CustomNonBehavior(Func<Exception, string> errorFactory) { }
}
public class CustomHolder
{
    public CustomHolder(string s) { }
    public string GetConstant() => ""ok"";
}
public class C
{
    public void M(object services)
    {
        _ = new CustomNonBehavior(ex => ex.Message);
        ResultMediatRExtensions.AddResultExceptionBehavior(services, ex => $""err: {ex.Message}"");
        ResultMediatRExtensions.AddResultExceptionBehavior(services, ex => ""err: "" + ex.Message);
        ResultMediatRExtensions.AddResultExceptionBehavior(services, ex =>
        {
            Func<string> f = new CustomHolder(ex.Message).GetConstant;
            return f();
        });
    }
}";
        var exExtraDiags = (await RunAnalyzerAsync<ResultExceptionBehaviorMessageAnalyzer>(exExtraSrc))
            .Where(d => d.Id == "RESULT010")
            .ToList();
        exExtraDiags.Should().HaveCount(3);

        // 7. LargeResultValueAnalyzer: EmptyStruct (1,1) * 25 fields -> 25 bytes (RESULT001 ONLY if EmptyStruct is (1,1), not (0,1))
        const string emptyStructBigSrc = @"
public struct EmptyStruct { }
public struct BigEmptyFields
{
    public EmptyStruct F01, F02, F03, F04, F05, F06, F07, F08, F09, F10;
    public EmptyStruct F11, F12, F13, F14, F15, F16, F17, F18, F19, F20;
    public EmptyStruct F21, F22, F23, F24, F25;
}
public class C
{
    public Result<BigEmptyFields> Get() => default!;
}";
        var emptyDiags = (await RunAnalyzerAsync<LargeResultValueAnalyzer>(emptyStructBigSrc))
            .Where(d => d.Id == "RESULT001")
            .ToList();
        var emptySingle = Assert.Single(emptyDiags);
        emptySingle.GetMessage().Should().Contain("40+ bytes");

        // 8. DefaultResultReturnAnalyzer: void return; (kills L48 NullReferenceException)
        const string voidReturnSrc = @"
public class C
{
    public void M() { return; }
}";
        (await RunAnalyzerAsync<DefaultResultReturnAnalyzer>(voidReturnSrc))
            .Where(d => d.Id == "RESULT012")
            .Should().BeEmpty();

        // 9. IncludeDescriptionSecurityAnalyzer: negated !env.IsDevelopment() with no else (kills L112)
        const string negatedDevSrc = @"
using EricksonLopez.Result.AspNetCore;
public interface IFakeEnv { bool IsDevelopment(); }
public class C
{
    public void Configure(ResultHttpOptions options, IFakeEnv env)
    {
        if (!env.IsDevelopment())
        {
            options.IncludeDescription = true;
        }
    }
}";
        var secDiags = (await RunAnalyzerAsync<IncludeDescriptionSecurityAnalyzer>(negatedDevSrc))
            .Where(d => d.Id == "RESULT009")
            .ToList();
        Assert.Single(secDiags);
    }
}
