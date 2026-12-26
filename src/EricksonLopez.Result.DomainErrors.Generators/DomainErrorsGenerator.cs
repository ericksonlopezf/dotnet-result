// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

namespace EricksonLopez.Result.DomainErrors.Generators;

/// <summary>
/// Represents an incremental source generator producing strongly-typed domain error factory classes
/// from <c>*.errors.json</c> and <c>*.domainerrors.json</c> additional file declarations.
/// </summary>
/// <remarks>
/// Reports warning diagnostics when configuration files contain invalid identifiers or types
/// (<c>RESULT_DOM_001</c>), duplicate error factory methods (<c>RESULT_DOM_002</c>), malformed JSON
/// (<c>RESULT_DOM_003</c>), or unrecognized type, severity, or retryability classifications (<c>RESULT_DOM_004</c>).
/// </remarks>
[Generator(LanguageNames.CSharp)]
public sealed class DomainErrorsGenerator : IIncrementalGenerator
{
    private const string HelpLinkBase = "https://github.com/ericksonlopezf/dotnet-result/blob/main/docs/analyzers.md#";

    private static readonly string GeneratorVersion =
        typeof(DomainErrorsGenerator).Assembly.GetName().Version!.ToString();

    private static readonly DiagnosticDescriptor InvalidIdentifierWarning = new(
        id: "RESULT_DOM_001",
        title: "Invalid C# identifier in domain error configuration",
        messageFormat: "Domain error declaration in '{0}' contains an invalid C# identifier or type '{1}' and was skipped",
        category: "Usage",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: HelpLinkBase + "result_dom_001");

    private static readonly DiagnosticDescriptor DuplicateErrorMethodWarning = new(
        id: "RESULT_DOM_002",
        title: "Duplicate domain error factory method in configuration",
        messageFormat: "Duplicate domain error factory method '{0}' in '{1}' was skipped",
        category: "Usage",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: HelpLinkBase + "result_dom_002");

    private static readonly DiagnosticDescriptor MalformedJsonWarning = new(
        id: "RESULT_DOM_003",
        title: "Malformed domain error configuration file",
        messageFormat: "Domain error configuration file '{0}' contains malformed JSON and was skipped",
        category: "Usage",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: HelpLinkBase + "result_dom_003");

    private static readonly DiagnosticDescriptor UnrecognizedAttributeValueWarning = new(
        id: "RESULT_DOM_004",
        title: "Unrecognized domain error classification value",
        messageFormat: "Domain error '{0}' in '{1}' specifies unrecognized {2} '{3}'; falling back to default",
        category: "Usage",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: HelpLinkBase + "result_dom_004");

    /// <inheritdoc/>
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var errorFiles = context.AdditionalTextsProvider
            .Where(static file =>
                file.Path.EndsWith(".errors.json", StringComparison.OrdinalIgnoreCase) ||
                file.Path.EndsWith(".domainerrors.json", StringComparison.OrdinalIgnoreCase))
            .Select(static (file, cancellationToken) =>
            {
                var rawJson = file.GetText(cancellationToken)?.ToString() ?? string.Empty;
                var hasContent = !string.IsNullOrWhiteSpace(rawJson);
                var model = DomainErrorJsonParser.TryParseCore(rawJson, out bool hasInvalidErrors);
                var hintPrefix = GetSafeHintPrefix(file.Path);
                return (
                    HintPrefix: hintPrefix,
                    FilePath: file.Path,
                    HasContent: hasContent,
                    HasInvalidErrors: hasContent && hasInvalidErrors,
                    Model: model);
            })
            .Collect();

