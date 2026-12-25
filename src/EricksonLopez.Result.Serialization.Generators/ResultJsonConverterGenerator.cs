// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace EricksonLopez.Result.Serialization.Generators;

/// <summary>
/// Represents an incremental source generator that scans for <c>[JsonSerializable(typeof(Result&lt;T&gt;))]</c> attributes
/// on <c>JsonSerializerContext</c> subclasses and generates companion extension methods that register
/// the required <c>ResultOfTJsonConverter&lt;T&gt;</c> instances without runtime reflection.
/// </summary>
/// <remarks>
/// Emits a warning diagnostic (<c>RESULT_GEN_001</c>) when <c>[JsonSerializable(typeof(Result))]</c>
/// is applied to the non-generic <c>Result</c> type, which does not require source-generated converter registration.
/// </remarks>
[Generator(LanguageNames.CSharp)]
public sealed class ResultJsonConverterGenerator : IIncrementalGenerator
{
    private const string ResultFullName = "EricksonLopez.Result.Result";
    private const string ResultMetadataName = "Result`1";
    private const string JsonSerializableAttribute = "System.Text.Json.Serialization.JsonSerializableAttribute";
    private const string JsonSerializerContext = "System.Text.Json.Serialization.JsonSerializerContext";

    private static readonly string GeneratorVersion =
        typeof(ResultJsonConverterGenerator).Assembly.GetName().Version!.ToString();

    private static readonly DiagnosticDescriptor NonGenericResultWarning = new(
        id: "RESULT_GEN_001",
        title: "[JsonSerializable(typeof(Result))] has no effect for converter generation",
        messageFormat: "[JsonSerializable(typeof(Result))] on '{0}' does not generate a ResultJsonConverter. " +
                       "Use [JsonSerializable(typeof(Result<YourType>))] to generate a ResultOfTJsonConverter<YourType>. " +
                       "The non-generic ResultJsonConverter is added automatically by AddResultConverters() and does not require [JsonSerializable].",
        category: "Usage",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description:
            "The source generator only generates ResultOfTJsonConverter<T> registrations for Result<T> types. " +
            "Non-generic Result is handled by ResultJsonConverter which is always registered by AddResultConverters(). " +
            "Add [JsonSerializable(typeof(Result<YourDto>))] to register the typed converter for Result<YourDto>.",
        helpLinkUri: "https://github.com/ericksonlopezf/dotnet-result/blob/main/docs/analyzers.md#result_gen_001");

    /// <inheritdoc/>
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var contextClasses = context.SyntaxProvider
            .CreateSyntaxProvider(
                predicate: static (node, _) => IsCandidateClass(node),
                transform: static (ctx, ct) => GetContextInfo(ctx, ct))
            .Where(static info => info is not null)
            .Select(static (info, _) => info!.Value);

