// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace EricksonLopez.Result.Analyzers;

/// <summary>
/// Represents a Roslyn diagnostic analyzer (RESULT012) that warns when <c>default</c>, <c>default(Result)</c>,
/// or parameterless <c>new Result()</c> is returned from a member returning <c>Result</c> or <c>Result&lt;T&gt;</c>.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class DefaultResultReturnAnalyzer : DiagnosticAnalyzer
{
    /// <summary>Gets the diagnostic identifier for this analyzer rule.</summary>
    public const string DiagnosticId = "RESULT012";

    private static readonly DiagnosticDescriptor Rule = new(
        id: DiagnosticId,
        title: "Avoid returning default(Result) or default(Result<T>)",
        messageFormat: "Returning default produces an uninitialized Result state. Return Result.Success(...) or Result.Failure(...) instead.",
        category: "Usage",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "An uninitialized Result struct evaluates to false and will throw InvalidOperationException when accessed by monadic operators. Always return an explicit Result.Success() or Result.Failure().",
        helpLinkUri: "https://github.com/ericksonlopezf/dotnet-result/blob/main/docs/analyzers.md#result012");

    /// <inheritdoc/>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics
        => ImmutableArray.Create(Rule);

    /// <inheritdoc/>
    public override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);

        context.RegisterOperationAction(AnalyzeReturn, OperationKind.Return);
    }

    private static void AnalyzeReturn(OperationAnalysisContext context)
    {
        var returnOperation = (IReturnOperation)context.Operation;
        if (returnOperation.ReturnedValue is null)
        {
            return;
        }

        var returnType = returnOperation.ReturnedValue.Type;
        if (returnType is null || !IsCanonicalResultType(returnType))
        {
            return;
        }

        // Do not flag internal factory/conversion implementations inside Result / Result<T> itself.
        if (context.ContainingSymbol?.ContainingType is INamedTypeSymbol containingType &&
            IsCanonicalResultType(containingType))
        {
            return;
        }

        CheckReturnedExpression(context, returnOperation, returnOperation.ReturnedValue, isTopLevelReturn: true);
    }

    private static void CheckReturnedExpression(
        OperationAnalysisContext context,
        IReturnOperation returnOperation,
        IOperation? valueOp,
        bool isTopLevelReturn)
    {
        if (valueOp is null)
        {
            return;
        }

        var unwrapped = valueOp;
        while (unwrapped is IConversionOperation conversion)
        {
            unwrapped = conversion.Operand;
        }

        if (IsUninitializedResultValueOperation(unwrapped))
        {
            var location = isTopLevelReturn
                ? returnOperation.Syntax.GetLocation()
                : unwrapped.Syntax.GetLocation();
            context.ReportDiagnostic(Diagnostic.Create(Rule, location));
        }
        else if (unwrapped is IConditionalOperation conditional)
        {
            CheckReturnedExpression(context, returnOperation, conditional.WhenTrue, isTopLevelReturn: false);
            CheckReturnedExpression(context, returnOperation, conditional.WhenFalse, isTopLevelReturn: false);
        }
        else if (unwrapped is ISwitchExpressionOperation switchExpr)
        {
            foreach (var arm in switchExpr.Arms)
            {
                CheckReturnedExpression(context, returnOperation, arm.Value, isTopLevelReturn: false);
            }
        }
    }

    private static bool IsUninitializedResultValueOperation(IOperation operation)
    {
        if (operation is IDefaultValueOperation)
        {
            return true;
        }

        if (operation is IObjectCreationOperation creation &&
            (creation.Constructor is null || creation.Constructor.Parameters.Length == 0) &&
            creation.Initializer is null &&
            creation.Type is not null &&
            IsCanonicalResultType(creation.Type))
        {
            return true;
        }

        return false;
    }

    private static bool IsCanonicalResultType(ITypeSymbol type)
    {
        if (type is not INamedTypeSymbol named || !string.Equals(named.Name, "Result", StringComparison.Ordinal))
        {
            return false;
        }

        var ns = named.ContainingNamespace?.ToDisplayString();
        return (string.Equals(ns, "EricksonLopez.Result", StringComparison.Ordinal) && (named.Arity == 0 || named.Arity == 1))
            || (string.Equals(ns, "EricksonLopez.Result.Generic", StringComparison.Ordinal) && named.Arity == 2);
    }
}
