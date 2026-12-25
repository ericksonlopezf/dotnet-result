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
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Xunit;

namespace EricksonLopez.Result.Analyzers.Tests;

public sealed class AnalyzersBranchKillingPart3Tests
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
                "using System;\nusing System.Collections.Generic;\nusing System.Collections.Immutable;\nusing System.Collections.Frozen;\nusing System.Linq;\nusing EricksonLopez.Result;\n" + s,
                CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.Latest)))
            .ToArray();

        var compilation = CSharpCompilation.Create(
            "AnalyzerPart3TestAsm",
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
    public async Task DefaultResultBooleanConditionAnalyzer_NestedLoopsInitializersAccessorsAndBranchMerges_KillsRemainingBranches()
    {
        const string source = @"
public class Holder
{
    private Result _ok = Result.Success();
    private Result _ctorChecked;

    public Holder(bool cond)
    {
        _ctorChecked = default;
        if (_ctorChecked) { }
    }

    public int Prop
    {
        get
        {
            Result r = default;
            if (r) { return 1; }
            return 0;
        }
        set
        {
            Result r = default;
            if (r) { _ = value; }
        }
    }

    public int InitProp
    {
        get => 0;
        init
        {
            Result r = default;
            if (r) { _ = value; }
        }
    }

    public void NestedAndEdgeFlows(bool cond)
    {
        // Variable initializer walking
        Result rInit = default;
        Result copy = (rInit ? Result.Success() : Result.Failure(Error.Validation(""A"", ""B"")));
        _ = copy;

        // While / do / for nested statements, conditions, initializers, incrementors, ternaries
        Result rWhile = default;
        while (cond && !(rWhile ? true : false))
        {
            if (rWhile) { break; }
            break;
        }

        Result rDo = default;
        do
        {
            if (rDo) { break; }
        } while (rDo ? false : false);

        Result rFor = default;
        int k = 0;
        for (k = (rFor ? 1 : 0); cond && (rFor ? true : false); k += (rFor ? 1 : 0))
        {
            if (rFor) { break; }
            break;
        }
        for (int i = (rFor ? 1 : 0); i < 0; i++)
        {
            if (rFor) { }
        }

        // Ternary WhenTrue and WhenFalse walking
        _ = cond ? (rFor ? 1 : 2) : (rFor ? 3 : 4);

        // If-else both assigning clears defaultLocals; thenTerminates without else clears defaultLocals
        Result rBothAssign = default;
        if (cond) { rBothAssign = Result.Success(); }
        else { rBothAssign = Result.Success(); }
        if (rBothAssign) { } // safe!

        Result rThenReturnsNoElse = default;
        if (cond) { return; }
        if (rThenReturnsNoElse) { } // Wait: fallthrough only runs when !cond, so rThenReturnsNoElse IS still default!

        // Wait: if cond assigns rSafe AND !cond returns (or vice versa):
        Result rAssignedAndReturn = default;
        if (cond) { return; }
        rAssignedAndReturn = Result.Success();
        if (rAssignedAndReturn) { } // safe

        // Cast / initializer / parenthesized / implicit new
        if ((Result)new()) { }
        if (new Result() { }) { }
        if ((_ok)) { }
    }
}";
        var diags = (await RunAnalyzerAsync<DefaultResultBooleanConditionAnalyzer>(source))
            .Where(d => d.Id == "RESULT014")
            .ToList();

        // Expected: ctor(1) + get(1) + set(1) + init(1) + copy(1) + while(2) + do(2) + for1(4) + for2(2) + ternary(2) + rThenReturnsNoElse(1) + (Result)new()(1) = 19 (new Result() { } triggers RESULT013, not RESULT014)
        diags.Should().HaveCount(19);
    }

    [Fact]
    public async Task DefaultResultBooleanConditionAnalyzer_FieldsOnlyPart1AndBranchMerges_KillsSyntacticFieldAndFlowMutants()
    {
        // Part1 contains ONLY field declarations (no methods/ctors/accessors), forcing Part2's SemanticModel
        // to invoke IsSyntacticDefaultOrParameterlessCreation across tree boundaries!
        const string fieldsOnlyPart1 = @"
public partial class CrossTreeFieldsOnly
{
    private Result _fDefaultLit = default;
    private Result _fDefaultType = default(Result);
    private Result _fNewCtor = new Result();
    private Result _fImplicitNew = new();
    private Result _fNewWithInit = new Result() { };
    private Result _fUninit;
}";
        const string methodsPart2 = @"
public partial class CrossTreeFieldsOnly
{
    public void CheckFields()
    {
        if (_fDefaultLit) { }
        if (_fDefaultType) { }
        if (_fNewCtor) { }
        if (_fImplicitNew) { }
        if (_fNewWithInit) { }
        if (_fUninit) { }
    }
}";
        var partialDiags = (await RunAnalyzerAsync<DefaultResultBooleanConditionAnalyzer>(fieldsOnlyPart1, methodsPart2))
            .Where(d => d.Id == "RESULT014")
            .ToList();
        // _fNewWithInit has an object initializer so it is NOT treated as default/parameterless -> 5 diagnostics
        partialDiags.Should().HaveCount(5);

        // Flow merge tests: L97 (Remove on simple assign), L128 (ifStmt.Condition walk), L144 (UnionWith elseLocals),
        // L147 (!thenTerminates), L149 (UnionWith thenLocals), L188 (ternary.Condition walk)
        const string flowSource = @"
public class FlowChecks
{
    public void M_SimpleReassignClearsDefault()
    {
        Result r = default;
        r = Result.Success();
        if (r) { }
    }

    public void M_BranchMergesAndConditionWalks(bool cond)
    {
        // Only else sets default -> L144 UnionWith(elseLocals)
        Result onlyElseDefault = Result.Success();
        if (cond) { }
        else { onlyElseDefault = default; }
        if (onlyElseDefault) { } // 1

        // Only then sets default without return -> L149 UnionWith(thenLocals)
        Result onlyThenDefault = Result.Success();
        if (cond) { onlyThenDefault = default; }
        if (onlyThenDefault) { } // 2

        // Then sets default AND returns (no else!) -> L147 !thenTerminates -> safe (0)
        Result thenDefaultReturns = Result.Success();
        if (cond) { thenDefaultReturns = default; return; }
        if (thenDefaultReturns) { } // safe!

        // L128 & L188: ternary inside statement & inside if condition
        Result rCond = default;
        _ = (rCond ? 1 : 2) == 1 ? 10 : 20; // 3 (ternary.Condition walked)
        if ((rCond ? true : false)) { } // 4 (ifStmt.Condition walked into ternary)
    }
}";
        var flowDiags = (await RunAnalyzerAsync<DefaultResultBooleanConditionAnalyzer>(flowSource))
            .Where(d => d.Id == "RESULT014")
            .ToList();
        flowDiags.Should().HaveCount(4);
    }

    [Fact]
    public async Task DefaultResultBooleanConditionAnalyzer_PartialTreeWithSafeInitializer_RespectsSemanticCheckAcrossTrees()
    {
        const string part1 = @"
public partial class PartialWithInit
{
    private static Result MakeOk() => Result.Success();
    private Result _safeInPart1 = MakeOk();
    private Result _badInPart1 = new global::EricksonLopez.Result.Result();
}";
        const string part2 = @"
public partial class PartialWithInit
{
    public void Check()
    {
        if (_safeInPart1) { }
        if (_badInPart1) { }
    }
}";
        var diags = (await RunAnalyzerAsync<DefaultResultBooleanConditionAnalyzer>(part1, part2))
            .Where(d => d.Id == "RESULT014")
            .ToList();

        Assert.Single(diags);
    }

    [Fact]
    public async Task BoolOperatorUsageAnalyzer_ImplicitCreationAndInitializerAndCast_BehavesAsExpected()
    {
        const string source = @"
public class C
{
    public void M()
    {
        // Implicit creation inside cast -> deferred to RESULT014 (0 RESULT013)
        if ((Result)new()) { }
        // Object initializer -> NOT direct default -> emits RESULT013
        if (new Result() { }) { }
    }
}";
        var diags = (await RunAnalyzerAsync<BoolOperatorUsageAnalyzer>(source))
            .Where(d => d.Id == "RESULT013")
            .ToList();

        Assert.Single(diags);
    }

    [Fact]
    public async Task DefaultResultReturnAnalyzer_ExactLocationsSwitchArmsAndWrongNamespace_BehavesAsExpected()
    {
        const string source = @"
namespace Other
{
    public struct Result<A, B> { }
}
namespace EricksonLopez.Result.Generic
{
    public struct Pair<A, B> { }
}
public class C
{
    public Result<int> TopReturn() { return default; }
    public Result<int> TernaryReturn(bool b) { return b ? default : Result.Success(1); }
    public Result<int> SwitchReturn(bool b)
    {
        return b switch
        {
            true => default,
            false => Result.Success(1)
        };
    }
    public Other.Result<int, string> WrongNs() => default;
    public EricksonLopez.Result.Generic.Pair<int, int> WrongType() => default;
}";
        var diags = (await RunAnalyzerAsync<DefaultResultReturnAnalyzer>(source))
            .Where(d => d.Id == "RESULT012")
            .OrderBy(d => d.Location.SourceSpan.Start)
            .ToList();

        diags.Should().HaveCount(3);
        // TopReturn: diagnostic at 'return default;' (NOT 'default' alone)
        var topText = diags[0].Location.SourceTree!.GetText().ToString(diags[0].Location.SourceSpan);
        topText.Should().Be("return default;");
        // TernaryReturn: diagnostic on 'default' (after '? '), NOT on 'return'
        var ternarySpanText = diags[1].Location.SourceTree!.GetText().ToString(diags[1].Location.SourceSpan);
        ternarySpanText.Should().Be("default");
        // SwitchReturn: diagnostic on 'default' inside switch arm
        var switchSpanText = diags[2].Location.SourceTree!.GetText().ToString(diags[2].Location.SourceSpan);
        switchSpanText.Should().Be("default");
    }

    [Fact]
    public async Task DefaultResultReturnCodeFix_NonGenericFailureTitleAndSwitchExpression_BehavesAsExpected()
    {
        const string sourceVoid = @"
public class C
{
    public Result M() => default;
}";
        var actionsVoid = await AnalyzerTestHelper.GetCodeActionsAsync<DefaultResultReturnAnalyzer, DefaultResultReturnCodeFix>(sourceVoid, "RESULT012");
        actionsVoid.Select(a => a.Title).Should().ContainInOrder("Return Result.Success()", "Return Result.Failure(...)");

        const string sourceSwitch = @"
public class C
{
    public Result<int> M(bool b)
    {
        return b switch
        {
            true => default,
            false => Result.Success(1)
        };
    }
}";
        var fixedSwitch = await AnalyzerTestHelper.ApplyCodeFixAsync<DefaultResultReturnAnalyzer, DefaultResultReturnCodeFix>(sourceSwitch, "RESULT012");
        fixedSwitch.Should().Contain("true => Result.Success(default(int)!)");
    }

    [Fact]
    public async Task ClosureCaptureCodeFix_AlreadyStateOverload_NoStateOverload_StateNameCollision_And_GrandBase_BehavesAsExpected()
    {
        // Already calling TState overload -> must offer NO code actions
        const string sourceAlreadyStateInstance = @"
public class C
{
    public Result<int> M(Result<int> r, int outer1, int outer2)
        => r.Map(outer1, (s, v) => s + v + outer2);
}";
        (await AnalyzerTestHelper.GetCodeActionsAsync<ClosureCaptureAnalyzer, ClosureCaptureCodeFix>(sourceAlreadyStateInstance, "RESULT004"))
            .Should().BeEmpty();

        const string sourceAlreadyStateStatic = @"
public class C
{
    public Result<int> M(Result<int> r, int outer1, int outer2)
        => ResultSyncExtensions.Map(r, outer1, (s, v) => s + v + outer2);
}";
        (await AnalyzerTestHelper.GetCodeActionsAsync<ClosureCaptureAnalyzer, ClosureCaptureCodeFix>(sourceAlreadyStateStatic, "RESULT004"))
            .Should().BeEmpty();

        // ValidateAll has no TState overload -> must offer NO code actions
        const string sourceNoStateOverload = @"
public class C
{
    public Result M(int outer)
        => Result.ValidateAll(1, new Func<int, Result>[] { x => x + outer > 0 ? Result.Success() : Result.Failure(Error.Validation(""A"", ""B"")) });
}";
        (await AnalyzerTestHelper.GetCodeActionsAsync<ClosureCaptureAnalyzer, ClosureCaptureCodeFix>(sourceNoStateOverload, "RESULT004"))
            .Should().BeEmpty();

        // Local named 'state' -> ChooseUniqueIdentifier must rename lambda parameter to 'state2'
        const string sourceStateCollision = @"
public class C
{
    public Result<int> M(Result<int> r)
    {
        int state = 5;
        return r.Map(v => v + state);
    }
}";
        var fixedStateCollision = await AnalyzerTestHelper.ApplyCodeFixAsync<ClosureCaptureAnalyzer, ClosureCaptureCodeFix>(sourceStateCollision, "RESULT004");
        fixedStateCollision.Should().Contain("r.Map(state, static (state2, v) => v + state2)");

        // GrandBase inherited member -> loops cur.BaseType twice
        const string sourceGrandBase = @"
public class GrandBase
{
    protected int Compute(int x) => x + 1;
}
public class MidBase : GrandBase { }
public class Leaf : MidBase
{
    public Result<int> M(Result<int> r) => r.Map(v => Compute(v));
}";
        var fixedGrandBase = await AnalyzerTestHelper.ApplyCodeFixAsync<ClosureCaptureAnalyzer, ClosureCaptureCodeFix>(sourceGrandBase, "RESULT004");
        fixedGrandBase.Should().Contain("r.Map(this, static (self, v) => self.Compute(v))");

        // Explicitly-typed parenthesized lambda -> BuildTypeSyntax emits explicit state type
        const string sourceExplicitTypedLambda = @"
public class C
{
    public Result<int> M(Result<int> r)
    {
        int outer = 7;
        return r.Map((int v) => v + outer);
    }
}";
        var fixedExplicit = await AnalyzerTestHelper.ApplyCodeFixAsync<ClosureCaptureAnalyzer, ClosureCaptureCodeFix>(sourceExplicitTypedLambda, "RESULT004");
        fixedExplicit.Should().Contain("r.Map(outer, static (int state, int v) => v + state)");

        // Keyword variable name (@class) -> EscapeIdentifier & TupleElementName mismatch branch
        const string sourceKeywordCapture = @"
public class C
{
    public Result<int> M(Result<int> r)
    {
        int @class = 2;
        int k = 3;
        return r.Map(v => v + @class + k);
    }
}";
        var fixedKeyword = await AnalyzerTestHelper.ApplyCodeFixAsync<ClosureCaptureAnalyzer, ClosureCaptureCodeFix>(sourceKeywordCapture, "RESULT004");
        fixedKeyword.Should().Contain("static (state, v) => v + state.");
    }

    [Fact]
    public async Task HashSetErrorEqualityAnalyzerAndCodeFix_ImmutableCreateArgsNamedComparerAndCustomTypes_BehavesAsExpected()
    {
        // Custom namespace immutable class should NOT trigger RESULT007; pairs.Zip (2 type args) should NOT trigger RESULT007
        const string sourceNegativeAndExactMsg = @"
namespace MyFakeImmutable
{
    public static class ImmutableHashSet
    {
        public static object Create<T>() => new object();
    }
}
public class C
{
    public void M(Error[] errors, int[] nums)
    {
        _ = MyFakeImmutable.ImmutableHashSet.Create<Error>();
        _ = errors.Zip(nums, (e, n) => e.Code).ToList();
        _ = ImmutableHashSet.Create<Error>();
    }
}";
        var diags = (await RunAnalyzerAsync<HashSetErrorEqualityAnalyzer>(sourceNegativeAndExactMsg))
            .Where(d => d.Id == "RESULT007")
            .ToList();
        var single = Assert.Single(diags);
        single.GetMessage().Should().Contain("'ImmutableHashSet.Create<Error>'");

        // CodeFix for ImmutableHashSet.Create with multiple elements (inserts Strict at index 0),
        // ImmutableHashSet.CreateRange, ImmutableHashSet.CreateBuilder, named comparer: null, and Dictionary(src, null)
        const string sourceCreateWithArgs = @"
using System.Collections.Immutable;
public class C
{
    public void M(Error e1, Error e2)
    {
        _ = ImmutableHashSet.Create(e1, e2);
    }
}";
        var fixedCreateArgs = await AnalyzerTestHelper.ApplyCodeFixAsync<HashSetErrorEqualityAnalyzer, HashSetErrorEqualityCodeFix>(sourceCreateWithArgs, "RESULT007");
        fixedCreateArgs.Should().Contain("ImmutableHashSet.Create(ErrorEqualityComparer.Strict, e1, e2)");

        const string sourceCreateBuilder = @"
using System.Collections.Immutable;
public class C
{
    public void M()
    {
        _ = ImmutableHashSet.CreateBuilder<Error>();
    }
}";
        var fixedCreateBuilder = await AnalyzerTestHelper.ApplyCodeFixAsync<HashSetErrorEqualityAnalyzer, HashSetErrorEqualityCodeFix>(sourceCreateBuilder, "RESULT007");
        fixedCreateBuilder.Should().Contain("ImmutableHashSet.CreateBuilder<Error>(ErrorEqualityComparer.Strict)");

        const string sourceNamedNullComparer = @"
public class C
{
    public void M(Error[] errors)
    {
        _ = errors.ToDictionary(e => e, e => 1, comparer: null);
    }
}";
        var fixedNamedNull = await AnalyzerTestHelper.ApplyCodeFixAsync<HashSetErrorEqualityAnalyzer, HashSetErrorEqualityCodeFix>(sourceNamedNullComparer, "RESULT007");
        fixedNamedNull.Should().Contain("ErrorEqualityComparer.Strict");

        const string sourceKeyComparerNamedNull = @"
using System.Collections.Immutable;
public class C
{
    public void M(Error[] errors)
    {
        _ = errors.ToImmutableDictionary(e => e, e => 1, keyComparer: null);
    }
}";
        var fixedKeyComp = await AnalyzerTestHelper.ApplyCodeFixAsync<HashSetErrorEqualityAnalyzer, HashSetErrorEqualityCodeFix>(sourceKeyComparerNamedNull, "RESULT007");
        fixedKeyComp.Should().Contain("ErrorEqualityComparer.Strict");

        const string sourceHashSetNamedNull = @"
public class C
{
    public void M()
    {
        _ = new HashSet<Error>(comparer: null);
    }
}";
        var fixedHashSetNamedNull = await AnalyzerTestHelper.ApplyCodeFixAsync<HashSetErrorEqualityAnalyzer, HashSetErrorEqualityCodeFix>(sourceHashSetNamedNull, "RESULT007");
        fixedHashSetNamedNull.Should().Contain("new HashSet<Error>(comparer: ErrorEqualityComparer.Strict)");
    }

    [Fact]
    public async Task ResultExceptionBehaviorMessageAnalyzer_ExplicitNamedArgsToStringInterpolationAndMethodGroup_BehavesAsExpected()
    {
        const string source = @"
public class ExBox
{
    public static ExBox operator +(ExBox a, Exception e) => a;
}
public class ResultExceptionBehavior<TReq, TRes>
{
    public ResultExceptionBehavior(Func<Exception, string> errorFactory) { }
}
public static class ResultMediatRExtensions
{
    public static void AddResultExceptionBehavior(object services, Func<Exception, string> errorFactory, Func<Exception, string>? otherCallback = null) { }
}
public class C
{
    private static string LeakyHelper(Exception ex) => ex.Message;

    public void M(object services, ExBox box)
    {
        // Named non-errorFactory parameter must NOT emit RESULT010
        ResultMediatRExtensions.AddResultExceptionBehavior(services, _ => ""ok"", otherCallback: ex => ex.Message);

        // Safe arithmetic + non-string operator + inside errorFactory must NOT emit RESULT010
        ResultMediatRExtensions.AddResultExceptionBehavior(services, ex =>
        {
            int n = 1 + 2;
            _ = box + ex;
            return n.ToString();
        });

        // Object.ToString called on Exception (Instance is Exception, ContainingType is object) -> emits RESULT010
        _ = new ResultExceptionBehavior<int, int>(ex => ex.ToString());

        // Interpolation with ex directly -> emits RESULT010
        ResultMediatRExtensions.AddResultExceptionBehavior(services, errorFactory: ex => $""Err: {ex}"");

        // Nested method group reference inside errorFactory -> walks LeakyHelper via VisitMethodReference -> emits RESULT010
        ResultMediatRExtensions.AddResultExceptionBehavior(services, ex =>
        {
            Func<Exception, string> f = LeakyHelper;
            return f(ex);
        });
    }
}";
        var diags = (await RunAnalyzerAsync<ResultExceptionBehaviorMessageAnalyzer>(source))
            .Where(d => d.Id == "RESULT010")
            .ToList();

        diags.Should().HaveCount(3);
    }

    [Fact]
    public async Task EndpointFilterAndIncludeDescription_FalseBranchAndRightOrAndFakeRouteGroupBuilder_BehavesAsExpected()
    {
        const string epSource = @"
namespace MyFakeApp
{
    public class RouteGroupBuilder { }
}
namespace EricksonLopez.Result.AspNetCore
{
    public static class EndpointExt
    {
        public static T AddResultEndpointFilter<T>(this T b) => b;
    }
}
public class C
{
    public void Configure(MyFakeApp.RouteGroupBuilder fakeGroup)
    {
        EricksonLopez.Result.AspNetCore.EndpointExt.AddResultEndpointFilter(fakeGroup);
    }
}";
        var epDiags = (await RunAnalyzerAsync<EndpointFilterOpenApiAnalyzer>(epSource))
            .Where(d => d.Id == "RESULT008")
            .ToList();
        Assert.Single(epDiags);

        const string incSource = @"
namespace Microsoft.Extensions.Hosting
{
    public interface IHostEnvironment { }
    public static class HostEnvironmentExtensions
    {
        public static bool IsDevelopment(this IHostEnvironment env) => false;
    }
}
public class C
{
    public void M(EricksonLopez.Result.AspNetCore.ResultHttpOptions options, Microsoft.Extensions.Hosting.IHostEnvironment env, bool other)
    {
        // In false branch of IsDevelopment() -> MUST warn RESULT009!
        if (Microsoft.Extensions.Hosting.HostEnvironmentExtensions.IsDevelopment(env)) { }
        else { options.IncludeDescription = true; }

        // Put !IsDevelopment() on RIGHT side of ConditionalOr so LeftOperand evaluates false and RightOperand runs!
        if (other || !Microsoft.Extensions.Hosting.HostEnvironmentExtensions.IsDevelopment(env)) { }
        else { options.IncludeDescription = true; }
    }
}";
        var incDiags = (await RunAnalyzerAsync<IncludeDescriptionSecurityAnalyzer>(incSource))
            .Where(d => d.Id == "RESULT009")
            .ToList();
        Assert.Single(incDiags);
    }
}
