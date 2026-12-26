// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace EricksonLopez.Result.Analyzers;

/// <summary>
/// Represents a Roslyn diagnostic analyzer that warns when <c>Result&lt;T&gt;</c> (directly or wrapped
/// in <c>Task&lt;Result&lt;T&gt;&gt;</c> / <c>ValueTask&lt;Result&lt;T&gt;&gt;</c>) uses a struct payload
/// causing the total <c>Result&lt;T&gt;</c> envelope size to exceed 32 bytes.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class LargeResultValueAnalyzer : DiagnosticAnalyzer
{
    /// <summary>Gets the diagnostic identifier for this analyzer rule.</summary>
    public const string DiagnosticId = "RESULT001";

    private const int MaxRecommendedResultEnvelopeSize = 32;
    private const string ResultOfTMetadataName = "Result`1";
    private const string ResultNamespace = "EricksonLopez.Result";
    private const string InlineArrayAttributeFullName = "System.Runtime.CompilerServices.InlineArrayAttribute";

    private static readonly DiagnosticDescriptor Rule = new(
        id: DiagnosticId,
        title: "Result<T> value type is excessively large",
        messageFormat: "Result<{0}> has an estimated envelope size of {1}+ bytes. Structs larger than 32 bytes cause noticeable copying in Result pipeline operations (Map, Bind, Tap, etc.) because Result<T> is a readonly struct that copies TValue on every call. Consider using a class or a smaller struct.",
        category: "Performance",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Result<T> is a readonly struct that copies TValue plus its Error reference and state byte on every pipeline operation. When TValue causes the total Result<T> size to exceed 32 bytes, pass-by-value copying overhead becomes significant in hot-path code. Common 16-byte structs like decimal, Guid, and DateTimeOffset fit within the 32-byte Result<T> envelope and do NOT trigger this warning. Consider wrapping larger value types in a class.",
        helpLinkUri: "https://github.com/ericksonlopezf/dotnet-result/blob/main/docs/analyzers.md#result001");

    /// <inheritdoc/>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics
        => ImmutableArray.Create(Rule);

    /// <inheritdoc/>
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterSymbolAction(AnalyzeSymbol, SymbolKind.Method, SymbolKind.Property, SymbolKind.Field);
    }

    private static void AnalyzeSymbol(SymbolAnalysisContext context)
    {
        switch (context.Symbol)
        {
            case IMethodSymbol method:
                // Property accessors are already covered by SymbolKind.Property; skip them to avoid triple-reporting.
                if (method.MethodKind is MethodKind.PropertyGet or MethodKind.PropertySet)
                {
                    return;
                }

                CheckType(method.ReturnType, method.Locations, context);
                foreach (var param in method.Parameters)
                {
                    CheckType(param.Type, param.Locations, context);
                }
                break;

            case IPropertySymbol property:
                CheckType(property.Type, property.Locations, context);
                foreach (var param in property.Parameters)
                {
                    CheckType(param.Type, param.Locations, context);
                }
                break;

            case IFieldSymbol field:
                if (field.IsImplicitlyDeclared)
                {
                    return;
                }

                CheckType(field.Type, field.Locations, context);
                break;
        }
    }

    private static void CheckType(ITypeSymbol type, ImmutableArray<Location> locations, SymbolAnalysisContext context)
    {
        if (locations.IsDefaultOrEmpty)
        {
            return;
        }

        var unwrapped = UnwrapAsyncWrapper(type);
        if (unwrapped is not INamedTypeSymbol namedType)
        {
            return;
        }

        if (namedType.OriginalDefinition.MetadataName != ResultOfTMetadataName ||
            namedType.OriginalDefinition.ContainingNamespace.ToDisplayString() != ResultNamespace)
        {
            return;
        }

        var valueType = namedType.TypeArguments[0];
        if (valueType is not INamedTypeSymbol valueNamedType || !valueNamedType.IsValueType)
        {
            return;
        }

        var visited = new HashSet<ITypeSymbol>(SymbolEqualityComparer.Default);
        var (payloadSize, payloadAlignment) = EstimateStructLayout(valueNamedType, visited);
        var estimatedEnvelopeSize = EstimateResultEnvelopeSize(payloadSize, payloadAlignment);

        if (estimatedEnvelopeSize > MaxRecommendedResultEnvelopeSize)
        {
            var diagnostic = Diagnostic.Create(
                Rule,
                locations[0],
                valueType.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat),
                estimatedEnvelopeSize);
            context.ReportDiagnostic(diagnostic);
        }
    }

    private static ITypeSymbol UnwrapAsyncWrapper(ITypeSymbol type)
    {
        if (type is INamedTypeSymbol { Arity: 1 } named &&
            (named.Name == "Task" || named.Name == "ValueTask") &&
            named.ContainingNamespace?.ToDisplayString() == "System.Threading.Tasks")
        {
            return named.TypeArguments[0];
        }

        return type;
    }

    private static int EstimateResultEnvelopeSize(int payloadSize, int payloadAlignment)
    {
        // Result<T> contains: Error? (8 bytes, align 8), T _value (payloadSize, payloadAlignment), ResultState (1 byte, align 1).
        int envelopeAlignment = Math.Max(8, payloadAlignment);
        int rawSize;
        if (payloadAlignment >= 8)
        {
            int afterPayload = AlignUp(payloadSize, 8);
            rawSize = afterPayload + 8 + 1;
        }
        else
        {
            int afterErrorRef = AlignUp(8, Math.Max(1, payloadAlignment));
            rawSize = afterErrorRef + payloadSize + 1;
        }

        return AlignUp(rawSize, envelopeAlignment);
    }

    private static (int Size, int Alignment) EstimateStructLayout(INamedTypeSymbol namedType, HashSet<ITypeSymbol> visited)
    {
        if (!visited.Add(namedType))
        {
            return (0, 1);
        }

        try
        {
            if (namedType.EnumUnderlyingType is { } enumUnderlying)
            {
                return GetFieldLayout(enumUnderlying, visited);
            }

            int inlineArrayLength = GetInlineArrayLength(namedType);
            int currentOffset = 0;
            int maxAlignment = 1;
            (int Size, int Alignment)? firstFieldLayout = null;

            foreach (var member in namedType.GetMembers())
            {
                if (member is IFieldSymbol field && !field.IsStatic && !field.IsConst)
                {
                    var (fieldSize, fieldAlign) = GetFieldLayout(field.Type, visited);
                    firstFieldLayout ??= (fieldSize, fieldAlign);
                    currentOffset = AlignUp(currentOffset, fieldAlign);
                    currentOffset += fieldSize;
                    maxAlignment = Math.Max(maxAlignment, fieldAlign);
                }
            }

            if (inlineArrayLength > 0 && firstFieldLayout.HasValue)
            {
                var (elemSize, elemAlign) = firstFieldLayout.Value;
                int stride = AlignUp(Math.Max(1, elemSize), elemAlign);
                return (stride * inlineArrayLength, elemAlign);
            }

            if (currentOffset == 0)
            {
                return (1, 1);
            }

            int totalSize = AlignUp(currentOffset, maxAlignment);
            return (totalSize, maxAlignment);
        }
        finally
        {
            visited.Remove(namedType);
        }
    }

    private static int GetInlineArrayLength(INamedTypeSymbol namedType)
    {
        foreach (var attr in namedType.GetAttributes())
        {
            if (attr.AttributeClass?.ToDisplayString() == InlineArrayAttributeFullName &&
                attr.ConstructorArguments.Length == 1 &&
                attr.ConstructorArguments[0].Value is int length &&
                length > 0)
            {
                return length;
            }
        }

        return 0;
    }

    private static (int Size, int Alignment) GetFieldLayout(ITypeSymbol type, HashSet<ITypeSymbol> visited)
    {
        if (!type.IsValueType || type.TypeKind == TypeKind.Pointer || type.TypeKind == TypeKind.FunctionPointer)
        {
            return (8, 8);
        }

        return type.SpecialType switch
        {
            SpecialType.System_Boolean => (1, 1),
            SpecialType.System_Byte => (1, 1),
            SpecialType.System_SByte => (1, 1),
            SpecialType.System_Char => (2, 2),
            SpecialType.System_Int16 => (2, 2),
            SpecialType.System_UInt16 => (2, 2),
            SpecialType.System_Int32 => (4, 4),
            SpecialType.System_UInt32 => (4, 4),
            SpecialType.System_Single => (4, 4),
            SpecialType.System_Int64 => (8, 8),
            SpecialType.System_UInt64 => (8, 8),
            SpecialType.System_Double => (8, 8),
            SpecialType.System_IntPtr => (8, 8),
            SpecialType.System_UIntPtr => (8, 8),
            SpecialType.System_Decimal => (16, 8),
            SpecialType.System_DateTime => (8, 8),
            _ => type is INamedTypeSymbol namedFieldType ? EstimateStructLayout(namedFieldType, visited) : (8, 8),
        };
    }

    private static int AlignUp(int offset, int alignment)
    {
        int safeAlign = Math.Max(1, Math.Min(alignment, 8));
        return (offset + safeAlign - 1) / safeAlign * safeAlign;
    }
}
