// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Xunit;

namespace EricksonLopez.Result.Analyzers.Tests;

public sealed class AnalyzersAndCodeFixesBranchCoverageTests
{
    [Fact]
    public void AllCodeFixProviders_ExposeExpectedFixableIdsAndBatchFixer()
    {
        CodeFixProvider[] providers =
        [
            new ClosureCaptureCodeFix(),
            new DefaultResultReturnCodeFix(),
            new HashSetErrorEqualityCodeFix(),
            new BoolOperatorUsageCodeFix(),
            new ErrorBuilderDiscardedReturnCodeFix()
        ];

        foreach (var provider in providers)
        {
            Assert.NotEmpty(provider.FixableDiagnosticIds);
            Assert.Same(WellKnownFixAllProviders.BatchFixer, provider.GetFixAllProvider());
        }
    }

    [Fact]
    public async Task ClosureCaptureCodeFix_HandlesMultiCaptures_This_Keywords_ExplicitTypes_NamedArgs_And_StaticExtensions()
    {
        // 1. Multi-capture with `this`, generic instance call, C# keyword `@event`, object initializer, and name collision (`state`, `state2`)
        const string multiSource = @"
public class Box { public int Value { get; set; } }
public class BaseSvc { protected virtual int BaseVal => 1; }
public class Svc : BaseSvc
{
    private readonly int _factor = 3;
    private T Identity<T>(T v) => v;

    public Result<int> Run(Result<int> r, int @event)
    {
        int state = 10;
        int state2 = 20;
        _ = state + state2;
        return r.Map((int x) => Identity<int>(x) * _factor + this.GetHashCode() + @event + new Box { Value = 2 }.Value);
    }
}";
        var fixedMulti = await AnalyzerTestHelper.ApplyCodeFixAsync<ClosureCaptureAnalyzer, ClosureCaptureCodeFix>(multiSource, "RESULT004");
        Assert.Contains("state3", fixedMulti, StringComparison.Ordinal);
        Assert.Contains("self:", fixedMulti, StringComparison.Ordinal);
        Assert.Contains("@event", fixedMulti, StringComparison.Ordinal);

        // 2. Named argument (`mapper:`) and ordinary static extension invocation (`ResultExtensions.Map(task, ...)`)
        const string namedSource = @"
public class NamedTest
{
    public Result<int> Named(Result<int> r, int factor)
        => r.Map(mapper: x => x * factor);
}";
        var fixedNamed = await AnalyzerTestHelper.ApplyCodeFixAsync<ClosureCaptureAnalyzer, ClosureCaptureCodeFix>(namedSource, "RESULT004");
        Assert.Contains("state: factor", fixedNamed, StringComparison.Ordinal);

        const string extSource = @"
public class StaticExtTest
{
    public Task<Result<int>> StaticExt(Task<Result<int>> task, int factor)
        => ResultExtensions.Map(task, x => x + factor);
}";
        var fixedBoth = await AnalyzerTestHelper.ApplyCodeFixAsync<ClosureCaptureAnalyzer, ClosureCaptureCodeFix>(extSource, "RESULT004");
        Assert.Contains("ResultExtensions.Map(task, factor, static", fixedBoth, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("return r.Map(delegate(int x) { return x + a; });")]
    [InlineData("return r.Map(x => base.BaseVal + x + a);")]
    [InlineData("int LocalFn(int z) => z + a; return r.Map(x => LocalFn(x));")]
    [InlineData("return r.Map(x => x + refParam);")]
    [InlineData("int c1=1,c2=2,c3=3,c4=4,c5=5,c6=6,c7=7,c8=8; return r.Map(x => x+c1+c2+c3+c4+c5+c6+c7+c8);")]
    public async Task ClosureCaptureCodeFix_SkipsUnsafePatternsCleanly(string body)
    {
        string source = $@"
public class BaseC {{ protected int BaseVal => 5; }}
public class DerivedC : BaseC
{{
    public Result<int> M(Result<int> r, int a, ref int refParam)
    {{
        {body}
    }}
}}";
        var actions = await AnalyzerTestHelper.GetCodeActionsAsync<ClosureCaptureAnalyzer, ClosureCaptureCodeFix>(source, "RESULT004");
        Assert.Empty(actions);
    }

    [Fact]
    public async Task DefaultResultReturnCodeFix_CoversFullyQualifiedFallback_And_GenericTwoParamResult()
    {
        // Trick EnsureUsings via comment containing "using EricksonLopez.Result;" while testing alias + static using
        const string noUsingSource = @"
// Note: intentionally testing without active using EricksonLopez.Result;
using static System.Math;
using SysAlias = System.String;

public class NoUsingClass
{
    public global::EricksonLopez.Result.Result GetNonGeneric() => default;
}";
        var fixedNoUsing = await AnalyzerTestHelper.ApplyCodeFixAsync<DefaultResultReturnAnalyzer, DefaultResultReturnCodeFix>(noUsingSource, "RESULT012");
        Assert.Contains("global::EricksonLopez.Result.Result.Success()", fixedNoUsing, StringComparison.Ordinal);

        // Two-param Generic Result<int, string> offers Success(default(int)!)
        const string twoParamValueSource = @"
public class GenericTwoParam
{
    public global::EricksonLopez.Result.Generic.Result<int, string> GetVal() => default;
}";
        var fixedTwoParam = await AnalyzerTestHelper.ApplyCodeFixAsync<DefaultResultReturnAnalyzer, DefaultResultReturnCodeFix>(twoParamValueSource, "RESULT012");
        Assert.Contains("Success(default(int)!)", fixedTwoParam, StringComparison.Ordinal);

        // Two-param Generic Result<string, string> (reference TValue) offers no unsafe default(string)! action
        const string twoParamRefSource = @"
public class GenericTwoParamRef
{
    public global::EricksonLopez.Result.Generic.Result<string, string> GetRef() => default;
}";
        var refActions = await AnalyzerTestHelper.GetCodeActionsAsync<DefaultResultReturnAnalyzer, DefaultResultReturnCodeFix>(twoParamRefSource, "RESULT012");
        Assert.Empty(refActions);
    }

    [Fact]
    public async Task DefaultResultBooleanConditionAnalyzer_CoversLoops_PrefixNot_TerminatingBranches_And_PartialPrivateFields()
    {
        const string tree1 = @"
using EricksonLopez.Result;

public partial class FlowSample
{
    private Result _neverInit;
    private Result _defaultInit = new();
    private Result _assignedInOtherPart;
    private Result _outInOtherPart;

    public FlowSample()
    {
        Result localUninit = new Result();
        if (!localUninit) { }
    }

    public bool Prop
    {
        get
        {
            for (Result r = default; r; r = Result.Success()) { }
            Result r2;
            for (r2 = default; r2; r2 = Result.Success()) { }
            if (_neverInit) { }
            if (_defaultInit) { }
            if (_assignedInOtherPart) { }
            if (_outInOtherPart) { }
            return true;
        }
    }

    public void GuardBranches(bool cond)
    {
        Result a = default;
        if (cond) { a = Result.Success(); } else { return; }
        if (a) { }

        Result b = default;
        if (cond) { throw new System.InvalidOperationException(); } else { b = Result.Success(); }
        if (b) { }

        Result c = default;
        bool t = ((Result)default(Result<int>)) ? true : false;
        _ = c;
    }
}";
        const string tree2 = @"
using EricksonLopez.Result;

public partial class FlowSample
{
    private static void FillOut(out Result target) => target = Result.Success();

    public void InitializeOtherPart()
    {
        this._assignedInOtherPart = Result.Success();
        FillOut(out _outInOtherPart);
    }
}";

        var parseOpts = new CSharpParseOptions(LanguageVersion.Preview);
        var compilation = CSharpCompilation.Create(
            "PartialTestAsm",
            [CSharpSyntaxTree.ParseText(tree1, parseOpts), CSharpSyntaxTree.ParseText(tree2, parseOpts)],
            [
                MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
                MetadataReference.CreateFromFile(typeof(Result).Assembly.Location)
            ],
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        var withAnalyzers = compilation.WithAnalyzers(ImmutableArray.Create<Microsoft.CodeAnalysis.Diagnostics.DiagnosticAnalyzer>(
            new DefaultResultBooleanConditionAnalyzer(),
            new BoolOperatorUsageAnalyzer()));
        var diags = await withAnalyzers.GetAnalyzerDiagnosticsAsync();

        var r14 = diags.Where(d => d.Id == "RESULT014").ToList();
        Assert.Contains(r14, d => d.GetMessage().Contains("_neverInit", StringComparison.Ordinal));
        Assert.Contains(r14, d => d.GetMessage().Contains("_defaultInit", StringComparison.Ordinal));
        Assert.DoesNotContain(r14, d => d.GetMessage().Contains("_assignedInOtherPart", StringComparison.Ordinal));
        Assert.DoesNotContain(r14, d => d.GetMessage().Contains("_outInOtherPart", StringComparison.Ordinal));
        Assert.DoesNotContain(r14, d => d.GetMessage().Contains("'a'", StringComparison.Ordinal));
        Assert.DoesNotContain(r14, d => d.GetMessage().Contains("'b'", StringComparison.Ordinal));
    }

    [Fact]
    public async Task HashSetErrorEqualityAnalyzerAndCodeFix_CoverNamedArgs_NullCasts_ImmutableCreate_And_DefaultAction()
    {
        // 1. Named argument `capacity: 8` without active `using EricksonLopez.Result;`
        const string namedCapacitySource = @"
// comment: using EricksonLopez.Result;
using System.Collections.Generic;

public class SetNamed
{
    public HashSet<global::EricksonLopez.Result.Error> Create()
        => new HashSet<global::EricksonLopez.Result.Error>(capacity: 8);
}";
        var actions = await AnalyzerTestHelper.GetCodeActionsAsync<HashSetErrorEqualityAnalyzer, HashSetErrorEqualityCodeFix>(namedCapacitySource, "RESULT007");
        Assert.Equal(2, actions.Length);

        var fixedNamed = await AnalyzerTestHelper.ApplyCodeFixAsync<HashSetErrorEqualityAnalyzer, HashSetErrorEqualityCodeFix>(namedCapacitySource, "RESULT007");
        Assert.Contains("comparer: global::EricksonLopez.Result.ErrorEqualityComparer.Strict", fixedNamed, StringComparison.Ordinal);

        // 2. Explicit parenthesized/cast null comparer replacement
        const string castNullSource = @"
public class SetCastNull
{
    public HashSet<Error> Create()
        => new HashSet<Error>(((IEqualityComparer<Error>?)null));
}";
        var fixedCastNull = await AnalyzerTestHelper.ApplyCodeFixAsync<HashSetErrorEqualityAnalyzer, HashSetErrorEqualityCodeFix>(castNullSource, "RESULT007");
        Assert.Contains("ErrorEqualityComparer.Strict", fixedCastNull, StringComparison.Ordinal);

        // 3. ImmutableHashSet.Create<Error>(e1, e2) inserts comparer at index 0
        const string immutableSource = @"
using System.Collections.Immutable;

public class ImmSetTest
{
    public ImmutableHashSet<Error> Create(Error e1, Error e2)
        => ImmutableHashSet.Create<Error>(e1, e2);
}";
        var fixedImm = await AnalyzerTestHelper.ApplyCodeFixAsync<HashSetErrorEqualityAnalyzer, HashSetErrorEqualityCodeFix>(immutableSource, "RESULT007");
        Assert.Contains("ImmutableHashSet.Create<Error>(ErrorEqualityComparer.Strict, e1, e2)", fixedImm, StringComparison.Ordinal);
    }

    [Fact]
    public async Task IncludeDescriptionSecurityAnalyzer_CoversElseBranches_And_CompoundEnvironmentGuards()
    {
        const string source = @"
public class FakeEnv
{
    public bool IsDevelopment() => true;
    public bool IsEnvironment(string name) => name == ""Development"";
}

public class EnvGuardCases
{
    public void SafeGuards(ResultHttpOptions opts, FakeEnv env, bool flag)
    {
        if (flag && env.IsEnvironment(""Development""))
        {
            opts.IncludeDescription = true;
        }

        if (!env.IsDevelopment() || !flag)
        {
            opts.IncludeDescription = false;
        }
        else
        {
            opts.IncludeDescription = true;
        }
    }

    public void UnsafeProductionGuard(ResultHttpOptions opts, FakeEnv env)
    {
        if (env.IsEnvironment(""Production""))
        {
            opts.IncludeDescription = true;
        }
    }
}";
        var diags = await AnalyzerTestHelper.GetDiagnosticsAsync<IncludeDescriptionSecurityAnalyzer>(source);
        var r009 = diags.Where(d => d.Id == "RESULT009").ToList();
        Assert.Single(r009);
    }

    [Fact]
    public async Task BoolOperatorUsageAnalyzer_CoversForLoop_DoWhile_And_CompoundLogicalConditions()
    {
        const string validSource = @"
public class LoopConditions
{
    public void Run(Result res, bool flag)
    {
        for (int i = 0; ; i++) { if (i >= 0) break; }
        for (int i = 0; res; i++) { if (i >= 0) break; }
        do { if (flag) break; } while (res);
        if (!flag && (flag || !flag)) { }
    }
}";
        var diags = await AnalyzerTestHelper.GetDiagnosticsAsync<BoolOperatorUsageAnalyzer>(validSource);
        var r013 = diags.Where(d => d.Id == "RESULT013").ToList();
        Assert.Equal(2, r013.Count);

        // Also exercise AST resilience when IDE buffer has `!res` / `res && res` / `new Result()` / `(Result)default(Result<int>)`
        const string ideBufferSource = @"
using EricksonLopez.Result;
public class IdeBuffer
{
    public void M(Result res)
    {
        if (!res && (res || new Result())) { }
        if ((Result)default(Result<int>)) { }
        if (default(Result)) { }
    }
}";
        var comp = CSharpCompilation.Create(
            "IdeBufAsm",
            [CSharpSyntaxTree.ParseText(ideBufferSource, new CSharpParseOptions(LanguageVersion.Preview))],
            [
                MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
                MetadataReference.CreateFromFile(typeof(Result).Assembly.Location)
            ],
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        var ideDiags = await comp
            .WithAnalyzers(ImmutableArray.Create<DiagnosticAnalyzer>(new BoolOperatorUsageAnalyzer()))
            .GetAnalyzerDiagnosticsAsync();
        Assert.Equal(2, ideDiags.Count(d => d.Id == "RESULT013"));
    }

    [Fact]
    public async Task LargeResultValue_ExceptionBehavior_ErrorBuilderCodeFix_And_EndpointFilter_CoverRemainingBranches()
    {
        // 1. LargeResultValueAnalyzer: indexer property, enum, InlineArray, IntPtr/UIntPtr/Char/Int16/UInt16/Single/DateTime
        const string largeStructSource = @"
using System.Runtime.CompilerServices;

public enum SmallKind : byte { A, B }

[InlineArray(6)]
public struct SixLongs { private long _element0; }

public struct MixedPrimitives
{
    public bool B;
    public byte By;
    public sbyte Sb;
    public char Ch;
    public short S;
    public ushort Us;
    public uint Ui;
    public float Fl;
    public ulong Ul;
    public double Db;
    public IntPtr Ip;
    public UIntPtr Uip;
    public DateTime Dt;
    public SmallKind Kind;
}

public class Carrier
{
    public Result<SixLongs> InlineArrField;
    public Result<MixedPrimitives> this[int index] => Result.Success(default(MixedPrimitives));
}";
        var r001 = await AnalyzerTestHelper.GetDiagnosticsAsync<LargeResultValueAnalyzer>(largeStructSource);
        Assert.Equal(2, r001.Count(d => d.Id == "RESULT001"));

        // 2. ErrorBuilderDiscardedReturnCodeFix: parameter, mutable field, and writable property receivers + builder name collision
        const string ebReceiversSource = @"
public class EbHost
{
    private ErrorBuilder _fieldBuilder;
    public ErrorBuilder PropBuilder { get; set; }

    public void MutateParam(ErrorBuilder paramBuilder)
    {
        paramBuilder.WithType(ErrorType.Domain);
    }

    public void MutateField()
    {
        _fieldBuilder.WithType(ErrorType.Domain);
    }

    public void MutateProp()
    {
        PropBuilder.WithType(ErrorType.Domain);
    }

    public void NonWritableExpr()
    {
        int builder = 1;
        _ = builder;
        Error.Create(""E"", ""D"").WithType(ErrorType.Domain);
    }
}";
        string s1 = await AnalyzerTestHelper.ApplyCodeFixAsync<ErrorBuilderDiscardedReturnAnalyzer, ErrorBuilderDiscardedReturnCodeFix>(ebReceiversSource, "RESULT003");
        string s2 = await AnalyzerTestHelper.ApplyCodeFixAsync<ErrorBuilderDiscardedReturnAnalyzer, ErrorBuilderDiscardedReturnCodeFix>(s1, "RESULT003");
        string s3 = await AnalyzerTestHelper.ApplyCodeFixAsync<ErrorBuilderDiscardedReturnAnalyzer, ErrorBuilderDiscardedReturnCodeFix>(s2, "RESULT003");
        string s4 = await AnalyzerTestHelper.ApplyCodeFixAsync<ErrorBuilderDiscardedReturnAnalyzer, ErrorBuilderDiscardedReturnCodeFix>(s3, "RESULT003");
        string s4NoSpace = s4.Replace(" ", "");
        Assert.Contains("paramBuilder=paramBuilder.WithType", s4NoSpace, StringComparison.Ordinal);
        Assert.Contains("_fieldBuilder=_fieldBuilder.WithType", s4NoSpace, StringComparison.Ordinal);
        Assert.Contains("PropBuilder=PropBuilder.WithType", s4NoSpace, StringComparison.Ordinal);
        Assert.Contains("builder2", s4, StringComparison.Ordinal);

        // 3. ResultExceptionBehaviorMessageAnalyzer: safe interpolation, safe string concat, and safe method group reference
        const string safeMediatrSource = @"
namespace EricksonLopez.Result.MediatR
{
    public static class ResultMediatRExtensions
    {
        public static void AddResultExceptionBehavior(this object s, Func<Exception, Error>? errorFactory = null) { }
    }
}

public class SafeMediatrCaller
{
    private static Error SafeFactory(Exception ex) => Error.Unexpected(""Safe.Code"", ""Static safe message"");
    private static Error UnsafeFactory(Exception ex) => Error.Unexpected(""Bad"", $""{ex}"");

    public void Configure(object services, int code)
    {
        EricksonLopez.Result.MediatR.ResultMediatRExtensions.AddResultExceptionBehavior(services);
        EricksonLopez.Result.MediatR.ResultMediatRExtensions.AddResultExceptionBehavior(
            services,
            ex => Error.Unexpected($""Err.{code}"", ""Safe "" + ""Concat"" + (1 + 2).ToString()));
        EricksonLopez.Result.MediatR.ResultMediatRExtensions.AddResultExceptionBehavior(services, SafeFactory);
        EricksonLopez.Result.MediatR.ResultMediatRExtensions.AddResultExceptionBehavior(services, UnsafeFactory);
        EricksonLopez.Result.MediatR.ResultMediatRExtensions.AddResultExceptionBehavior(services, ex => Error.Unexpected(""Bad2"", ""Err: "" + ex));
    }
}";
        var r010 = await AnalyzerTestHelper.GetDiagnosticsAsync<ResultExceptionBehaviorMessageAnalyzer>(safeMediatrSource);
        Assert.Equal(2, r010.Count(d => d.Id == "RESULT010"));

        // 4. HashSetErrorEqualityAnalyzer: FrozenDictionary, ImmutableDictionary.CreateRange<Error, int>, ImmutableArray.Create<Error> (non-hashset), with-comparer exemption
        const string frozenAndImmDictSource = @"
using System.Collections.Frozen;
using System.Collections.Immutable;

public class DictAnalyzers
{
    public void Run(IEnumerable<KeyValuePair<Error, int>> kvps, IEnumerable<int> ints, Error e)
    {
        _ = new Dictionary<int, string>();
        _ = ints.Distinct();
        _ = ImmutableArray.Create<Error>(e);
        _ = ImmutableHashSet.Create<Error>(ErrorEqualityComparer.Strict, e);
        _ = kvps.ToFrozenDictionary();
        _ = ImmutableDictionary.CreateRange<Error, int>(kvps);
    }
}";
        var r007 = await AnalyzerTestHelper.GetDiagnosticsAsync<HashSetErrorEqualityAnalyzer>(frozenAndImmDictSource);
        Assert.Equal(2, r007.Count(d => d.Id == "RESULT007"));

        // 5. ClosureCaptureCodeFix single `this` capture + 2-lambda `Match` + DefaultResultReturnCodeFix statement `return default;` & Failure action
        const string singleThisAndMatchSource = @"
public class SingleThisHost
{
    private readonly int _bias = 7;
    public Result<int> OneThis(Result<int> r) => r.Map(x => x + _bias);
    public int TwoLambdas(Result<int> r, int k) => r.Match(x => x + k, _ => k);
}";
        string st1 = await AnalyzerTestHelper.ApplyCodeFixAsync<ClosureCaptureAnalyzer, ClosureCaptureCodeFix>(singleThisAndMatchSource, "RESULT004");
        string st2 = await AnalyzerTestHelper.ApplyCodeFixAsync<ClosureCaptureAnalyzer, ClosureCaptureCodeFix>(st1, "RESULT004");
        Assert.Contains("(this, static (self, x)", st2, StringComparison.Ordinal);
        Assert.Contains("(k, static (state, x)", st2, StringComparison.Ordinal);

        const string returnDefaultStmts = @"
public class ReturnDefaultHost
{
    public Result RetNonGen() { return default; }
    public Result<int> RetVal() { return default; }
    public Result<string> RetRef() { return default; }
    public Result<int?> RetNullableVal() => default;
    public EricksonLopez.Result.Generic.Result<int, string> RetTwoParamVal() => default;
}";
        string rd1 = await AnalyzerTestHelper.ApplyCodeFixAsync<DefaultResultReturnAnalyzer, DefaultResultReturnCodeFix>(returnDefaultStmts, "RESULT012");
        string rd2 = await AnalyzerTestHelper.ApplyCodeFixAsync<DefaultResultReturnAnalyzer, DefaultResultReturnCodeFix>(rd1, "RESULT012");
        string rd3 = await AnalyzerTestHelper.ApplyCodeFixAsync<DefaultResultReturnAnalyzer, DefaultResultReturnCodeFix>(rd2, "RESULT012");
        string rd4 = await AnalyzerTestHelper.ApplyCodeFixAsync<DefaultResultReturnAnalyzer, DefaultResultReturnCodeFix>(rd3, "RESULT012");
        string rd5 = await AnalyzerTestHelper.ApplyCodeFixAsync<DefaultResultReturnAnalyzer, DefaultResultReturnCodeFix>(rd4, "RESULT012");
        _ = await AnalyzerTestHelper.GetCodeActionsAsync<DefaultResultReturnAnalyzer, DefaultResultReturnCodeFix>(
            "public class TwoRefOnly { public EricksonLopez.Result.Generic.Result<string, string> M() => default; }",
            "RESULT012");
        Assert.Contains("Result.Success()", rd5, StringComparison.Ordinal);
        Assert.Contains("Result.Success(default(int)!)", rd5, StringComparison.Ordinal);
        Assert.Contains("Result.Failure<string>", rd5, StringComparison.Ordinal);
        Assert.Contains("Result.Failure<int?>", rd5, StringComparison.Ordinal);

        // 6. DefaultResultBooleanConditionAnalyzer: set/init accessors, while/do-while/for/ternary, and multi-syntax-tree partial class
        const string accessorLoopsSource = @"
public class AccessorLoops
{
    public int PropSet
    {
        set
        {
            bool flag = value > 0;
            if (!flag && (flag || value == 0)) { }
            Result r = new();
            while (r) { break; }
            do { break; } while (r);
            for (int i = 0; (Result)default(Result); i++) { break; }
            _ = r ? 1 : 0;
        }
    }

    public int PropInit
    {
        init
        {
            Result r = default(Result);
            if ((r)) { return; }
        }
    }
}";
        var r14Loops = await AnalyzerTestHelper.GetDiagnosticsAsync<DefaultResultBooleanConditionAnalyzer>(accessorLoopsSource);
        Assert.Equal(5, r14Loops.Count(d => d.Id == "RESULT014"));

        // Multi-tree partial class exercises syntactic cross-tree field analysis in DefaultResultBooleanConditionAnalyzer
        var tree1 = CSharpSyntaxTree.ParseText(@"
using EricksonLopez.Result;
public partial class CrossTreeHost
{
    private Result _fDefault = default;
    private Result _fDefaultExpr = default(Result);
    private Result _fNewObj = new Result();
    private Result _fImplicitNew = new();
    private Result _fInitGood = Result.Success();
    private Result _fAssignedCross;
    private Result _fAssignedThisCross;
    private Result _fOutCross;
    private static void InitOut(out Result target) => target = Result.Success();

    public void AssignInFirstTree(CrossTreeHost other)
    {
        _fAssignedCross = Result.Success();
        this._fAssignedThisCross = Result.Success();
        other._fDefault = Result.Success();
        InitOut(out this._fOutCross);
    }
}");
        var tree2 = CSharpSyntaxTree.ParseText(@"
using EricksonLopez.Result;
public partial class CrossTreeHost
{
    public void CheckInSecondTree()
    {
        if (_fDefault) { }
        if (_fDefaultExpr) { }
        if (_fNewObj) { }
        if (_fImplicitNew) { }
        if (_fInitGood) { }
        if (_fAssignedCross) { }
        if (_fAssignedThisCross) { }
        if (_fOutCross) { }
    }
}");
        var multiTreeComp = CSharpCompilation.Create(
            "CrossTreeTest",
            new[] { tree2, tree1 },
            new[]
            {
                MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
                MetadataReference.CreateFromFile(typeof(Result).Assembly.Location)
            },
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        var multiTreeDiags = await multiTreeComp
            .WithAnalyzers(
                ImmutableArray.Create<DiagnosticAnalyzer>(new DefaultResultBooleanConditionAnalyzer()),
                new CompilationWithAnalyzersOptions(
                    options: new AnalyzerOptions(ImmutableArray<AdditionalText>.Empty),
                    onAnalyzerException: null,
                    concurrentAnalysis: false,
                    logAnalyzerExecutionTime: false))
            .GetAnalyzerDiagnosticsAsync(CancellationToken.None);
        Assert.InRange(multiTreeDiags.Count(d => d.Id == "RESULT014"), 3, 4);

        // 7. EndpointFilterOpenApiAnalyzer: RouteGroupBuilder receiver chain exemption + object conversion unwrapping vs unannotated endpoint warning
        const string endpointSource = @"
namespace Microsoft.AspNetCore.Routing
{
    public sealed class RouteGroupBuilder
    {
        public RouteGroupBuilder WithTags(string tag) => this;
    }

    public sealed class FakeEndpointBuilder
    {
        public object WithName(string name) => this;
    }
}

namespace EricksonLopez.Result.AspNetCore
{
    public static class StubFilterExt
    {
        public static object AddResultEndpointFilter(this object builder) => builder;
    }
}

public class EndpointHost
{
    public void Map(Microsoft.AspNetCore.Routing.RouteGroupBuilder grp, Microsoft.AspNetCore.Routing.FakeEndpointBuilder ep)
    {
        EricksonLopez.Result.AspNetCore.StubFilterExt.AddResultEndpointFilter((Microsoft.AspNetCore.Routing.RouteGroupBuilder)grp.WithTags(""t""));
        EricksonLopez.Result.AspNetCore.StubFilterExt.AddResultEndpointFilter(ep.WithName(""n""));
    }
}";
        var r008 = await AnalyzerTestHelper.GetDiagnosticsAsync<EndpointFilterOpenApiAnalyzer>(endpointSource);
        Assert.Single(r008, d => d.Id == "RESULT008");

        // 8. BoolOperatorUsageAnalyzer + HashSetErrorEqualityCodeFix + ClosureCaptureCodeFix remaining branches
        const string boolOpEdgeSource = @"
public class BoolOpEdge
{
    public void Run(Result r, bool f1, bool f2)
    {
        for (;;) { break; }
        if (!f1 && (f1 || f2)) { }
        if ((Result)default) { }
        if (new Result()) { }
        for (int i = 0; (r); i++) { break; }
        while (r) { break; }
        do { break; } while (r);
        _ = r ? 1 : 0;
    }
}";
        var r013 = await AnalyzerTestHelper.GetDiagnosticsAsync<BoolOperatorUsageAnalyzer>(boolOpEdgeSource);
        Assert.Equal(4, r013.Count(d => d.Id == "RESULT013"));

        const string hashFixEdgeSource = @"
using System.Collections.Immutable;
public class HashFixEdge
{
    public object M1() => new HashSet<Error>(capacity: 8);
    public object M2() => new HashSet<Error>(((IEqualityComparer<Error>?)null));
    public object M3(IEnumerable<Error> items) => ImmutableHashSet.CreateRange<Error>(items);
}";
        string hf1 = await AnalyzerTestHelper.ApplyCodeFixAsync<HashSetErrorEqualityAnalyzer, HashSetErrorEqualityCodeFix>(hashFixEdgeSource, "RESULT007");
        string hf2 = await AnalyzerTestHelper.ApplyCodeFixAsync<HashSetErrorEqualityAnalyzer, HashSetErrorEqualityCodeFix>(hf1, "RESULT007");
        string hf3 = await AnalyzerTestHelper.ApplyCodeFixAsync<HashSetErrorEqualityAnalyzer, HashSetErrorEqualityCodeFix>(hf2, "RESULT007");
        Assert.Contains("comparer: ErrorEqualityComparer.Strict", hf3, StringComparison.Ordinal);
        Assert.Contains("ImmutableHashSet.CreateRange<Error>(ErrorEqualityComparer.Strict, items)", hf3, StringComparison.Ordinal);

        const string singleTypedAndStaticMemberSource = @"
public class SingleTypedHost
{
    private static readonly int StaticBias = 9;
    public Result<int> Run(Result<int> r, int factor)
        => r.Map((int x) => System.Math.Abs(x) + StaticBias + factor);
}";
        string stTyped = await AnalyzerTestHelper.ApplyCodeFixAsync<ClosureCaptureAnalyzer, ClosureCaptureCodeFix>(singleTypedAndStaticMemberSource, "RESULT004");
        Assert.Contains("(int state, int x)", stTyped, StringComparison.Ordinal);

        const string mutatedOuterCaptureSource = @"
public class MutatedOuter
{
    public Result<int> Run(Result<int> r)
    {
        int counter = 0;
        return r.Map(x => { counter++; return x + counter; });
    }
}";
        var mutActions = await AnalyzerTestHelper.GetCodeActionsAsync<ClosureCaptureAnalyzer, ClosureCaptureCodeFix>(mutatedOuterCaptureSource, "RESULT004");
        Assert.Empty(mutActions);

        // 9. IncludeDescriptionSecurityAnalyzer compound guards + BoolOperatorUsageCodeFix
        const string includeDescGuards = @"
namespace EricksonLopez.Result.AspNetCore
{
    public sealed class ResultHttpOptions
    {
        public bool IncludeDescription { get; set; }
    }
}

public class FakeEnv
{
    public bool IsDevelopment() => true;
    public bool IsEnvironment(string name) => name == ""Development"";
}

public class DescGuardHost
{
    public void Configure(EricksonLopez.Result.AspNetCore.ResultHttpOptions opts, FakeEnv env, bool extra)
    {
        if ((bool)(object)env.IsDevelopment() && extra)
        {
            opts.IncludeDescription = true;
        }

        if (!env.IsEnvironment(""Development"") || !extra)
        {
            opts.IncludeDescription = false;
        }
        else
        {
            opts.IncludeDescription = true;
        }
    }
}";
        var r009 = await AnalyzerTestHelper.GetDiagnosticsAsync<IncludeDescriptionSecurityAnalyzer>(includeDescGuards);
        Assert.DoesNotContain(r009, d => d.Id == "RESULT009");

        const string boolFixSource = @"
public class BoolFixHost
{
    public int Run(Result r) => (r) ? 1 : 0;
}";
        string fixedBool = await AnalyzerTestHelper.ApplyCodeFixAsync<BoolOperatorUsageAnalyzer, BoolOperatorUsageCodeFix>(boolFixSource, "RESULT013");
        Assert.Contains(".IsSuccess", fixedBool, StringComparison.Ordinal);

        // 10. LargeResultValueAnalyzer enum/empty-struct layout + ClosureCaptureCodeFix right-hand GenericName & LINQ range variable
        const string enumAndEmptyStructSource = @"
public enum TinyEnum : byte { A = 1 }
public struct EmptyPayload { }
public struct StructWithEnumAndEmpty
{
    public TinyEnum E;
    public EmptyPayload P;
    public decimal D1;
    public decimal D2;
}
public class LayoutCarrier
{
    public Result<EmptyPayload> Small() => Result.Success(default(EmptyPayload));
    public Result<StructWithEnumAndEmpty> Big() => Result.Success(default(StructWithEnumAndEmpty));
}";
        var r001Extra = await AnalyzerTestHelper.GetDiagnosticsAsync<LargeResultValueAnalyzer>(enumAndEmptyStructSource);
        Assert.Single(r001Extra, d => d.Id == "RESULT001");

        const string rhsGenericSource = @"
public class HelperObj { public T Echo<T>(T v) => v; }
public class RhsGenericHost
{
    public Result<int> Run(Result<int> r, HelperObj h)
        => r.Map(x => h.Echo<int>(x));
}";
        string fixedRhsGen = await AnalyzerTestHelper.ApplyCodeFixAsync<ClosureCaptureAnalyzer, ClosureCaptureCodeFix>(rhsGenericSource, "RESULT004");
        Assert.Contains("state.Echo<int>(x)", fixedRhsGen, StringComparison.Ordinal);

        const string linqRangeCaptureSource = @"
public class LinqRangeHost
{
    public object Run(int[] items, Result<int> r)
        => from y in items select r.Map(x => x + y);
}";
        var linqRangeActions = await AnalyzerTestHelper.GetCodeActionsAsync<ClosureCaptureAnalyzer, ClosureCaptureCodeFix>(linqRangeCaptureSource, "RESULT004");
        Assert.Empty(linqRangeActions);
    }
}
