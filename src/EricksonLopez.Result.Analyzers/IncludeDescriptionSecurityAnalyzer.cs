// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace EricksonLopez.Result.Analyzers;

/// <summary>
/// Represents a Roslyn diagnostic analyzer (RESULT009) that warns when <c>ResultHttpOptions.IncludeDescription</c>
/// is set directly to <see langword="true"/> without an environment guard, which may expose
/// internal error descriptions (including exception messages, file paths, or PII) in HTTP
/// ProblemDetails responses in production environments.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class IncludeDescriptionSecurityAnalyzer : DiagnosticAnalyzer
{
    /// <summary>Gets the diagnostic identifier for this analyzer rule.</summary>
    public const string DiagnosticId = "RESULT009";

    private const string ResultHttpOptionsTypeName = "EricksonLopez.Result.AspNetCore.ResultHttpOptions";
    private const string IncludeDescriptionPropertyName = "IncludeDescription";

    private static readonly DiagnosticDescriptor Rule = new(
        id: DiagnosticId,
        title: "ResultHttpOptions.IncludeDescription set to true without environment guard",
        messageFormat: "Setting 'IncludeDescription = true' unconditionally may expose internal error descriptions " +
                       "(exception messages, paths, PII) in HTTP ProblemDetails responses in production. " +
                       "Use 'options.IncludeDescriptionInDevelopment(env)' or 'options.IncludeDescription = env.IsDevelopment()' instead.",
        category: "Security",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "ResultHttpOptions.IncludeDescription = true causes error descriptions to be included in " +
                     "the HTTP ProblemDetails body in all environments, including production. " +
                     "This can expose sensitive data such as exception messages, file system paths, " +
                     "database connection strings, and PII. " +
                     "Use IncludeDescriptionInDevelopment(env) to safely restrict exposure to development only.",
        helpLinkUri: "https://github.com/ericksonlopezf/dotnet-result/blob/main/docs/analyzers.md#result009");

    /// <inheritdoc/>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics
        => ImmutableArray.Create(Rule);

    /// <inheritdoc/>
    public override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);

        context.RegisterOperationAction(AnalyzeSimpleAssignment, OperationKind.SimpleAssignment);
    }

    private static void AnalyzeSimpleAssignment(OperationAnalysisContext context)
    {
        var assignment = (ISimpleAssignmentOperation)context.Operation;

        if (assignment.Target is not IPropertyReferenceOperation propRef)
        {
            return;
        }

        if (!string.Equals(propRef.Property.Name, IncludeDescriptionPropertyName, StringComparison.Ordinal) ||
            propRef.Property.ContainingType.ToDisplayString() != ResultHttpOptionsTypeName)
        {
            return;
        }

        if (assignment.Value.ConstantValue is not { HasValue: true, Value: true })
        {
            return;
        }

        if (IsProtectedByDevelopmentGuard(assignment))
        {
            return;
        }

        var diagnostic = Diagnostic.Create(Rule, assignment.Syntax.GetLocation());
        context.ReportDiagnostic(diagnostic);
    }

    private static bool IsProtectedByDevelopmentGuard(IOperation operation)
    {
        IOperation? child = operation;
        for (var current = operation.Parent; current != null; child = current, current = current.Parent)
        {
            if (current is IConditionalOperation conditional)
            {
                bool inTrueBranch = IsDescendantOrEqual(child, conditional.WhenTrue);
                bool inFalseBranch = IsDescendantOrEqual(child, conditional.WhenFalse);

                if (inTrueBranch && IsDevelopmentCondition(conditional.Condition, expectedTruth: true))
                {
                    return true;
                }

                if (inFalseBranch && IsDevelopmentCondition(conditional.Condition, expectedTruth: false))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static bool IsDescendantOrEqual(IOperation candidate, IOperation? branchRoot)
    {
        if (branchRoot is null)
        {
            return false;
        }

        for (IOperation? cur = candidate; cur != null; cur = cur.Parent)
        {
            if (ReferenceEquals(cur, branchRoot))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsDevelopmentCondition(IOperation condition, bool expectedTruth)
    {
        while (condition is IConversionOperation conv)
        {
            condition = conv.Operand;
        }

        if (condition is IUnaryOperation { OperatorKind: UnaryOperatorKind.Not } unaryNot)
        {
            return IsDevelopmentCondition(unaryNot.Operand, !expectedTruth);
        }

        if (expectedTruth && condition is IBinaryOperation { OperatorKind: BinaryOperatorKind.ConditionalAnd } andOp)
        {
            return IsDevelopmentCondition(andOp.LeftOperand, true) || IsDevelopmentCondition(andOp.RightOperand, true);
        }

        if (!expectedTruth && condition is IBinaryOperation { OperatorKind: BinaryOperatorKind.ConditionalOr } orOp)
        {
            return IsDevelopmentCondition(orOp.LeftOperand, false) || IsDevelopmentCondition(orOp.RightOperand, false);
        }

        if (expectedTruth && condition is IInvocationOperation invocation)
        {
            var methodName = invocation.TargetMethod.Name;
            if (string.Equals(methodName, "IsDevelopment", StringComparison.Ordinal))
            {
                return true;
            }

            if (string.Equals(methodName, "IsEnvironment", StringComparison.Ordinal))
            {
                foreach (var arg in invocation.Arguments)
                {
                    if (arg.Value.ConstantValue is { HasValue: true, Value: string envName } &&
                        string.Equals(envName, "Development", StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }
}
