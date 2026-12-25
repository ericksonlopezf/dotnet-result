// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace EricksonLopez.Result.Analyzers;

/// <summary>
/// Represents a Roslyn diagnostic analyzer (RESULT013) that warns when <c>Result</c>
/// is used directly in a boolean condition context (e.g. <c>if (result)</c>, <c>result ? a : b</c>, <c>while (result)</c>).
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class BoolOperatorUsageAnalyzer : DiagnosticAnalyzer
{
    /// <summary>Gets the diagnostic identifier for this analyzer rule.</summary>
    public const string DiagnosticId = "RESULT013";

    private static readonly DiagnosticDescriptor Rule = new(
        id: DiagnosticId,
        title: "Avoid implicit bool conversion of Result in condition contexts",
        messageFormat: "Using '{0}' directly as a condition relies on implicit boolean conversion where uninitialized results evaluate to false. Use '{0}.IsSuccess' or '{0}.IsFailure' instead.",
        category: "Usage",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "An uninitialized Result struct evaluates to false via operator true and will silently behave as failure in if/conditional expressions. Explicitly check IsSuccess or IsFailure instead.",
        helpLinkUri: "https://github.com/ericksonlopezf/dotnet-result/blob/main/docs/analyzers.md#result013");

    /// <inheritdoc/>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics
        => ImmutableArray.Create(Rule);

    /// <inheritdoc/>
    public override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);

        context.RegisterSyntaxNodeAction(AnalyzeIfStatement, SyntaxKind.IfStatement);
        context.RegisterSyntaxNodeAction(AnalyzeConditionalExpression, SyntaxKind.ConditionalExpression);
        context.RegisterSyntaxNodeAction(AnalyzeWhileStatement, SyntaxKind.WhileStatement);
        context.RegisterSyntaxNodeAction(AnalyzeDoStatement, SyntaxKind.DoStatement);
        context.RegisterSyntaxNodeAction(AnalyzeForStatement, SyntaxKind.ForStatement);
    }

    private static void AnalyzeIfStatement(SyntaxNodeAnalysisContext context)
    {
        var ifStatement = (IfStatementSyntax)context.Node;
        CheckCondition(context, ifStatement.Condition);
    }

    private static void AnalyzeConditionalExpression(SyntaxNodeAnalysisContext context)
    {
        var conditional = (ConditionalExpressionSyntax)context.Node;
        CheckCondition(context, conditional.Condition);
    }

    private static void AnalyzeWhileStatement(SyntaxNodeAnalysisContext context)
    {
        var whileStatement = (WhileStatementSyntax)context.Node;
        CheckCondition(context, whileStatement.Condition);
    }

    private static void AnalyzeDoStatement(SyntaxNodeAnalysisContext context)
    {
        var doStatement = (DoStatementSyntax)context.Node;
        CheckCondition(context, doStatement.Condition);
    }

    private static void AnalyzeForStatement(SyntaxNodeAnalysisContext context)
    {
        var forStatement = (ForStatementSyntax)context.Node;
        if (forStatement.Condition is not null)
        {
            CheckCondition(context, forStatement.Condition);
        }
    }

    private static void CheckCondition(SyntaxNodeAnalysisContext context, ExpressionSyntax condition)
    {
        var unwrapped = UnwrapParentheses(condition);

        if (unwrapped is PrefixUnaryExpressionSyntax prefix && prefix.IsKind(SyntaxKind.LogicalNotExpression))
        {
            CheckCondition(context, prefix.Operand);
            return;
        }

        if (unwrapped is BinaryExpressionSyntax binary &&
            (binary.IsKind(SyntaxKind.LogicalAndExpression) || binary.IsKind(SyntaxKind.LogicalOrExpression)))
        {
            CheckCondition(context, binary.Left);
            CheckCondition(context, binary.Right);
            return;
        }

        var typeInfo = context.SemanticModel.GetTypeInfo(unwrapped, context.CancellationToken);
        var type = typeInfo.Type;
        if (type == null || !IsCanonicalResultType(type))
        {
            return;
        }

        // Defer to RESULT014 when the expression is directly default(Result) / new Result() / (Result)default(Result<T>)
        // so users do not receive duplicate RESULT013 + RESULT014 diagnostics on the exact same literal expression.
        if (IsDirectDefaultResultExpression(unwrapped, context.SemanticModel))
        {
            return;
        }

        var diagnostic = Diagnostic.Create(Rule, unwrapped.GetLocation(), unwrapped.ToString());
        context.ReportDiagnostic(diagnostic);
    }

    private static bool IsDirectDefaultResultExpression(ExpressionSyntax expr, SemanticModel semanticModel)
    {
        var inner = UnwrapParentheses(expr);
        if (inner is CastExpressionSyntax cast)
        {
            inner = UnwrapParentheses(cast.Expression);
        }

        if (inner is LiteralExpressionSyntax lit && lit.IsKind(SyntaxKind.DefaultLiteralExpression))
        {
            return true;
        }

        if (inner is DefaultExpressionSyntax)
        {
            return true;
        }

        if (inner is ObjectCreationExpressionSyntax objCreate &&
            (objCreate.ArgumentList is null || objCreate.ArgumentList.Arguments.Count == 0) &&
            objCreate.Initializer is null)
        {
            var t = semanticModel.GetTypeInfo(objCreate).Type;
            return t is not null && IsCanonicalResultType(t);
        }

        if (inner is ImplicitObjectCreationExpressionSyntax implicitCreate &&
            implicitCreate.ArgumentList.Arguments.Count == 0 &&
            implicitCreate.Initializer is null)
        {
            return true;
        }

        return false;
    }

    private static ExpressionSyntax UnwrapParentheses(ExpressionSyntax expression)
    {
        while (expression is ParenthesizedExpressionSyntax parenthesized)
        {
            expression = parenthesized.Expression;
        }

        return expression;
    }

    private static bool IsCanonicalResultType(ITypeSymbol type)
    {
        if (type is not INamedTypeSymbol named || !string.Equals(named.Name, "Result", StringComparison.Ordinal))
        {
            return false;
        }

        return string.Equals(named.ContainingNamespace?.ToDisplayString(), "EricksonLopez.Result", StringComparison.Ordinal) &&
               (named.Arity == 0 || named.Arity == 1);
    }
}