        context.RegisterSourceOutput(contextClasses.Collect(), static (spc, contexts) =>
        {
            Execute(contexts, spc);
        });
    }

    private static bool IsCandidateClass(SyntaxNode node)
    {
        return node is ClassDeclarationSyntax classDecl
            && classDecl.AttributeLists.Count > 0
            && classDecl.Modifiers.Any(static m => m.ValueText == "partial");
    }

    private static ContextInfo? GetContextInfo(GeneratorSyntaxContext context, CancellationToken ct)
    {
        var classDecl = (ClassDeclarationSyntax)context.Node;
        if (context.SemanticModel.GetDeclaredSymbol(classDecl, ct) is not INamedTypeSymbol classSymbol)
        {
            return null;
        }

        if (!InheritsFrom(classSymbol, JsonSerializerContext))
        {
            return null;
        }

        // Map explicit [JsonSerializable(typeof(T), TypeInfoPropertyName = "Custom")] overrides when present on T directly.
        var explicitTypeInfoNames = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var attrData in classSymbol.GetAttributes())
        {
            if (attrData.AttributeClass?.ToDisplayString() != JsonSerializableAttribute ||
                attrData.ConstructorArguments.Length == 0 ||
                attrData.ConstructorArguments[0].Value is not ITypeSymbol directType)
            {
                continue;
            }

            foreach (var namedArg in attrData.NamedArguments)
            {
                if (namedArg.Key == "TypeInfoPropertyName" &&
                    namedArg.Value.Value is string customProp &&
                    SyntaxFacts.IsValidIdentifier(customProp))
                {
                    var fqDirect = directType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
                    explicitTypeInfoNames[fqDirect] = customProp;
                }
            }
        }

        var resultTypes = ImmutableArray.CreateBuilder<ResultTypeInfo>();
        var seenTypes = new HashSet<string>(StringComparer.Ordinal);
        foreach (var attrData in classSymbol.GetAttributes())
        {
            if (attrData.AttributeClass?.ToDisplayString() != JsonSerializableAttribute ||
                attrData.ConstructorArguments.Length == 0)
            {
                continue;
            }

            if (attrData.ConstructorArguments[0].Value is INamedTypeSymbol typeSymbol)
            {
                if (typeSymbol.OriginalDefinition.ToDisplayString() == ResultFullName &&
                    !typeSymbol.IsGenericType)
                {
                    var attrSyntax = attrData.ApplicationSyntaxReference!.GetSyntax(ct);
                    if (!IsSuppressedByPragma(attrSyntax, "RESULT_GEN_001", ct))
                    {
                        var location = attrSyntax.GetLocation();
                        var lineSpan = location.GetLineSpan();
                        resultTypes.Add(new ResultTypeInfo(
                            "__NonGenericResult__",
                            classSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
                            lineSpan.Path,
                            location.SourceSpan,
                            lineSpan.Span));
                    }
                }
                else if (typeSymbol.OriginalDefinition.MetadataName == ResultMetadataName &&
                         typeSymbol.ContainingNamespace.ToDisplayString() == "EricksonLopez.Result")
                {
                    var innerType = typeSymbol.TypeArguments[0];
                    var fullyQualified = innerType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
                    if (!seenTypes.Add(fullyQualified))
                    {
                        continue;
                    }

                    string explicitOrEmpty = explicitTypeInfoNames.TryGetValue(fullyQualified, out var customName)
                        ? customName
                        : string.Empty;
                    resultTypes.Add(new ResultTypeInfo(fullyQualified, explicitOrEmpty));
                }
            }
        }

        if (resultTypes.Count == 0)
        {
            return null;
        }

        return new ContextInfo(
            ClassName: classSymbol.Name,
            ExtensionClassPrefix: BuildExtensionClassPrefix(classSymbol),
            FullyQualifiedClassName: classSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            Namespace: classSymbol.ContainingNamespace.IsGlobalNamespace
                ? null
                : classSymbol.ContainingNamespace.ToDisplayString(),
            IsPublic: IsEffectivelyPublic(classSymbol),
            ResultValueTypes: resultTypes.ToImmutable());
    }

    private static string BuildExtensionClassPrefix(INamedTypeSymbol symbol)
    {
        if (symbol.ContainingType is null)
        {
            return SanitizeIdentifier(symbol.Name);
        }

        var parts = new Stack<string>();
        for (INamedTypeSymbol? current = symbol; current is not null; current = current.ContainingType)
        {
            parts.Push(SanitizeIdentifier(current.Name));
        }

        return string.Join("_", parts);
    }

    private static bool IsEffectivelyPublic(INamedTypeSymbol symbol)
    {
        for (INamedTypeSymbol? current = symbol; current is not null; current = current.ContainingType)
        {
            if (current.DeclaredAccessibility != Accessibility.Public)
            {
                return false;
            }
        }

        return true;
    }

    private static string SanitizeIdentifier(string raw)
    {
        var sb = new StringBuilder(raw.Length);
        foreach (var ch in raw)
        {
            sb.Append(SyntaxFacts.IsIdentifierPartCharacter(ch) ? ch : '_');
        }

        return sb.ToString();
    }

    private static bool IsSuppressedByPragma(SyntaxNode node, string diagnosticId, CancellationToken ct)
    {
        var root = node.SyntaxTree.GetRoot(ct);
        bool suppressed = false;
        foreach (var trivia in root.DescendantTrivia(new TextSpan(0, node.SpanStart)))
        {
            if (trivia.IsKind(SyntaxKind.PragmaWarningDirectiveTrivia) &&
                trivia.GetStructure() is PragmaWarningDirectiveTriviaSyntax pragma)
            {
                bool matchesId = pragma.ErrorCodes.Count == 0 ||
                    pragma.ErrorCodes.Any(code => string.Equals(code.ToString().Trim(), diagnosticId, StringComparison.Ordinal));
                if (matchesId)
                {
                    suppressed = pragma.DisableOrRestoreKeyword.IsKind(SyntaxKind.DisableKeyword);
                }
            }
        }

        return suppressed;
    }

    private static bool InheritsFrom(INamedTypeSymbol symbol, string baseFullName)
    {
        for (var current = symbol.BaseType; current != null; current = current.BaseType)
        {
            if (current.ToDisplayString() == baseFullName)
            {
                return true;
            }
        }

        return false;
    }

    private static void Execute(
        ImmutableArray<ContextInfo> contexts,
        SourceProductionContext spc)
    {
        if (contexts.IsDefaultOrEmpty)
        {
            return;
        }

        var usedHintNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var seenContexts = new HashSet<string>(StringComparer.Ordinal);

        foreach (var info in contexts)
        {
            if (!seenContexts.Add(info.FullyQualifiedClassName))
            {
                continue;
            }

            var realTypes = info.ResultValueTypes
                .Where(static t => t.FullyQualifiedName != "__NonGenericResult__")
                .ToImmutableArray();
            var nonGenericMarkers = info.ResultValueTypes.Where(static t => t.FullyQualifiedName == "__NonGenericResult__");

            foreach (var marker in nonGenericMarkers)
            {
                spc.ReportDiagnostic(Diagnostic.Create(
                    NonGenericResultWarning,
                    marker.CreateDiagnosticLocation(),
                    info.ClassName));
            }

            if (realTypes.IsDefaultOrEmpty)
            {
                continue;
            }

            var sourceInfo = new ContextInfo(
                info.ClassName,
                info.ExtensionClassPrefix,
                info.FullyQualifiedClassName,
                info.Namespace,
                info.IsPublic,
                realTypes);

            var source = GenerateSource(sourceInfo);
            var hintName = $"{info.ExtensionClassPrefix}ResultConverters.g.cs";
            if (!usedHintNames.Add(hintName))
            {
                var qualifiedPrefix = SanitizeIdentifier(info.FullyQualifiedClassName.Replace("global::", string.Empty));
                hintName = $"{qualifiedPrefix}ResultConverters.g.cs";
                usedHintNames.Add(hintName);
            }

            spc.AddSource(hintName, SourceText.From(source, Encoding.UTF8));
        }
    }

    private static string GenerateSource(ContextInfo info)
    {
        var sb = new StringBuilder();
        var accessibility = info.IsPublic ? "public" : "internal";
        var specificMethodName = $"Add{info.ExtensionClassPrefix}ResultConverters";

        sb.AppendLine("// <auto-generated />");
        sb.AppendLine("#nullable enable");
        sb.AppendLine();

        if (info.Namespace != null)
        {
            sb.AppendLine($"namespace {info.Namespace};");
            sb.AppendLine();
        }

        sb.AppendLine("/// <summary>");
        sb.AppendLine($"/// Generated extension methods for <see cref=\"{info.FullyQualifiedClassName}\"/> that register");
        sb.AppendLine("/// AOT-compatible Result JSON converters without reflection.");
        sb.AppendLine("/// </summary>");
        sb.AppendLine($"[System.CodeDom.Compiler.GeneratedCodeAttribute(\"EricksonLopez.Result.Serialization.Generators\", \"{GeneratorVersion}\")]");
        sb.AppendLine($"{accessibility} static class {info.ExtensionClassPrefix}ResultExtensions");
        sb.AppendLine("{");
        sb.AppendLine("    /// <summary>");
        sb.AppendLine("    /// Adds all required Result JSON converters to the specified options using the default context instance.");
        sb.AppendLine("    /// </summary>");
        sb.AppendLine("    /// <param name=\"options\">The serializer options to configure.</param>");
        sb.AppendLine("    /// <returns>The same options instance for chaining.</returns>");
        sb.AppendLine("    /// <exception cref=\"global::System.ArgumentNullException\"><paramref name=\"options\"/> is <see langword=\"null\"/>.</exception>");
        sb.AppendLine($"    {accessibility} static System.Text.Json.JsonSerializerOptions AddResultConverters(this System.Text.Json.JsonSerializerOptions options)");
        sb.AppendLine($"        => {specificMethodName}(options, {info.FullyQualifiedClassName}.Default);");
        sb.AppendLine();
        sb.AppendLine("    /// <summary>");
        sb.AppendLine($"    /// Adds all required Result JSON converters for <see cref=\"{info.FullyQualifiedClassName}\"/> using its default context instance.");
        sb.AppendLine("    /// Use this context-specific method to avoid overload ambiguity when multiple contexts share a namespace.");
        sb.AppendLine("    /// </summary>");
        sb.AppendLine("    /// <param name=\"options\">The serializer options to configure.</param>");
        sb.AppendLine("    /// <returns>The same options instance for chaining.</returns>");
        sb.AppendLine("    /// <exception cref=\"global::System.ArgumentNullException\"><paramref name=\"options\"/> is <see langword=\"null\"/>.</exception>");
        sb.AppendLine($"    {accessibility} static System.Text.Json.JsonSerializerOptions {specificMethodName}(this System.Text.Json.JsonSerializerOptions options)");
        sb.AppendLine($"        => {specificMethodName}(options, {info.FullyQualifiedClassName}.Default);");
        sb.AppendLine();
        sb.AppendLine("    /// <summary>");
        sb.AppendLine($"    /// Adds all required Result JSON converters for <see cref=\"{info.FullyQualifiedClassName}\"/> using the specified context instance.");
        sb.AppendLine("    /// </summary>");
        sb.AppendLine("    /// <param name=\"options\">The serializer options to configure.</param>");
        sb.AppendLine("    /// <param name=\"context\">The source-generated serializer context supplying <c>JsonTypeInfo&lt;T&gt;</c> metadata.</param>");
        sb.AppendLine("    /// <returns>The same options instance for chaining.</returns>");
        sb.AppendLine("    /// <exception cref=\"global::System.ArgumentNullException\"><paramref name=\"options\"/> or <paramref name=\"context\"/> is <see langword=\"null\"/>.</exception>");
        sb.AppendLine("    /// <exception cref=\"global::System.InvalidOperationException\">A required <c>JsonTypeInfo&lt;T&gt;</c> entry is not registered on <paramref name=\"context\"/>.</exception>");
        sb.AppendLine($"    {accessibility} static System.Text.Json.JsonSerializerOptions {specificMethodName}(this System.Text.Json.JsonSerializerOptions options, {info.FullyQualifiedClassName} context)");
        sb.AppendLine("    {");
        sb.AppendLine("        if (options is null) throw new System.ArgumentNullException(nameof(options));");
        sb.AppendLine("        if (context is null) throw new System.ArgumentNullException(nameof(context));");
        sb.AppendLine();
        sb.AppendLine("        options.Converters.Add(new EricksonLopez.Result.Serialization.ResultJsonConverter());");
        sb.AppendLine("        options.Converters.Add(new EricksonLopez.Result.Serialization.ErrorJsonConverter());");

        foreach (var typeInfo in info.ResultValueTypes)
        {
            string typeInfoExpr = !string.IsNullOrEmpty(typeInfo.TypeInfoPropertyName)
                ? $"context.{typeInfo.TypeInfoPropertyName}"
                : $"(System.Text.Json.Serialization.Metadata.JsonTypeInfo<{typeInfo.FullyQualifiedName}>)(context.GetTypeInfo(typeof({typeInfo.FullyQualifiedName})) ?? throw new System.InvalidOperationException(\"JsonTypeInfo for '{typeInfo.FullyQualifiedName}' is not registered on '{info.FullyQualifiedClassName}'.\"))";

            sb.AppendLine($"        options.Converters.Add(new EricksonLopez.Result.Serialization.ResultOfTJsonConverter<{typeInfo.FullyQualifiedName}>({typeInfoExpr}));");
        }

        sb.AppendLine("        return options;");
        sb.AppendLine("    }");
        sb.AppendLine("}");

        return sb.ToString();
    }
}
