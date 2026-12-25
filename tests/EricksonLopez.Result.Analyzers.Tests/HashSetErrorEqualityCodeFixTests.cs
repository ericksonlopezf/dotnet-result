// Copyright © Erickson Lopez. MIT License.
using System;
using System.Linq;
using System.Threading.Tasks;
using EricksonLopez.Result.Analyzers;
using Xunit;

namespace EricksonLopez.Result.Analyzers.Tests;

public class HashSetErrorEqualityCodeFixTests
{
    [Fact]
    public async Task RESULT007_CodeFix_Rewrites_HashSet_To_Use_StrictComparer()
    {
        const string source = @"
public class TestService
{
    public void Check()
    {
        var set = new System.Collections.Generic.HashSet<EricksonLopez.Result.Error>();
    }
}";
        var fixedCode = await AnalyzerTestHelper.ApplyCodeFixAsync<HashSetErrorEqualityAnalyzer, HashSetErrorEqualityCodeFix>(source, "RESULT007");
        Assert.Contains("new System.Collections.Generic.HashSet<EricksonLopez.Result.Error>(ErrorEqualityComparer.Strict)", fixedCode);
    }

    [Fact]
    public async Task RESULT007_CodeFix_Rewrites_Linq_Distinct_To_Use_StrictComparer()
    {
        const string source = @"
public class TestService
{
    public void Check(System.Collections.Generic.IEnumerable<EricksonLopez.Result.Error> errors)
    {
        var distinct = errors.Distinct();
    }
}";
        var fixedCode = await AnalyzerTestHelper.ApplyCodeFixAsync<HashSetErrorEqualityAnalyzer, HashSetErrorEqualityCodeFix>(source, "RESULT007");
        Assert.Contains("errors.Distinct(ErrorEqualityComparer.Strict)", fixedCode);
    }

    [Fact]
    public async Task RESULT007_CodeFix_Offers_Both_Strict_And_Default_Actions()
    {
        const string source = @"
public class TestService
{
    public void Check()
    {
        var set = new System.Collections.Generic.HashSet<EricksonLopez.Result.Error>();
    }
}";
        var actions = await AnalyzerTestHelper.GetCodeActionsAsync<HashSetErrorEqualityAnalyzer, HashSetErrorEqualityCodeFix>(source, "RESULT007");
        Assert.Equal(2, actions.Length);
        Assert.Contains(actions, a => a.Title == "Use ErrorEqualityComparer.Strict");
        Assert.Contains(actions, a => a.Title == "Use ErrorEqualityComparer.Default");
    }

    [Fact]
    public async Task RESULT007_CodeFix_Replaces_Explicit_Null_Comparer_In_HashSet_And_Compiles()
    {
        const string source = @"
public class TestService
{
    public void Check()
    {
        var set = new System.Collections.Generic.HashSet<EricksonLopez.Result.Error>((System.Collections.Generic.IEqualityComparer<EricksonLopez.Result.Error>)null);
    }
}";
        var fixedCode = await AnalyzerTestHelper.ApplyCodeFixAsync<HashSetErrorEqualityAnalyzer, HashSetErrorEqualityCodeFix>(source, "RESULT007");
        Assert.Contains("new System.Collections.Generic.HashSet<EricksonLopez.Result.Error>(ErrorEqualityComparer.Strict)", fixedCode);
        Assert.DoesNotContain("null", fixedCode);

        var remainingDiagnostics = await AnalyzerTestHelper.GetDiagnosticsAsync<HashSetErrorEqualityAnalyzer>(fixedCode);
        Assert.Empty(remainingDiagnostics);
    }

    [Fact]
    public async Task RESULT007_CodeFix_Replaces_Explicit_Null_Comparer_In_Distinct_And_Compiles()
    {
        const string source = @"
public class TestService
{
    public void Check(System.Collections.Generic.IEnumerable<EricksonLopez.Result.Error> errors)
    {
        var distinct = errors.Distinct((System.Collections.Generic.IEqualityComparer<EricksonLopez.Result.Error>)null);
    }
}";
        var fixedCode = await AnalyzerTestHelper.ApplyCodeFixAsync<HashSetErrorEqualityAnalyzer, HashSetErrorEqualityCodeFix>(source, "RESULT007");
        Assert.Contains("errors.Distinct(ErrorEqualityComparer.Strict)", fixedCode);
        Assert.DoesNotContain("null", fixedCode);

        var remainingDiagnostics = await AnalyzerTestHelper.GetDiagnosticsAsync<HashSetErrorEqualityAnalyzer>(fixedCode);
        Assert.Empty(remainingDiagnostics);
    }

    [Fact]
    public async Task RESULT007_CodeFix_DefaultAction_Applies_DefaultComparer_And_NamedArgument_Is_Preserved()
    {
        const string source = @"
public class TestService
{
    public void Check()
    {
        var set = new System.Collections.Generic.HashSet<EricksonLopez.Result.Error>(comparer: null);
    }
}";
        var actions = await AnalyzerTestHelper.GetCodeActionsAsync<HashSetErrorEqualityAnalyzer, HashSetErrorEqualityCodeFix>(source, "RESULT007");
        var defaultAction = Assert.Single(actions, a => a.Title == "Use ErrorEqualityComparer.Default");

        var operations = await defaultAction.GetOperationsAsync(System.Threading.CancellationToken.None);
        var applyOp = Assert.Single(operations.OfType<Microsoft.CodeAnalysis.CodeActions.ApplyChangesOperation>());
        var changedDoc = applyOp.ChangedSolution.Projects.Single().Documents.Single();
        var changedText = (await changedDoc.GetTextAsync()).ToString();

        Assert.Contains("new System.Collections.Generic.HashSet<EricksonLopez.Result.Error>(comparer: ErrorEqualityComparer.Default)", changedText);
        Assert.DoesNotContain("null", changedText);

        var remainingDiagnostics = await AnalyzerTestHelper.GetDiagnosticsAsync<HashSetErrorEqualityAnalyzer>(changedText);
        Assert.Empty(remainingDiagnostics);
    }

    [Fact]
    public async Task RESULT007_CodeFix_Preserves_Capacity_And_DoesNotCorrupt_Enclosing_Constructor()
    {
        const string nestedInConstructor = @"
public class Wrapper
{
    public Wrapper(System.Collections.Generic.IEnumerable<EricksonLopez.Result.Error> items) {}
}

public class TestService
{
    public Wrapper Check(System.Collections.Generic.IEnumerable<EricksonLopez.Result.Error> errors)
    {
        var withCap = new System.Collections.Generic.HashSet<EricksonLopez.Result.Error>(16);
        return new Wrapper(errors.Distinct());
    }
}";
        var fixedFirst = await AnalyzerTestHelper.ApplyCodeFixAsync<HashSetErrorEqualityAnalyzer, HashSetErrorEqualityCodeFix>(nestedInConstructor, "RESULT007");
        var fixedBoth = await AnalyzerTestHelper.ApplyCodeFixAsync<HashSetErrorEqualityAnalyzer, HashSetErrorEqualityCodeFix>(fixedFirst, "RESULT007");

        Assert.Contains("HashSet<EricksonLopez.Result.Error>(16, ErrorEqualityComparer.Strict)", fixedBoth);
        Assert.Contains("new Wrapper(errors.Distinct(ErrorEqualityComparer.Strict))", fixedBoth);

        var remaining = await AnalyzerTestHelper.GetDiagnosticsAsync<HashSetErrorEqualityAnalyzer>(fixedBoth);
        Assert.Empty(remaining);
    }
}
