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
/// Provides a code fix provider for <c>RESULT007</c> — Missing ErrorEqualityComparer.Strict in collection or LINQ deduplication.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(HashSetErrorEqualityCodeFix)), Shared]
public sealed class HashSetErrorEqualityCodeFix : CodeFixProvider
{
    /// <inheritdoc/>
    public override ImmutableArray<string> FixableDiagnosticIds
        => ImmutableArray.Create(HashSetErrorEqualityAnalyzer.DiagnosticId);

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

        // Select the innermost target matching the diagnostic span so `new Wrapper(errors.Distinct())`
        // does not accidentally mutate the enclosing `new Wrapper(...)` constructor call!
        BaseObjectCreationExpressionSyntax? creation = null;
        InvocationExpressionSyntax? invocation = null;

        for (SyntaxNode? cur = node; cur != null; cur = cur.Parent)
        {
            if (cur is BaseObjectCreationExpressionSyntax objCreation)
            {
                creation = objCreation;
                break;
            }

            if (cur is InvocationExpressionSyntax inv)
            {
                invocation = inv;
                break;
            }
        }

        if (creation == null && invocation == null)
        {
            return;
        }

        string comparerPrefix = HasResultUsing(root)
            ? "ErrorEqualityComparer"
            : "global::EricksonLopez.Result.ErrorEqualityComparer";

        var semanticModel = await context.Document.GetSemanticModelAsync(context.CancellationToken).ConfigureAwait(false);

        context.RegisterCodeFix(
            CodeAction.Create(
                title: "Use ErrorEqualityComparer.Strict",
                createChangedDocument: _ => Task.FromResult(
                    ApplyComparerFix(context.Document, root, semanticModel, creation, invocation, $"{comparerPrefix}.Strict")),
                equivalenceKey: "UseStrictComparer"),
            diagnostic);

        context.RegisterCodeFix(
            CodeAction.Create(
                title: "Use ErrorEqualityComparer.Default",
                createChangedDocument: _ => Task.FromResult(
                    ApplyComparerFix(context.Document, root, semanticModel, creation, invocation, $"{comparerPrefix}.Default")),
                equivalenceKey: "UseDefaultComparer"),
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

    private static Document ApplyComparerFix(
        Document document,
        SyntaxNode root,
        SemanticModel? semanticModel,
        BaseObjectCreationExpressionSyntax? creation,
        InvocationExpressionSyntax? invocation,
        string comparerExpression)
    {
        var comparerExprSyntax = SyntaxFactory.ParseExpression(comparerExpression);

        if (creation != null)
        {
            var currentArgs = creation.ArgumentList ?? SyntaxFactory.ArgumentList();
            bool insertAsFirstComparer = IsImmutableFactoryExpectingFirstComparer(null, semanticModel);
            var newArgs = AddOrReplaceComparerArgument(currentArgs, comparerExprSyntax, semanticModel, insertAsFirstComparer);
            var newCreation = creation.WithArgumentList(newArgs);
            return document.WithSyntaxRoot(root.ReplaceNode(creation, newCreation));
        }

        var invArgs = invocation!.ArgumentList;
        bool immutableFirstArg = IsImmutableFactoryExpectingFirstComparer(invocation, semanticModel);
        var updatedArgs = AddOrReplaceComparerArgument(invArgs, comparerExprSyntax, semanticModel, immutableFirstArg);
        var newInvocation = invocation.WithArgumentList(updatedArgs);
        return document.WithSyntaxRoot(root.ReplaceNode(invocation, newInvocation));
    }

    private static bool IsImmutableFactoryExpectingFirstComparer(
        InvocationExpressionSyntax? invocation,
        SemanticModel? semanticModel)
    {
        if (invocation is null || semanticModel is null)
        {
            return false;
        }

        if (semanticModel.GetSymbolInfo(invocation).Symbol is IMethodSymbol method &&
            method.ContainingNamespace?.ToDisplayString() == "System.Collections.Immutable" &&
            (method.Name == "Create" || method.Name == "CreateRange"))
        {
            return true;
        }

        return false;
    }

    private static ArgumentListSyntax AddOrReplaceComparerArgument(
        ArgumentListSyntax currentArgs,
        ExpressionSyntax comparerExprSyntax,
        SemanticModel? semanticModel,
        bool insertFirstWhenAppending)
    {
        // Replace an explicit null/default comparer argument anywhere in the argument list if present
        for (int i = 0; i < currentArgs.Arguments.Count; i++)
        {
            var arg = currentArgs.Arguments[i];
            if (!IsNullOrDefaultExpression(arg.Expression))
            {
                continue;
            }

            bool isComparerSlot = semanticModel is not null &&
                semanticModel.GetTypeInfo(arg.Expression).ConvertedType is INamedTypeSymbol named &&
                named.OriginalDefinition.MetadataName == "IEqualityComparer`1";

            if (isComparerSlot)
            {
                var replacement = SyntaxFactory.Argument(comparerExprSyntax).WithNameColon(arg.NameColon);
                return currentArgs.WithArguments(currentArgs.Arguments.Replace(arg, replacement));
            }
        }

        var newArg = SyntaxFactory.Argument(comparerExprSyntax);

        // If any existing argument uses named syntax (`capacity: 10`), preserve valid C# by naming `comparer:` when needed,
        // or inserting in valid positional order.
        bool hasNamedArgs = currentArgs.Arguments.Any(static a => a.NameColon is not null);
        if (hasNamedArgs)
        {
            newArg = newArg.WithNameColon(SyntaxFactory.NameColon(SyntaxFactory.IdentifierName("comparer")));
            return currentArgs.AddArguments(newArg);
        }

        if (insertFirstWhenAppending)
        {
            return currentArgs.WithArguments(currentArgs.Arguments.Insert(0, newArg));
        }

        return currentArgs.AddArguments(newArg);
    }

    private static bool IsNullOrDefaultExpression(ExpressionSyntax expression)
    {
        while (expression is ParenthesizedExpressionSyntax paren)
        {
            expression = paren.Expression;
        }

        if (expression is CastExpressionSyntax cast)
        {
            expression = cast.Expression;
        }

        return expression.IsKind(SyntaxKind.NullLiteralExpression) ||
               expression.IsKind(SyntaxKind.DefaultLiteralExpression) ||
               expression.IsKind(SyntaxKind.DefaultExpression);
    }
}
