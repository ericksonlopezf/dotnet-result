// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace EricksonLopez.Result.Analyzers;

/// <summary>
/// Represents a Roslyn diagnostic analyzer (RESULT010) that warns when <c>Exception.Message</c>,
/// <c>Exception.ToString()</c>, or interpolated/concatenated exception instances are exposed
/// inside the <c>errorFactory</c> delegate of <c>AddResultExceptionBehavior</c> or <c>ResultExceptionBehavior</c>.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ResultExceptionBehaviorMessageAnalyzer : DiagnosticAnalyzer
{
    /// <summary>Gets the diagnostic identifier for this analyzer rule.</summary>
    public const string DiagnosticId = "RESULT010";

    private const string ExtensionClassName = "ResultMediatRExtensions";
    private const string MethodName = "AddResultExceptionBehavior";
    private const string BehaviorClassName = "ResultExceptionBehavior";

    private static readonly DiagnosticDescriptor Rule = new(
        id: DiagnosticId,
        title: "Avoid using Exception.Message in ResultExceptionBehavior",
        messageFormat: "Using Exception.Message in errorFactory may expose sensitive internal details (connection strings, paths) in production. Use a static message or sanitize the exception.",
        category: "Security",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Directly exposing Exception.Message into the Result Error description can leak PII or internal system details if returned via HTTP responses. Use a safe static description instead.",
        helpLinkUri: "https://github.com/ericksonlopezf/dotnet-result/blob/main/docs/analyzers.md#result010");

    /// <inheritdoc/>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics
        => ImmutableArray.Create(Rule);

    /// <inheritdoc/>
    public override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);

        context.RegisterOperationAction(AnalyzeInvocation, OperationKind.Invocation);
        context.RegisterOperationAction(AnalyzeObjectCreation, OperationKind.ObjectCreation);
    }

    private static void AnalyzeInvocation(OperationAnalysisContext context)
    {
        var invocation = (IInvocationOperation)context.Operation;
        var method = invocation.TargetMethod;

        if (!string.Equals(method.Name, MethodName, StringComparison.Ordinal) ||
            !string.Equals(method.ContainingType.Name, ExtensionClassName, StringComparison.Ordinal))
        {
            return;
        }

        InspectArgumentsForErrorFactory(context, invocation.Arguments);
    }

    private static void AnalyzeObjectCreation(OperationAnalysisContext context)
    {
        var creation = (IObjectCreationOperation)context.Operation;
        if (creation.Type is not INamedTypeSymbol namedType ||
            !string.Equals(namedType.Name, BehaviorClassName, StringComparison.Ordinal))
        {
            return;
        }

        InspectArgumentsForErrorFactory(context, creation.Arguments);
    }

    private static void InspectArgumentsForErrorFactory(
        OperationAnalysisContext context,
        ImmutableArray<IArgumentOperation> arguments)
    {
        foreach (var arg in arguments)
        {
            if (arg.Parameter is null ||
                !string.Equals(arg.Parameter.Name, "errorFactory", StringComparison.Ordinal) ||
                arg.ArgumentKind != ArgumentKind.Explicit)
            {
                continue;
            }

            if (ContainsExceptionDisclosure(arg.Value, context.Compilation, context.CancellationToken))
            {
                context.ReportDiagnostic(Diagnostic.Create(Rule, arg.Syntax.GetLocation()));
            }
        }
    }

    private static bool ContainsExceptionDisclosure(
        IOperation rootOperation,
        Compilation compilation,
        System.Threading.CancellationToken cancellationToken)
    {
        var walker = new ExceptionMessageWalker(compilation, cancellationToken);
        walker.Visit(rootOperation);
        return walker.FoundExceptionMessage;
    }

    private sealed class ExceptionMessageWalker : OperationWalker
    {
        private readonly Compilation _compilation;
        private readonly System.Threading.CancellationToken _cancellationToken;

        public ExceptionMessageWalker(Compilation compilation, System.Threading.CancellationToken cancellationToken)
        {
            _compilation = compilation;
            _cancellationToken = cancellationToken;
        }

        public bool FoundExceptionMessage { get; private set; }

        public override void VisitPropertyReference(IPropertyReferenceOperation operation)
        {
            if ((string.Equals(operation.Property.Name, "Message", StringComparison.Ordinal) ||
                 string.Equals(operation.Property.Name, "StackTrace", StringComparison.Ordinal)) &&
                IsOrDerivesFromException(operation.Property.ContainingType))
            {
                FoundExceptionMessage = true;
            }

            base.VisitPropertyReference(operation);
        }

        public override void VisitInvocation(IInvocationOperation operation)
        {
            if (string.Equals(operation.TargetMethod.Name, "ToString", StringComparison.Ordinal) &&
                operation.TargetMethod.Parameters.Length == 0 &&
                IsOrDerivesFromException(operation.Instance?.Type))
            {
                FoundExceptionMessage = true;
            }

            base.VisitInvocation(operation);
        }

        public override void VisitInterpolation(IInterpolationOperation operation)
        {
            var expr = UnwrapConversion(operation.Expression);
            if (IsOrDerivesFromException(expr.Type))
            {
                FoundExceptionMessage = true;
            }

            base.VisitInterpolation(operation);
        }

        public override void VisitBinaryOperator(IBinaryOperation operation)
        {
            if (operation.OperatorKind == BinaryOperatorKind.Add &&
                operation.Type?.SpecialType == SpecialType.System_String)
            {
                var left = UnwrapConversion(operation.LeftOperand);
                var right = UnwrapConversion(operation.RightOperand);
                if (IsOrDerivesFromException(left.Type) || IsOrDerivesFromException(right.Type))
                {
                    FoundExceptionMessage = true;
                }
            }

            base.VisitBinaryOperator(operation);
        }

        public override void VisitMethodReference(IMethodReferenceOperation operation)
        {
            foreach (var syntaxRef in operation.Method.DeclaringSyntaxReferences)
            {
                var syntax = syntaxRef.GetSyntax(_cancellationToken);
                if (_compilation.ContainsSyntaxTree(syntax.SyntaxTree))
                {
                    var model = _compilation.GetSemanticModel(syntax.SyntaxTree);
                    var methodOp = model.GetOperation(syntax, _cancellationToken);
                    if (methodOp is not null)
                    {
                        Visit(methodOp);
                    }
                }
            }

            base.VisitMethodReference(operation);
        }

        private static IOperation UnwrapConversion(IOperation op)
        {
            while (op is IConversionOperation conv)
            {
                op = conv.Operand;
            }

            return op;
        }

        private static bool IsOrDerivesFromException(ITypeSymbol? type)
        {
            for (var current = type as INamedTypeSymbol; current != null; current = current.BaseType)
            {
                if (string.Equals(current.Name, "Exception", StringComparison.Ordinal) &&
                    string.Equals(current.ContainingNamespace?.ToDisplayString(), "System", StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
