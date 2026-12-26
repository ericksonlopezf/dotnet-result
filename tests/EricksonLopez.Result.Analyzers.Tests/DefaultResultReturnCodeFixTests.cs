// Copyright © Erickson Lopez. MIT License.
using System;
using System.Linq;
using System.Threading.Tasks;
using EricksonLopez.Result.Analyzers;
using Xunit;

namespace EricksonLopez.Result.Analyzers.Tests;

public class DefaultResultReturnCodeFixTests
{
    [Fact]
    public async Task RESULT012_CodeFix_Rewrites_ReturnDefault_To_ResultSuccess()
    {
        const string source = @"
public class TestService
{
    public EricksonLopez.Result.Result GetStatus()
    {
        return default;
    }
}";
        var fixedCode = await AnalyzerTestHelper.ApplyCodeFixAsync<DefaultResultReturnAnalyzer, DefaultResultReturnCodeFix>(source, "RESULT012");
        Assert.Contains("return Result.Success();", fixedCode);
        Assert.DoesNotContain("return default;", fixedCode);
    }

    [Fact]
    public async Task RESULT012_CodeFix_Rewrites_ReturnDefaultOfT_To_ResultSuccess()
    {
        const string source = @"
public class TestService
{
    public EricksonLopez.Result.Result<int> GetCount()
    {
        return default;
    }
}";
        var fixedCode = await AnalyzerTestHelper.ApplyCodeFixAsync<DefaultResultReturnAnalyzer, DefaultResultReturnCodeFix>(source, "RESULT012");
        Assert.Contains("return Result.Success(default(int)!);", fixedCode);
        Assert.DoesNotContain("return default;", fixedCode);
    }

    [Fact]
    public async Task RESULT012_CodeFix_Offers_Both_Success_And_Failure_Actions()
    {
        const string source = @"
public class TestService
{
    public EricksonLopez.Result.Result GetStatus()
    {
        return default;
    }
}";
        var actions = await AnalyzerTestHelper.GetCodeActionsAsync<DefaultResultReturnAnalyzer, DefaultResultReturnCodeFix>(source, "RESULT012");
        Assert.Equal(2, actions.Length);
        Assert.Contains(actions, a => a.Title.StartsWith("Return Result.Success", StringComparison.Ordinal));
        Assert.Contains(actions, a => a.Title.StartsWith("Return Result.Failure", StringComparison.Ordinal));
    }

    [Fact]
    public async Task RESULT012_CodeFix_DoesNotOffer_DefaultSuccess_ForReferenceType()
    {
        const string source = @"
public class TestService
{
    public EricksonLopez.Result.Result<string> GetName()
    {
        return default;
    }
}";
        var actions = await AnalyzerTestHelper.GetCodeActionsAsync<DefaultResultReturnAnalyzer, DefaultResultReturnCodeFix>(source, "RESULT012");
        var action = Assert.Single(actions);
        Assert.StartsWith("Return Result.Failure<string>", action.Title, StringComparison.Ordinal);
        Assert.DoesNotContain(actions, a => a.Title.Contains("Result.Success", StringComparison.Ordinal));

        var fixedCode = await AnalyzerTestHelper.ApplyCodeFixAsync<DefaultResultReturnAnalyzer, DefaultResultReturnCodeFix>(source, "RESULT012");
        Assert.Contains("return Result.Failure<string>(Error.Failure(\"Error.Code\", \"Error description\"));", fixedCode);
        Assert.DoesNotContain("default(string)!", fixedCode);
    }

    [Fact]
    public async Task RESULT012_CodeFix_DoesNotOffer_DefaultSuccess_ForNullableValueType()
    {
        const string source = @"
public class TestService
{
    public EricksonLopez.Result.Result<int?> GetNullableCount()
    {
        return default;
    }
}";
        var actions = await AnalyzerTestHelper.GetCodeActionsAsync<DefaultResultReturnAnalyzer, DefaultResultReturnCodeFix>(source, "RESULT012");
        var action = Assert.Single(actions);
        Assert.StartsWith("Return Result.Failure<int?>", action.Title, StringComparison.Ordinal);
        Assert.DoesNotContain(actions, a => a.Title.Contains("Result.Success", StringComparison.Ordinal));

        var fixedCode = await AnalyzerTestHelper.ApplyCodeFixAsync<DefaultResultReturnAnalyzer, DefaultResultReturnCodeFix>(source, "RESULT012");
        Assert.Contains("return Result.Failure<int?>(Error.Failure(\"Error.Code\", \"Error description\"));", fixedCode);
        Assert.DoesNotContain("default(int?)!", fixedCode);

        var remaining = await AnalyzerTestHelper.GetDiagnosticsAsync<DefaultResultReturnAnalyzer>(fixedCode);
        Assert.Empty(remaining);
    }

