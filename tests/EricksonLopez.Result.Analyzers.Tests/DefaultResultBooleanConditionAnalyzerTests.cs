// Copyright © Erickson Lopez. MIT License.
using System;
using System.Threading.Tasks;
using EricksonLopez.Result.Analyzers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Xunit;

namespace EricksonLopez.Result.Analyzers.Tests;

public class DefaultResultBooleanConditionAnalyzerTests
{
    [Fact]
    public void RESULT014_Descriptor_Properties_AreAccurate()
    {
        var analyzer = new DefaultResultBooleanConditionAnalyzer();
        var rule = Assert.Single(analyzer.SupportedDiagnostics);

        Assert.Equal("RESULT014", rule.Id);
        Assert.Equal("Potentially uninitialized Result used in boolean condition", rule.Title.ToString());
        Assert.Equal("Reliability", rule.Category);
        Assert.Equal(DiagnosticSeverity.Warning, rule.DefaultSeverity);
        Assert.True(rule.IsEnabledByDefault);
        Assert.Contains("uninitialized", rule.MessageFormat.ToString(), StringComparison.OrdinalIgnoreCase);
        Assert.Contains("operator true", rule.Description.ToString(), StringComparison.OrdinalIgnoreCase);
        Assert.Equal("https://github.com/ericksonlopezf/dotnet-result/blob/main/docs/analyzers.md#result014", rule.HelpLinkUri);
    }

    [Fact]
    public async Task RESULT014_TriggersOn_DirectDefaultResult_InIfAndTernaryAndLoops()
    {
        const string source = @"
using EricksonLopez.Result;

public class TestService
{
    public void Evaluate()
    {
        if (default(Result)) { }
        if (new Result()) { }
        if ((Result)default(Result<int>)) { }
        _ = default(Result) ? 1 : 0;
        while (default(Result)) { break; }
        do { break; } while (default(Result));
        for (; default(Result); ) { break; }
    }
}";
        var diagnostics = await AnalyzerTestHelper.GetDiagnosticsAsync<DefaultResultBooleanConditionAnalyzer>(source);
        Assert.Equal(7, System.Linq.Enumerable.Count(diagnostics, d => d.Id == "RESULT014"));
    }

    [Fact]
    public async Task RESULT014_TriggersOn_DefaultInitializedLocal_InConditionContexts()
    {
        const string source = @"
using EricksonLopez.Result;

public class TestService
{
    public void Evaluate()
    {
        Result r1 = default;
        if ((r1)) { }

        var r2 = default(Result);
        _ = r2 ? 1 : 0;

        Result r3 = new();
        while (r3) { break; }

        Result<int> r4 = default;
        if ((Result)r4) { }
        r4 = Result.Success(1);
    }
}";
        var diagnostics = await AnalyzerTestHelper.GetDiagnosticsAsync<DefaultResultBooleanConditionAnalyzer>(source);
        Assert.Equal(4, System.Linq.Enumerable.Count(diagnostics, d => d.Id == "RESULT014"));
    }

    [Fact]
    public async Task RESULT014_DoesNotTrigger_WhenInitializedOrReassignedOrPatternLocalOrParameterOrForeignType()
    {
        const string source = @"
using EricksonLopez.Result;

public struct Result
{
    public static bool operator true(Result r) => true;
    public static bool operator false(Result r) => false;
}

namespace ForeignLib.Result
{
    public struct Result
    {
        public static bool operator true(Result r) => true;
        public static bool operator false(Result r) => false;
    }
}

public class TestService
{
    private static void InitOut(out EricksonLopez.Result.Result target) => target = EricksonLopez.Result.Result.Success();

    public void Evaluate(EricksonLopez.Result.Result paramResult, object boxed)
    {
        for (; ; ) { break; }

        if (paramResult) { }

        if (boxed is EricksonLopez.Result.Result patternLocal)
        {
            if (patternLocal) { }
        }

        var ok = EricksonLopez.Result.Result.Success();
        if (ok) { }

        EricksonLopez.Result.Result reassigned = default;
        reassigned = EricksonLopez.Result.Result.Failure(Error.Failure(""E"", ""Err""));
        if (reassigned) { }

        EricksonLopez.Result.Result viaOut = default;
        InitOut(out viaOut);
        if (viaOut) { }

        if (default(global::Result)) { }
        if (default(ForeignLib.Result.Result)) { }
    }
}";
        var diagnostics = await AnalyzerTestHelper.GetDiagnosticsAsync<DefaultResultBooleanConditionAnalyzer>(source);
        Assert.DoesNotContain(diagnostics, d => d.Id == "RESULT014");
    }

