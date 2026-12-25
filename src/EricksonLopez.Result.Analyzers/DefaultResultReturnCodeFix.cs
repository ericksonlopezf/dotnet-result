// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Immutable;
using System.Composition;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace EricksonLopez.Result.Analyzers;

/// <summary>
/// Provides a code fix provider for <c>RESULT012</c> — Avoid returning default(Result) or default(Result&lt;T&gt;).
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(DefaultResultReturnCodeFix)), Shared]
public sealed class DefaultResultReturnCodeFix : CodeFixProvider
{
    /// <inheritdoc/>
    public override ImmutableArray<string> FixableDiagnosticIds
        => ImmutableArray.Create(DefaultResultReturnAnalyzer.DiagnosticId);

    /// <inheritdoc/>
    public override FixAllProvider GetFixAllProvider()
        => WellKnownFixAllProviders.BatchFixer;

    /// <inheritdoc/>
    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        if (root == null)
        {
            return;
        }

        var diagnostic = context.Diagnostics[0];
        var diagnosticSpan = diagnostic.Location.SourceSpan;
        var node = root.FindNode(diagnosticSpan, getInnermostNodeForTie: true);

        ExpressionSyntax? defaultExpr = node switch
        {
            ReturnStatementSyntax ret => ret.Expression,
            ArrowExpressionClauseSyntax arrow => arrow.Expression,
            ExpressionSyntax expr => expr,
            _ => null
        };

        if (defaultExpr == null)
        {
            return;
        }

        var semanticModel = await context.Document.GetSemanticModelAsync(context.CancellationToken).ConfigureAwait(false);
        var typeInfo = semanticModel?.GetTypeInfo(defaultExpr, context.CancellationToken);
        var returnType = typeInfo?.ConvertedType ?? typeInfo?.Type;

        if (returnType is INamedTypeSymbol { Name: "Result", Arity: 2 } genericTwoParam &&
            genericTwoParam.ContainingNamespace?.ToDisplayString() == "EricksonLopez.Result.Generic")
        {
            RegisterTwoParamGenericFixes(context, root, defaultExpr, genericTwoParam, diagnostic);
            return;
        }

        bool isGenericResult = returnType is INamedTypeSymbol named &&
                               named.Name == "Result" &&
                               named.TypeArguments.Length == 1;

        ITypeSymbol? typeArg = isGenericResult
            ? ((INamedTypeSymbol)returnType!).TypeArguments[0]
            : null;

        string? typeArgName = typeArg?.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat);

        bool hasResultUsing = HasResultUsing(root);
        string resultPrefix = hasResultUsing ? "Result" : "global::EricksonLopez.Result.Result";
        string errorPrefix = hasResultUsing ? "Error" : "global::EricksonLopez.Result.Error";

        bool canOfferDefaultSuccess = !isGenericResult ||
            (typeArg != null &&
             typeArg.IsValueType &&
             typeArg.OriginalDefinition.SpecialType != SpecialType.System_Nullable_T);

        if (canOfferDefaultSuccess)
        {
            string successExpr = isGenericResult
                ? $"{resultPrefix}.Success(default({typeArgName})!)"
                : $"{resultPrefix}.Success()";
            context.RegisterCodeFix(
                CodeAction.Create(
                    title: isGenericResult ? $"Return Result.Success(default({typeArgName})!)" : "Return Result.Success()",
                    createChangedDocument: _ => Task.FromResult(ReplaceWithExpression(context.Document, root, defaultExpr, successExpr)),
                    equivalenceKey: "ReturnResultSuccess"),
                diagnostic);
        }

        string failureExpr = isGenericResult
            ? $"{resultPrefix}.Failure<{typeArgName}>({errorPrefix}.Failure(\"Error.Code\", \"Error description\"))"
            : $"{resultPrefix}.Failure({errorPrefix}.Failure(\"Error.Code\", \"Error description\"))";

        context.RegisterCodeFix(
            CodeAction.Create(
                title: isGenericResult ? $"Return Result.Failure<{typeArgName}>(...)" : "Return Result.Failure(...)",
                createChangedDocument: _ => Task.FromResult(ReplaceWithExpression(context.Document, root, defaultExpr, failureExpr)),
                equivalenceKey: "ReturnResultFailure"),
            diagnostic);
    }

    private static void RegisterTwoParamGenericFixes(
        CodeFixContext context,
        SyntaxNode root,
        ExpressionSyntax defaultExpr,
        INamedTypeSymbol genericTwoParam,
        Diagnostic diagnostic)
    {
        var valueType = genericTwoParam.TypeArguments[0];
        if (!valueType.IsValueType || valueType.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T)
        {
            return;
        }

        var valueName = valueType.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat);
        var fullResultType = genericTwoParam.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        string successExpr = $"{fullResultType}.Success(default({valueName})!)";

        context.RegisterCodeFix(
            CodeAction.Create(
                title: $"Return Result.Success(default({valueName})!)",
                createChangedDocument: _ => Task.FromResult(ReplaceWithExpression(context.Document, root, defaultExpr, successExpr)),
                equivalenceKey: "ReturnResultSuccess"),
            diagnostic);
    }

    private static bool HasResultUsing(SyntaxNode root)
    {
        foreach (var usingDirective in root.DescendantNodes().OfType<UsingDirectiveSyntax>())
        {
            if (usingDirective.StaticKeyword.IsKind(SyntaxKind.None) &&
                usingDirective.Alias is null &&
                string.Equals(usingDirective.Name?.ToString(), "EricksonLopez.Result", StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static Document ReplaceWithExpression(
        Document document,
        SyntaxNode root,
        ExpressionSyntax targetExpr,
        string newExprText)
    {
        var replacement = SyntaxFactory.ParseExpression(newExprText)
            .WithLeadingTrivia(targetExpr.GetLeadingTrivia())
            .WithTrailingTrivia(targetExpr.GetTrailingTrivia());

        var newRoot = root.ReplaceNode(targetExpr, replacement);
        return document.WithSyntaxRoot(newRoot);
    }
}
