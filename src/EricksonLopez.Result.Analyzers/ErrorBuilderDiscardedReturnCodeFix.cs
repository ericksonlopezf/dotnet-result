// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Composition;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace EricksonLopez.Result.Analyzers;

/// <summary>
/// Provides a code fix provider for <c>RESULT003</c> — ErrorBuilder discarded return value.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(ErrorBuilderDiscardedReturnCodeFix)), Shared]
public sealed class ErrorBuilderDiscardedReturnCodeFix : CodeFixProvider
{
    /// <inheritdoc/>
    public override ImmutableArray<string> FixableDiagnosticIds
        => ImmutableArray.Create(ErrorBuilderDiscardedReturnAnalyzer.DiagnosticId);

    /// <inheritdoc/>
    public override FixAllProvider GetFixAllProvider()
        => WellKnownFixAllProviders.BatchFixer;

    /// <inheritdoc/>
    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        if (root is null)
        {
            return;
        }

        var diagnostic = context.Diagnostics[0];
        var node = root.FindNode(diagnostic.Location.SourceSpan);

        ExpressionStatementSyntax? expressionStatement = null;
        ExpressionSyntax? targetRhsExpression = null;

        if (node.FirstAncestorOrSelf<ConditionalAccessExpressionSyntax>() is ConditionalAccessExpressionSyntax conditionalAccess &&
            conditionalAccess.Parent is ExpressionStatementSyntax conditionalStmt)
        {
            expressionStatement = conditionalStmt;
            targetRhsExpression = conditionalAccess;
        }
        else if (node.FirstAncestorOrSelf<InvocationExpressionSyntax>() is InvocationExpressionSyntax invocation &&
                 invocation.Parent is ExpressionStatementSyntax invStmt)
        {
            expressionStatement = invStmt;
            targetRhsExpression = invocation;
        }

        if (expressionStatement is null || targetRhsExpression is null)
        {
            return;
        }

        var semanticModel = await context.Document.GetSemanticModelAsync(context.CancellationToken).ConfigureAwait(false);

        string? writableReceiverName = targetRhsExpression is InvocationExpressionSyntax directInv
            ? TryGetWritableReceiverIdentifierName(directInv, semanticModel, context.CancellationToken)
            : null;

        if (writableReceiverName is not null)
        {
            context.RegisterCodeFix(
                CodeAction.Create(
                    title: $"Assign return value to '{writableReceiverName}'",
                    createChangedDocument: ct => AssignToExistingLocalAsync(
                        context.Document, root, expressionStatement, targetRhsExpression, writableReceiverName, ct),
                    equivalenceKey: $"RESULT003_Assign_{writableReceiverName}"),
                diagnostic);
        }
        else
        {
            string localName = GenerateUniqueLocalName(expressionStatement, semanticModel);
            context.RegisterCodeFix(
                CodeAction.Create(
                    title: $"Assign return value to a new local variable '{localName}'",
                    createChangedDocument: ct => IntroduceLocalVariableAsync(
                        context.Document, root, expressionStatement, targetRhsExpression, localName, ct),
                    equivalenceKey: "RESULT003_IntroduceLocal"),
                diagnostic);
        }
    }

    private static Task<Document> AssignToExistingLocalAsync(
        Document document,
        SyntaxNode root,
        ExpressionStatementSyntax expressionStatement,
        ExpressionSyntax rhsExpression,
        string receiverName,
        CancellationToken cancellationToken)
    {
        var receiverIdentifier = SyntaxFactory.IdentifierName(receiverName);
        var assignment = SyntaxFactory.AssignmentExpression(
            SyntaxKind.SimpleAssignmentExpression,
            left: receiverIdentifier,
            right: rhsExpression.WithoutLeadingTrivia());

        var newStatement = SyntaxFactory.ExpressionStatement(assignment)
            .WithLeadingTrivia(expressionStatement.GetLeadingTrivia())
            .WithTrailingTrivia(expressionStatement.GetTrailingTrivia());

        var newRoot = root.ReplaceNode(expressionStatement, newStatement);
        return Task.FromResult(document.WithSyntaxRoot(newRoot));
    }

    private static Task<Document> IntroduceLocalVariableAsync(
        Document document,
        SyntaxNode root,
        ExpressionStatementSyntax expressionStatement,
        ExpressionSyntax rhsExpression,
        string localName,
        CancellationToken cancellationToken)
    {
        var varDeclaration = SyntaxFactory.LocalDeclarationStatement(
            SyntaxFactory.VariableDeclaration(
                SyntaxFactory.IdentifierName("var").WithTrailingTrivia(SyntaxFactory.Space))
            .WithVariables(
                SyntaxFactory.SingletonSeparatedList(
                    SyntaxFactory.VariableDeclarator(
                        SyntaxFactory.Identifier(localName))
                    .WithInitializer(
                        SyntaxFactory.EqualsValueClause(rhsExpression.WithoutLeadingTrivia())))));

        var newStatement = varDeclaration
            .WithLeadingTrivia(expressionStatement.GetLeadingTrivia())
            .WithTrailingTrivia(expressionStatement.GetTrailingTrivia());

        var newRoot = root.ReplaceNode(expressionStatement, newStatement);
        return Task.FromResult(document.WithSyntaxRoot(newRoot));
    }

    private static string? TryGetWritableReceiverIdentifierName(
        InvocationExpressionSyntax invocation,
        SemanticModel? semanticModel,
        CancellationToken cancellationToken)
    {
        if (invocation.Expression is not MemberAccessExpressionSyntax { Expression: IdentifierNameSyntax identifierName })
        {
            return null;
        }

        if (semanticModel is null)
        {
            return identifierName.Identifier.Text;
        }

        var symbol = semanticModel.GetSymbolInfo(identifierName, cancellationToken).Symbol;
        return symbol switch
        {
            ILocalSymbol { IsConst: false } => identifierName.Identifier.Text,
            IParameterSymbol { RefKind: RefKind.None or RefKind.Ref or RefKind.Out } => identifierName.Identifier.Text,
            IFieldSymbol { IsReadOnly: false, IsConst: false } => identifierName.Identifier.Text,
            IPropertySymbol { SetMethod: { IsInitOnly: false } setMethod }
                when semanticModel.IsAccessible(invocation.SpanStart, setMethod) => identifierName.Identifier.Text,
            _ => null
        };
    }

    private static string GenerateUniqueLocalName(
        ExpressionStatementSyntax expressionStatement,
        SemanticModel? semanticModel)
    {
        const string baseName = "builder";
        var usedNames = new HashSet<string>(StringComparer.Ordinal);

        if (semanticModel is not null)
        {
            foreach (var sym in semanticModel.LookupSymbols(expressionStatement.SpanStart))
            {
                if (sym is ILocalSymbol or IParameterSymbol or IRangeVariableSymbol)
                {
                    usedNames.Add(sym.Name);
                }
            }
        }

        var enclosingMember = expressionStatement.FirstAncestorOrSelf<MemberDeclarationSyntax>();
        if (enclosingMember is not null)
        {
            foreach (var declarator in enclosingMember.DescendantNodes().OfType<VariableDeclaratorSyntax>())
            {
                usedNames.Add(declarator.Identifier.ValueText);
            }

            foreach (var parameter in enclosingMember.DescendantNodes().OfType<ParameterSyntax>())
            {
                usedNames.Add(parameter.Identifier.ValueText);
            }
        }

        if (!usedNames.Contains(baseName))
        {
            return baseName;
        }

        int index = 2;
        while (usedNames.Contains(baseName + index))
        {
            index++;
        }

        return baseName + index;
    }
}