    [Fact]
    public async Task RESULT012_CodeFix_Handles_GenericTypeConstraints_Correctly()
    {
        const string structConstraintSource = @"
public class TestService
{
    public EricksonLopez.Result.Result<T> GetStruct<T>() where T : struct
    {
        return default;
    }
}";
        var structActions = await AnalyzerTestHelper.GetCodeActionsAsync<DefaultResultReturnAnalyzer, DefaultResultReturnCodeFix>(structConstraintSource, "RESULT012");
        Assert.Equal(2, structActions.Length);
        Assert.Contains(structActions, a => a.Title == "Return Result.Success(default(T)!)");
        Assert.Contains(structActions, a => a.Title == "Return Result.Failure<T>(...)");

        const string unconstrainedSource = @"
public class TestService
{
    public EricksonLopez.Result.Result<T> GetUnconstrained<T>()
    {
        return default;
    }
}";
        var unconstrainedActions = await AnalyzerTestHelper.GetCodeActionsAsync<DefaultResultReturnAnalyzer, DefaultResultReturnCodeFix>(unconstrainedSource, "RESULT012");
        var singleAction = Assert.Single(unconstrainedActions);
        Assert.Equal("Return Result.Failure<T>(...)", singleAction.Title);
    }

    [Fact]
    public async Task RESULT012_CodeFix_Rewrites_NonGenericReturnDefault_To_NonGenericResultFailure()
    {
        const string source = @"
public class TestService
{
    public EricksonLopez.Result.Result Execute()
    {
        return default;
    }
}";
        var actions = await AnalyzerTestHelper.GetCodeActionsAsync<DefaultResultReturnAnalyzer, DefaultResultReturnCodeFix>(source, "RESULT012");
        Assert.Contains(actions, a => a.Title == "Return Result.Success()");
        var failureAction = Assert.Single(actions, a => a.EquivalenceKey == "ReturnResultFailure");
        Assert.Equal("Return Result.Failure(...)", failureAction.Title);
        var operations = await failureAction.GetOperationsAsync(System.Threading.CancellationToken.None);
        var applyOp = operations.OfType<Microsoft.CodeAnalysis.CodeActions.ApplyChangesOperation>().Single();
        var changedDoc = applyOp.ChangedSolution.Projects.SelectMany(p => p.Documents).Single();
        var fixedCode = (await changedDoc.GetTextAsync()).ToString();

        Assert.Contains("return Result.Failure(Error.Failure(\"Error.Code\", \"Error description\"));", fixedCode);
        Assert.DoesNotContain("Result.Failure<", fixedCode);
        Assert.DoesNotContain("return default;", fixedCode);

        var remaining = await AnalyzerTestHelper.GetDiagnosticsAsync<DefaultResultReturnAnalyzer>(fixedCode);
        Assert.Empty(remaining);
    }

    [Fact]
    public async Task RESULT012_CodeFix_Rewrites_ExpressionBodied_Default_And_Compiles()
    {
        const string source = @"
public class TestService
{
    public EricksonLopez.Result.Result GetStatus() => default;
}";
        var fixedCode = await AnalyzerTestHelper.ApplyCodeFixAsync<DefaultResultReturnAnalyzer, DefaultResultReturnCodeFix>(source, "RESULT012");
        Assert.Contains("=> Result.Success();", fixedCode);

        var remaining = await AnalyzerTestHelper.GetDiagnosticsAsync<DefaultResultReturnAnalyzer>(fixedCode);
        Assert.Empty(remaining);
    }
}