        context.RegisterSourceOutput(errorFiles, static (productionContext, items) =>
        {
            if (items.IsDefaultOrEmpty)
            {
                return;
            }

            var usedHintNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var seenSignaturesByClass = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);

            foreach (var item in items.OrderBy(static i => i.FilePath, StringComparer.Ordinal))
            {
                var fileLocation = Location.Create(item.FilePath, default, default);

                if (item.HasContent && (item.Model is null || item.HasInvalidErrors))
                {
                    productionContext.ReportDiagnostic(Diagnostic.Create(
                        MalformedJsonWarning,
                        fileLocation,
                        Path.GetFileName(item.FilePath)));
                    continue;
                }

                var model = item.Model;
                if (model is null)
                {
                    continue;
                }

                if (!IsValidNamespace(model.NamespaceName))
                {
                    productionContext.ReportDiagnostic(Diagnostic.Create(
                        InvalidIdentifierWarning,
                        fileLocation,
                        Path.GetFileName(item.FilePath),
                        model.NamespaceName));
                    continue;
                }

                if (!SyntaxFacts.IsValidIdentifier(model.ClassName))
                {
                    productionContext.ReportDiagnostic(Diagnostic.Create(
                        InvalidIdentifierWarning,
                        fileLocation,
                        Path.GetFileName(item.FilePath),
                        model.ClassName));
                    continue;
                }

                var classKey = $"{model.NamespaceName}.{model.ClassName}";
                if (!seenSignaturesByClass.TryGetValue(classKey, out var seenSignatures))
                {
                    seenSignatures = new HashSet<string>(StringComparer.Ordinal);
                    seenSignaturesByClass[classKey] = seenSignatures;
                }

                string source = GenerateSource(model, item.FilePath, fileLocation, seenSignatures, productionContext);
                string baseStem = string.IsNullOrEmpty(item.HintPrefix)
                    ? model.ClassName
                    : $"{item.HintPrefix}.{model.ClassName}";
                string hintName = GetUniqueHintName(baseStem, item.FilePath, model.ClassName, usedHintNames);
                productionContext.AddSource(hintName, SourceText.From(source, Encoding.UTF8));
            }
        });
    }

    private static string GetUniqueHintName(
        string baseStem,
        string filePath,
        string className,
        HashSet<string> usedHintNames)
    {
        string baseHintName = $"{baseStem}.g.cs";
        if (usedHintNames.Add(baseHintName))
        {
            return baseHintName;
        }

        string pathPrefix = SanitizeHintToken(filePath);
        string pathCandidate = $"{pathPrefix}.{className}.g.cs";
        if (usedHintNames.Add(pathCandidate))
        {
            return pathCandidate;
        }

        int index = 2;
        while (true)
        {
            string candidate = $"{baseStem}_{index}.g.cs";
            if (usedHintNames.Add(candidate))
            {
                return candidate;
            }

            index++;
        }
    }

    internal static string GetSafeHintPrefix(string filePath)
    {
        var fileName = Path.GetFileNameWithoutExtension(filePath);
        if (fileName.EndsWith(".errors", StringComparison.OrdinalIgnoreCase))
        {
            fileName = fileName.Substring(0, fileName.Length - ".errors".Length);
        }
        else if (fileName.EndsWith(".domainerrors", StringComparison.OrdinalIgnoreCase))
        {
            fileName = fileName.Substring(0, fileName.Length - ".domainerrors".Length);
        }

        return SanitizeHintToken(fileName);
    }

    private static string SanitizeHintToken(string value)
    {
        var sb = new StringBuilder(value.Length);
        foreach (char c in value)
        {
            sb.Append(char.IsLetterOrDigit(c) || c == '_' || c == '-' ? c : '_');
        }
        return sb.ToString().Trim('_');
    }

    private static bool IsValidNamespace(string namespaceName) =>
        !string.IsNullOrWhiteSpace(namespaceName) &&
        namespaceName.Split('.').All(SyntaxFacts.IsValidIdentifier);

    private static string EscapeNamespace(string namespaceName) =>
        string.Join(".", namespaceName.Split('.').Select(EscapeIdentifierIfNeeded));

    private static readonly char[] InvalidTypeChars = { ';', '{', '}', '(', ')', '=', '\r', '\n', '\u0085', '\u2028', '\u2029', '"' };
    private static readonly char[] FormatTokenSeparators = { ',', ':' };

    private static bool IsValidTypeName(string typeName)
    {
        if (string.IsNullOrWhiteSpace(typeName) || typeName.IndexOfAny(InvalidTypeChars) >= 0)
        {
            return false;
        }

        var parsed = SyntaxFactory.ParseTypeName(typeName);
        return !parsed.IsMissing && !parsed.ContainsDiagnostics;
    }

    private static string EscapeIdentifierIfNeeded(string identifier)
    {
        return SyntaxFacts.GetKeywordKind(identifier) != SyntaxKind.None
            ? "@" + identifier
            : identifier;
    }

    private static string GenerateSource(
        DomainErrorClassModel model,
        string filePath,
        Location fileLocation,
        HashSet<string> seenSignatures,
        SourceProductionContext productionContext)
    {
        var sb = new StringBuilder();
        sb.AppendLine("// <auto-generated/>");
        sb.AppendLine("#nullable enable");
        sb.AppendLine();
        sb.AppendLine($"namespace {EscapeNamespace(model.NamespaceName)};");
        sb.AppendLine();
        sb.AppendLine("/// <summary>");
        sb.AppendLine($"/// Strongly-typed domain error factory methods for <c>{EscapeXmlText(model.ClassName)}</c>.");
        sb.AppendLine("/// </summary>");
        sb.AppendLine($"[global::System.CodeDom.Compiler.GeneratedCode(\"EricksonLopez.Result.DomainErrors.Generators\", \"{GeneratorVersion}\")]");
        sb.AppendLine($"public static partial class {EscapeIdentifierIfNeeded(model.ClassName)}");
        sb.AppendLine("{");

        foreach (var error in model.Errors)
        {
            if (!SyntaxFacts.IsValidIdentifier(error.Name) || ContainsControlOrLineTerminator(error.Code))
            {
                productionContext.ReportDiagnostic(Diagnostic.Create(
                    InvalidIdentifierWarning,
                    fileLocation,
                    Path.GetFileName(filePath),
                    !SyntaxFacts.IsValidIdentifier(error.Name) ? error.Name : error.Code));
                continue;
            }

            bool invalidParam = false;
            foreach (var p in error.Parameters)
            {
                if (!SyntaxFacts.IsValidIdentifier(p.Name) || !IsValidTypeName(p.Type))
                {
                    productionContext.ReportDiagnostic(Diagnostic.Create(
                        InvalidIdentifierWarning,
                        fileLocation,
                        Path.GetFileName(filePath),
                        $"{p.Type} {p.Name}"));
                    invalidParam = true;
                    break;
                }
            }

            if (invalidParam)
            {
                continue;
            }

            if (!HasValidFormatPlaceholders(error.Description, error.Parameters.Length))
            {
                productionContext.ReportDiagnostic(Diagnostic.Create(
                    InvalidIdentifierWarning,
                    fileLocation,
                    Path.GetFileName(filePath),
                    $"{error.Name} (format template)"));
                continue;
            }

            string signatureKey = $"{error.Name}({string.Join(",", error.Parameters.Select(p => p.Type))})";
            if (!seenSignatures.Add(signatureKey))
            {
                productionContext.ReportDiagnostic(Diagnostic.Create(
                    DuplicateErrorMethodWarning,
                    fileLocation,
                    error.Name,
                    Path.GetFileName(filePath)));
                continue;
            }

            if (!IsRecognizedType(error.Type))
            {
                productionContext.ReportDiagnostic(Diagnostic.Create(
                    UnrecognizedAttributeValueWarning,
                    fileLocation,
                    error.Name,
                    Path.GetFileName(filePath),
                    "type",
                    error.Type));
            }

            if (!string.IsNullOrWhiteSpace(error.Severity) && MapSeverity(error.Severity) is null)
            {
                productionContext.ReportDiagnostic(Diagnostic.Create(
                    UnrecognizedAttributeValueWarning,
                    fileLocation,
                    error.Name,
                    Path.GetFileName(filePath),
                    "severity",
                    error.Severity));
            }

            if (!string.IsNullOrWhiteSpace(error.Retryability) && MapRetryability(error.Retryability) is null)
            {
                productionContext.ReportDiagnostic(Diagnostic.Create(
                    UnrecognizedAttributeValueWarning,
                    fileLocation,
                    error.Name,
                    Path.GetFileName(filePath),
                    "retryability",
                    error.Retryability));
            }

            GenerateErrorFactoryMethod(sb, error);
        }

        sb.AppendLine("}");
        return sb.ToString();
    }

    private static bool HasValidFormatPlaceholders(string template, int parameterCount)
    {
        if (parameterCount == 0)
        {
            return true;
        }
        for (int i = 0; i < template.Length; i++)
        {
            char c = template[i];
            if (c == '{')
            {
                if (i + 1 < template.Length && template[i + 1] == '{')
                {
                    i++;
                    continue;
                }

                int close = template.IndexOf('}', i + 1);
                if (close < 0)
                {
                    return false;
                }

                string inner = template.Substring(i + 1, close - i - 1);
                int sep = inner.IndexOfAny(FormatTokenSeparators);
                string indexToken = sep >= 0 ? inner.Substring(0, sep) : inner;

                // Allow non-numeric domain tokens like "{obj}" by escaping them only when validating numeric indices,
                // or reject out-of-range numeric indices {N} where N >= parameterCount.
                if (int.TryParse(indexToken, NumberStyles.None, CultureInfo.InvariantCulture, out int argIndex))
                {
                    if (argIndex < 0 || argIndex >= parameterCount)
                    {
                        return false;
                    }
                }

                i = close;
            }
        }

        return true;
    }

    private static string EscapeFormatLiteralBraces(string template, int parameterCount)
    {
        var sb = new StringBuilder(template.Length);
        for (int i = 0; i < template.Length; i++)
        {
            char c = template[i];
            if (c == '{')
            {
                if (i + 1 < template.Length && template[i + 1] == '{')
                {
                    sb.Append("{{");
                    i++;
                    continue;
                }

                int close = template.IndexOf('}', i + 1);
                if (close > i)
                {
                    string inner = template.Substring(i + 1, close - i - 1);
                    int sep = inner.IndexOfAny(FormatTokenSeparators);
                    string indexToken = sep >= 0 ? inner.Substring(0, sep) : inner;
                    if (int.TryParse(indexToken, NumberStyles.None, CultureInfo.InvariantCulture, out int argIndex) &&
                        argIndex >= 0 && argIndex < parameterCount)
                    {
                        sb.Append('{').Append(inner).Append('}');
                    }
                    else
                    {
                        sb.Append("{{").Append(inner).Append("}}");
                    }

                    i = close;
                    continue;
                }

                sb.Append("{{");
            }
            else if (c == '}')
            {
                if (i + 1 < template.Length && template[i + 1] == '}')
                {
                    sb.Append("}}");
                    i++;
                }
                else
                {
                    sb.Append("}}");
                }
            }
            else
            {
                sb.Append(c);
            }
        }

        return sb.ToString();
    }

    private static void GenerateErrorFactoryMethod(StringBuilder sb, DomainErrorModel error)
    {
        sb.AppendLine("    /// <summary>");
        sb.AppendLine($"    /// Creates a domain <see cref=\"global::EricksonLopez.Result.Error\"/> for <c>{EscapeXmlText(error.Code)}</c>.");
        sb.AppendLine("    /// </summary>");

        var paramList = new StringBuilder();
        var formatArgs = new StringBuilder();

        for (int i = 0; i < error.Parameters.Length; i++)
        {
            if (i > 0)
            {
                paramList.Append(", ");
                formatArgs.Append(", ");
            }

            var p = error.Parameters[i];
            var escapedParamName = EscapeIdentifierIfNeeded(p.Name);
            paramList.Append($"{p.Type} {escapedParamName}");
            formatArgs.Append(escapedParamName);
            sb.AppendLine($"    /// <param name=\"{EscapeXmlText(p.Name)}\">The <c>{EscapeXmlText(p.Name)}</c> argument interpolated into the error description.</param>");
        }

        sb.AppendLine($"    /// <returns>A configured <see cref=\"global::EricksonLopez.Result.Error\"/> instance for <c>{EscapeXmlText(error.Code)}</c>.</returns>");

        sb.AppendLine($"    public static global::EricksonLopez.Result.Error {EscapeIdentifierIfNeeded(error.Name)}({paramList})");
        sb.AppendLine("    {");

        string descExpr;
        if (error.Parameters.Length == 0)
        {
            string rawDesc = string.IsNullOrWhiteSpace(error.Description) ? error.Code : error.Description;
            descExpr = $"\"{EscapeString(rawDesc)}\"";
        }
        else
        {
            string rawDesc = string.IsNullOrWhiteSpace(error.Description) ? error.Code : error.Description;
            string safeFormatTemplate = EscapeFormatLiteralBraces(rawDesc, error.Parameters.Length);
            descExpr = $"global::System.String.Format(global::System.Globalization.CultureInfo.InvariantCulture, \"{EscapeString(safeFormatTemplate)}\", {formatArgs})";
        }

        string typeName = MapType(error.Type);
        sb.AppendLine($"        var builder = global::EricksonLopez.Result.Error.Create(\"{EscapeString(error.Code)}\", {descExpr})");
        sb.AppendLine($"            .WithType(global::EricksonLopez.Result.ErrorType.{typeName});");

        string? validSeverity = MapSeverity(error.Severity);
        if (validSeverity is not null)
        {
            sb.AppendLine($"        builder = builder.WithSeverity(global::EricksonLopez.Result.ErrorSeverity.{validSeverity});");
        }

        string? validRetryability = MapRetryability(error.Retryability);
        if (validRetryability is not null)
        {
            sb.AppendLine($"        builder = builder.WithRetryability(global::EricksonLopez.Result.ErrorRetryability.{validRetryability});");
        }

        if (!string.IsNullOrWhiteSpace(error.DescriptionKey))
        {
            sb.AppendLine($"        builder = builder.WithDescriptionKey(\"{EscapeString(error.DescriptionKey!)}\");");
        }

        sb.AppendLine("        return builder.Build();");
        sb.AppendLine("    }");
        sb.AppendLine();
    }

    private static bool IsRecognizedType(string? type)
    {
        if (string.IsNullOrWhiteSpace(type))
        {
            return true;
        }

        return type!.Trim().ToLowerInvariant() switch
        {
            "failure" or "validation" or "notfound" or "conflict" or "unauthorized" or
            "forbidden" or "unavailable" or "timeout" or "unexpected" or "domain" or
            "business" or "infrastructure" or "custom" => true,
            _ => false
        };
    }

    private static string MapType(string type)
    {
        return type.Trim().ToLowerInvariant() switch
        {
            "validation" => "Validation",
            "notfound" => "NotFound",
            "conflict" => "Conflict",
            "unauthorized" => "Unauthorized",
            "forbidden" => "Forbidden",
            "unavailable" => "Unavailable",
            "timeout" => "Unavailable",
            "unexpected" => "Unexpected",
            "domain" => "Domain",
            "business" => "Domain",
            "infrastructure" => "Infrastructure",
            "custom" => "Custom",
            _ => "Failure"
        };
    }

    private static string? MapSeverity(string? severity)
    {
        if (string.IsNullOrWhiteSpace(severity))
        {
            return null;
        }

        return severity!.Trim().ToLowerInvariant() switch
        {
            "info" => "Info",
            "warning" => "Warning",
            "error" => "Error",
            "critical" => "Critical",
            _ => null
        };
    }

    private static string? MapRetryability(string? retryability)
    {
        if (string.IsNullOrWhiteSpace(retryability))
        {
            return null;
        }

        return retryability!.Trim().ToLowerInvariant() switch
        {
            "default" => "NotApplicable",
            "notapplicable" => "NotApplicable",
            "transient" => "Transient",
            "permanent" => "Permanent",
            "nonretryable" => "Permanent",
            _ => null
        };
    }

    private static bool ContainsControlOrLineTerminator(string value)
    {
        foreach (char c in value)
        {
            if (c < 0x20 || c == 0x7F || c == '\u0085' || c == '\u2028' || c == '\u2029')
            {
                return true;
            }
        }

        return false;
    }

    private static string EscapeXmlText(string value)
    {
        var sb = new StringBuilder(value.Length);
        foreach (char c in value)
        {
            switch (c)
            {
                case '&':
                    sb.Append("&amp;");
                    break;
                case '<':
                    sb.Append("&lt;");
                    break;
                case '>':
                    sb.Append("&gt;");
                    break;
                case '\r':
                case '\n':
                case '\u0085':
                case '\u2028':
                case '\u2029':
                    sb.Append(' ');
                    break;
                default:
                    sb.Append(c);
                    break;
            }
        }

        return sb.ToString();
    }

    private static string EscapeString(string value)
    {
        var sb = new StringBuilder(value.Length);
        foreach (char c in value)
        {
            switch (c)
            {
                case '\\':
                    sb.Append("\\\\");
                    break;
                case '"':
                    sb.Append("\\\"");
                    break;
                case '\0':
                    sb.Append("\\0");
                    break;
                case '\b':
                    sb.Append("\\b");
                    break;
                case '\f':
                    sb.Append("\\f");
                    break;
                case '\r':
                    sb.Append("\\r");
                    break;
                case '\n':
                    sb.Append("\\n");
                    break;
                case '\t':
                    sb.Append("\\t");
                    break;
                case '\u0085':
                    sb.Append("\\u0085");
                    break;
                case '\u2028':
                    sb.Append("\\u2028");
                    break;
                case '\u2029':
                    sb.Append("\\u2029");
                    break;
                default:
                    sb.Append(c);
                    break;
            }
        }

        return sb.ToString();
    }
}
