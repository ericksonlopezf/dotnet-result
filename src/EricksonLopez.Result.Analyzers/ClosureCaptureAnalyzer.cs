// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace EricksonLopez.Result.Analyzers;

/// <summary>
/// Represents a Roslyn diagnostic analyzer that warns when lambda arguments to
/// <c>Result</c>, <c>Result&lt;T&gt;</c>, <c>Result&lt;T, TError&gt;</c>, <c>Maybe&lt;T&gt;</c>,
/// or async <c>Task</c>/<c>ValueTask</c> pipeline operators capture local variables, parameters,
/// or <c>this</c> from the enclosing scope, causing a heap-allocated closure.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ClosureCaptureAnalyzer : DiagnosticAnalyzer
{
    /// <summary>Gets the diagnostic identifier for this analyzer rule.</summary>
    public const string DiagnosticId = "RESULT004";

    private static readonly ImmutableHashSet<string> ResultTrackedMethods = ImmutableHashSet.Create(
        StringComparer.Ordinal,
        "Map",
        "Bind",
        "TapOnSuccess",
        "TapOnFailure",
        "Ensure",
        "MapError",
        "Inspect",
        "Match",
        "Execute",
        "MapFailure",
        "Recover",
        "Try",
        "ValidateAll",
        "GetValueOrFallback");

    private static readonly ImmutableHashSet<string> MaybeTrackedMethods = ImmutableHashSet.Create(
        StringComparer.Ordinal,
        "Map",
        "MapOptional",
        "Bind",
        "Match",
        "ToResult");

    private static readonly DiagnosticDescriptor Rule = new(
        id: DiagnosticId,
        title: "Lambda captures locals — use the TState overload to avoid closure allocation",
        messageFormat: "Lambda in {0}() captures {1} local variable(s) ({2}); use the {0}(TState, ...) overload to avoid the allocation",
        category: "Performance",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description:
            "Result<T> methods (Map, Bind, TapOnSuccess, TapOnFailure, Ensure, MapError, Inspect) provide " +
            "TState overloads that accept an additional state parameter, eliminating the need for a closure " +
            "delegate. When a lambda captures local variables or 'this' from the enclosing scope, the JIT " +
            "allocates a closure object on every invocation. Pass captured values as the TState parameter " +
            "instead. Example: change 'result.Map(x => Process(id, x))' to 'result.Map(id, (i, x) => Process(i, x))'. " +
            "For 'this' captures, pass the relevant member or 'this' as state: 'result.Map(this, (self, x) => self.Process(x))'.",
        helpLinkUri: "https://github.com/ericksonlopezf/dotnet-result/blob/main/docs/analyzers.md#result004");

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

        if (!IsTrackedPipelineMethod(method))
        {
            return;
        }

        var allCapturedNames = new List<string>();
        var seenAcrossArguments = new HashSet<string>(StringComparer.Ordinal);
        foreach (var arg in invocation.Arguments)
        {
            var capturedNames = GetCapturedNames(arg.Value, context.CancellationToken);
            foreach (var name in capturedNames)
            {
                if (seenAcrossArguments.Add(name))
                {
                    allCapturedNames.Add(name);
                }
            }
        }

        if (allCapturedNames.Count == 0)
        {
            return;
        }

        var diagnostic = Diagnostic.Create(
            Rule,
            invocation.Syntax.GetLocation(),
            method.Name,
            allCapturedNames.Count,
            string.Join(", ", allCapturedNames));

        context.ReportDiagnostic(diagnostic);
    }

    internal static bool IsTrackedPipelineMethod(IMethodSymbol method)
    {
        var containingType = method.ContainingType;
        if (containingType is null)
        {
            return false;
        }

        var ns = containingType.ContainingNamespace?.ToDisplayString();
        var metadataName = containingType.OriginalDefinition.MetadataName;

        if (ns == "EricksonLopez.Result")
        {
            if (!ResultTrackedMethods.Contains(method.Name))
            {
                return false;
            }

            return metadataName is "Result" or "Result`1" or "ResultSyncExtensions" or "ResultExtensions";
        }

        if (ns == "EricksonLopez.Result.Generic")
        {
            return metadataName == "Result`2" && ResultTrackedMethods.Contains(method.Name);
        }

        if (ns == "EricksonLopez.Result.Maybe")
        {
            return metadataName is "Maybe`1" or "MaybeExtensions"
                && MaybeTrackedMethods.Contains(method.Name);
        }

        return false;
    }

    /// <summary>
    /// Returns the distinct names of local variables, parameters, and <c>this</c> captured by a lambda or anonymous
    /// method expression. Returns an empty list for non-lambda or <c>static</c> operations.
    /// </summary>
    internal static List<string> GetCapturedNames(IOperation operation, CancellationToken ct)
    {
        var result = new List<string>();
        CollectCapturedNamesRecursive(operation, result);
        return result;
    }

    private static void CollectCapturedNamesRecursive(IOperation operation, List<string> result)
    {
        if (operation.Syntax is not AnonymousFunctionExpressionSyntax anonFunc)
        {
            foreach (var child in operation.ChildOperations)
            {
                CollectCapturedNamesRecursive(child, result);
            }

            return;
        }

        if (anonFunc.Modifiers.Any(SyntaxKind.StaticKeyword))
        {
            return;
        }

        var semanticModel = operation.SemanticModel;
        if (semanticModel is null)
        {
            return;
        }

        var dataFlow = semanticModel.AnalyzeDataFlow(anonFunc);
        if (dataFlow is null || !dataFlow.Succeeded)
        {
            return;
        }

        var declaredInside = new HashSet<ISymbol>(dataFlow.VariablesDeclared, SymbolEqualityComparer.Default);
        var seenLocals = new HashSet<string>(StringComparer.Ordinal);
        bool capturesThis = false;

        foreach (var sym in dataFlow.ReadInside.Concat(dataFlow.WrittenInside))
        {
            if (declaredInside.Contains(sym) || sym is ILocalSymbol { IsConst: true })
            {
                continue;
            }

            if (sym is IParameterSymbol { IsThis: true })
            {
                capturesThis = true;
            }
            else if (seenLocals.Add(sym.Name))
            {
                result.Add(sym.Name);
            }
        }

        if (capturesThis)
        {
            result.Add("this");
        }
    }
}