    [Fact]
    public async Task RESULT014_TriggersOn_LogicalAndOrOperands_InIdeErrorTolerantCompilation()
    {
        const string source = @"
using EricksonLopez.Result;

public class TestService
{
    public void Evaluate(bool flag)
    {
        Result uninit = default;
        if (uninit && flag) { }
        if (flag || default(Result)) { }
    }
}";
        var tree = Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText(source);
        var compilation = Microsoft.CodeAnalysis.CSharp.CSharpCompilation.Create(
            "IdeLogicalTest",
            new[] { tree },
            new[]
            {
                MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
                MetadataReference.CreateFromFile(typeof(EricksonLopez.Result.Result).Assembly.Location),
            },
            new Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        var withAnalyzers = compilation.WithAnalyzers(
            System.Collections.Immutable.ImmutableArray.Create<DiagnosticAnalyzer>(
                new DefaultResultBooleanConditionAnalyzer()));

        var diagnostics = await withAnalyzers.GetAnalyzerDiagnosticsAsync();
        Assert.Equal(2, System.Linq.Enumerable.Count(diagnostics, d => d.Id == "RESULT014"));
    }

    [Fact]
    public async Task RESULT014_TriggersOn_ReassignedBackToDefaultLocals_And_UninitializedPrivateFields()
    {
        const string source = @"
using EricksonLopez.Result;

public class FieldAndReassignmentService
{
    private Result _neverAssigned;
    private readonly Result<int> _explicitDefault = default;
    private Result _resetToNew;

    public FieldAndReassignmentService()
    {
        _resetToNew = new Result();
    }

    private static void InitOut(out Result target) => target = Result.Success();

    public void ShadowLocalDoesNotMaskUninitializedField()
    {
        Result _neverAssigned = default;
        _neverAssigned = Result.Success();
        _ = _neverAssigned;
    }

    public void Evaluate()
    {
        var r1 = Result.Success();
        r1 = default;
        if (r1) { }

        Result r2 = default;
        r2 = Result.Success();
        r2 = new Result();
        if (r2) { }

        Result r3 = default;
        InitOut(out r3);
        r3 = default(Result);
        if (r3) { }

        if (_neverAssigned) { }
        if ((Result)this._explicitDefault) { }
        if ((this._resetToNew)) { }
    }
}";
        var diagnostics = await AnalyzerTestHelper.GetDiagnosticsAsync<DefaultResultBooleanConditionAnalyzer>(source);
        Assert.Equal(6, System.Linq.Enumerable.Count(diagnostics, d => d.Id == "RESULT014"));
    }

    [Fact]
    public async Task RESULT014_DoesNotTriggerOn_InitializedOrNonPrivateOrPartialAssignedFields()
    {
        const string part1 = @"
using EricksonLopez.Result;

public partial class PartialFieldService
{
    public Result PublicField;
    internal Result InternalField;
    private readonly Result _inlineInit = Result.Success();
    private Result _ctorAssigned;
    private Result _thisAssigned;
    private Result _outAssigned;
    private Result _partialAssigned;
    private Result _partialThisAssigned;
    private Result _partialOutAssigned;
    private Result _partialUninit;

    public Result BackedProperty
    {
        get
        {
            if (field) { }
            return field;
        }
    }

    private static void InitOut(out Result target) => target = Result.Success();

    public PartialFieldService()
    {
        _ctorAssigned = Result.Success();
        (this._thisAssigned) = Result.Failure(Error.Failure(""E"", ""Err""));
    }

    public void Evaluate()
    {
        InitOut(out (_outAssigned));
        if (PublicField) { }
        if (InternalField) { }
        if (_inlineInit) { }
        if (_ctorAssigned) { }
        if (this._thisAssigned) { }
        if (_outAssigned) { }
        if (_partialAssigned) { }
        if (_partialThisAssigned) { }
        if (_partialOutAssigned) { }
        if (_partialUninit) { }
    }
}";

        const string part2 = @"
using EricksonLopez.Result;

public partial class PartialFieldService
{
    public void InitFromOtherPart()
    {
        _partialAssigned = Result.Success();
        this._partialThisAssigned = Result.Success();
        InitOut(out _partialOutAssigned);
    }
}";

        var parseOptions = new Microsoft.CodeAnalysis.CSharp.CSharpParseOptions(
            Microsoft.CodeAnalysis.CSharp.LanguageVersion.Preview);
        var runtimeDir = System.Runtime.InteropServices.RuntimeEnvironment.GetRuntimeDirectory();
        var compilation = Microsoft.CodeAnalysis.CSharp.CSharpCompilation.Create(
            "PartialFieldTest",
            new[]
            {
                Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText(part1, parseOptions),
                Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText(part2, parseOptions)
            },
            new[]
            {
                MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
                MetadataReference.CreateFromFile(typeof(EricksonLopez.Result.Result).Assembly.Location),
                MetadataReference.CreateFromFile(System.IO.Path.Combine(runtimeDir, "System.Runtime.dll")),
                MetadataReference.CreateFromFile(System.IO.Path.Combine(runtimeDir, "netstandard.dll"))
            },
            new Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        var withAnalyzers = compilation.WithAnalyzers(
            System.Collections.Immutable.ImmutableArray.Create<DiagnosticAnalyzer>(
                new DefaultResultBooleanConditionAnalyzer()));

        var diagnostics = await withAnalyzers.GetAnalyzerDiagnosticsAsync();
        var single = Assert.Single(diagnostics, d => d.Id == "RESULT014");
        Assert.Contains("_partialUninit", single.GetMessage());
    }

    [Fact]
    public async Task RESULT014_Handles_BranchAssignments_And_EarlyReturnGuards_Accurately()
    {
        const string source = @"
using EricksonLopez.Result;

public class BranchFlowService
{
    public void Check(bool cond)
    {
        Result guarded = default;
        if (cond)
        {
            guarded = Result.Success();
        }
        else
        {
            return;
        }
        if (guarded) { } // initialized on all surviving paths -> 0 RESULT014

        Result partialBranch = default;
        if (cond)
        {
            partialBranch = Result.Success();
        }
        if (partialBranch) { } // uninitialized when !cond -> 1 RESULT014
    }
}";
        var diagnostics = await AnalyzerTestHelper.GetDiagnosticsAsync<DefaultResultBooleanConditionAnalyzer>(source);
        var single = Assert.Single(diagnostics, d => d.Id == "RESULT014");
        Assert.Contains("partialBranch", single.GetMessage());
    }
}

