// Copyright © Erickson Lopez. MIT License.
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace EricksonLopez.Result.Analyzers;

/// <summary>
/// Represents a Roslyn diagnostic analyzer that reports an error when the return value of
/// an <c>ErrorBuilder</c> fluent mutation method is discarded.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ErrorBuilderDiscardedReturnAnalyzer : DiagnosticAnalyzer
{
    /// <summary>Gets the diagnostic identifier for this analyzer rule.</summary>
    public const string DiagnosticId = "RESULT003";

    private const string ErrorBuilderFullName = "EricksonLopez.Result.ErrorBuilder";

    private static readonly DiagnosticDescriptor Rule = new(
        id: DiagnosticId,
        title: "ErrorBuilder method return value is discarded",
        messageFormat: "Return value of ErrorBuilder.{0}() is discarded, the new copy with the change is lost; assign the result or chain the call",
        category: "Usage",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "ErrorBuilder is a readonly struct with copy-on-write semantics. Its fluent methods return a new copy with the requested change and do not mutate the original. If the return value is not captured, the change is silently lost.",
        helpLinkUri: "https://github.com/ericksonlopezf/dotnet-result/blob/main/docs/analyzers.md#result003");

    /// <inheritdoc/>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics
        => ImmutableArray.Create(Rule);

    /// <inheritdoc/>
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterOperationAction(AnalyzeInvocation, OperationKind.Invocation);
    }

    private static void AnalyzeInvocation(OperationAnalysisContext context)
    {
        var invocation = (IInvocationOperation)context.Operation;
        var method = invocation.TargetMethod;

        if (method.ContainingType?.ToDisplayString() != ErrorBuilderFullName)
        {
            return;
        }

        // Catch every copy-on-write fluent method on ErrorBuilder (With*, RemoveMetadata, ClearMetadata, etc.)
        if (method.ReturnsVoid || method.ReturnType?.ToDisplayString() != ErrorBuilderFullName)
        {
            return;
        }

        var parent = invocation.Parent;
        if (parent is IConditionalAccessOperation conditionalAccess &&
            ReferenceEquals(conditionalAccess.WhenNotNull, invocation))
        {
            parent = conditionalAccess.Parent;
        }

        bool isDiscarded = false;
        if (parent is IExpressionStatementOperation)
        {
            isDiscarded = true;
        }
        else if (parent is IAssignmentOperation { Target: IDiscardOperation })
        {
            isDiscarded = true;
        }
        else if (parent is IVariableInitializerOperation { Parent: IVariableDeclaratorOperation { Symbol.Name: "_" } })
        {
            isDiscarded = true;
        }

        if (isDiscarded)
        {
            var locationSyntax = invocation.Parent is IConditionalAccessOperation ca ? ca.Syntax : invocation.Syntax;
            context.ReportDiagnostic(Diagnostic.Create(Rule, locationSyntax.GetLocation(), method.Name));
        }
    }
}
