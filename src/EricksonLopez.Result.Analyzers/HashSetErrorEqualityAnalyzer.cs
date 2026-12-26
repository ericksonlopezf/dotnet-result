// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace EricksonLopez.Result.Analyzers;

/// <summary>
/// Reports diagnostics when <c>Error</c> collections or LINQ operations omit an explicit equality comparer.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class HashSetErrorEqualityAnalyzer : DiagnosticAnalyzer
{
    /// <summary>Gets the diagnostic identifier for this analyzer rule.</summary>
    public const string DiagnosticId = "RESULT007";

    private const string HashSetMetadataName = "HashSet`1";
    private const string DictionaryMetadataName = "Dictionary`2";
    private const string ErrorFullName = "EricksonLopez.Result.Error";

    private static readonly ImmutableHashSet<string> SourceBasedLinqMethods = ImmutableHashSet.Create(
        StringComparer.Ordinal,
        "Distinct",
        "ToHashSet",
        "ToImmutableHashSet",
        "ToFrozenSet",
        "Except",
        "Intersect",
        "Union");

    private static readonly ImmutableHashSet<string> KeyBasedLinqMethods = ImmutableHashSet.Create(
        StringComparer.Ordinal,
        "DistinctBy",
        "GroupBy",
        "ToDictionary",
        "ToImmutableDictionary",
        "ToFrozenDictionary",
        "ToLookup",
        "ExceptBy",
        "IntersectBy",
        "UnionBy");

    private static readonly DiagnosticDescriptor Rule = new(
        id: DiagnosticId,
        title: "Missing ErrorEqualityComparer.Strict in collection or LINQ deduplication",
        messageFormat: "'{0}' uses Error equality without an explicit comparer. Error.Equals is shallow (semantic fields only) and ignores TraceId and Metadata. Use ErrorEqualityComparer.Strict to prevent silent deduplication, or ErrorEqualityComparer.Default if semantic deduplication is intentional.",
        category: "Reliability",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description:
            "Error.Equals() only compares Code, Description, Type, Severity, and Retryability. " +
            "It intentionally ignores TraceId, CorrelationId, and Metadata. When errors are stored in a " +
            "HashSet<Error>, used as Dictionary keys, or processed with LINQ Distinct/GroupBy/ToHashSet, " +
            "errors with identical codes but different TraceIds will be silently deduplicated. " +
            "Pass ErrorEqualityComparer.Strict to compare all fields, or ErrorEqualityComparer.Default " +
            "if semantic deduplication is explicitly desired.",
        helpLinkUri: "https://github.com/ericksonlopezf/dotnet-result/blob/main/docs/analyzers.md#result007");

    /// <inheritdoc/>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics
        => ImmutableArray.Create(Rule);

    /// <inheritdoc/>
    public override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);

        context.RegisterOperationAction(AnalyzeObjectCreation, OperationKind.ObjectCreation);
        context.RegisterOperationAction(AnalyzeLinqInvocation, OperationKind.Invocation);
    }

    private static void AnalyzeObjectCreation(OperationAnalysisContext context)
    {
        var objectCreation = (IObjectCreationOperation)context.Operation;
        if (objectCreation.Type is not INamedTypeSymbol type)
        {
            return;
        }

        bool isHashSet = type.OriginalDefinition.MetadataName == HashSetMetadataName;
        bool isDictionary = type.OriginalDefinition.MetadataName == DictionaryMetadataName;

        if (!isHashSet && !isDictionary)
        {
            return;
        }

        if (type.TypeArguments.Length == 0 || type.TypeArguments[0].ToDisplayString() != ErrorFullName)
        {
            return;
        }

        if (!HasExplicitEqualityComparerArgument(objectCreation.Arguments))
        {
            var collectionType = isHashSet ? "HashSet<Error>" : "Dictionary<Error, ...>";
            context.ReportDiagnostic(Diagnostic.Create(Rule, objectCreation.Syntax.GetLocation(), collectionType));
        }
    }

    private static void AnalyzeLinqInvocation(OperationAnalysisContext context)
    {
        var invocation = (IInvocationOperation)context.Operation;
        var method = invocation.TargetMethod;

        // Also check ImmutableHashSet.Create<Error> / ImmutableDictionary.Create<Error, TValue>
        if (GetImmutableCollectionCreateLabelWithoutComparer(invocation, method) is { } immutableLabel)
        {
            context.ReportDiagnostic(Diagnostic.Create(Rule, invocation.Syntax.GetLocation(), immutableLabel));
        }

        bool isSourceBased = SourceBasedLinqMethods.Contains(method.Name);
        bool isKeyBased = KeyBasedLinqMethods.Contains(method.Name);

        if (!isSourceBased && !isKeyBased)
        {
            return;
        }

        var containingNs = method.ContainingNamespace?.ToDisplayString();
        if (containingNs != "System.Linq" &&
            containingNs != "System.Collections.Immutable" &&
            containingNs != "System.Collections.Frozen")
        {
            return;
        }

        if (method.TypeArguments.Length == 0)
        {
            return;
        }

        ITypeSymbol? comparedKeyType;
        if (isSourceBased)
        {
            comparedKeyType = method.TypeArguments[0];
        }
        else
        {
            comparedKeyType = ResolveKeyTypeForKeyBasedMethod(method);
        }

        if (comparedKeyType?.ToDisplayString() != ErrorFullName)
        {
            return;
        }

        if (!HasExplicitEqualityComparerArgument(invocation.Arguments))
        {
            context.ReportDiagnostic(Diagnostic.Create(Rule, invocation.Syntax.GetLocation(), $"{method.Name}<Error>"));
        }
    }

    private static ITypeSymbol? ResolveKeyTypeForKeyBasedMethod(IMethodSymbol method)
    {
        // Look for keySelector parameter (Func<TSource, TKey>): its return type is unambiguously TKey.
        foreach (var param in method.Parameters)
        {
            if (param.Name == "keySelector" &&
                param.Type is INamedTypeSymbol { Arity: 2 } funcType)
            {
                return funcType.TypeArguments[1];
            }
        }

        // .NET 8+ ToDictionary<TKey, TValue>(IEnumerable<KeyValuePair<TKey, TValue>>, IEqualityComparer<TKey>?)
        // or ToFrozenDictionary<TKey, TValue>(IEnumerable<KeyValuePair<TKey, TValue>>, ...) has TKey at TypeArguments[0]!
        if (method.TypeArguments.Length == 2 &&
            (method.Name == "ToDictionary" || method.Name == "ToImmutableDictionary" || method.Name == "ToFrozenDictionary"))
        {
            return method.TypeArguments[0];
        }

        return null;
    }

    private static string? GetImmutableCollectionCreateLabelWithoutComparer(
        IInvocationOperation invocation,
        IMethodSymbol method)
    {
        if ((method.Name != "Create" && method.Name != "CreateRange" && method.Name != "CreateBuilder") ||
            method.ContainingNamespace?.ToDisplayString() != "System.Collections.Immutable" ||
            method.TypeArguments.Length == 0 ||
            method.TypeArguments[0].ToDisplayString() != ErrorFullName)
        {
            return null;
        }

        var typeName = method.ContainingType?.Name;
        if (typeName != "ImmutableHashSet" && typeName != "ImmutableDictionary")
        {
            return null;
        }

        if (HasExplicitEqualityComparerArgument(invocation.Arguments))
        {
            return null;
        }

        return $"{typeName}.{method.Name}<Error>";
    }

    private static bool HasExplicitEqualityComparerArgument(ImmutableArray<IArgumentOperation> arguments)
    {
        return arguments.Any(static arg =>
            arg.Parameter?.Type is INamedTypeSymbol paramType &&
            paramType.OriginalDefinition.MetadataName == "IEqualityComparer`1" &&
            arg.ArgumentKind == ArgumentKind.Explicit &&
            (!arg.Value.ConstantValue.HasValue || arg.Value.ConstantValue.Value is not null));
    }
}
