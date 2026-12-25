// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace EricksonLopez.Result.Analyzers;

/// <summary>
/// Represents a Roslyn diagnostic analyzer (RESULT014) that warns when an uninitialized <c>Result</c>
/// (e.g., <c>default(Result)</c>, <c>new Result()</c>, or an uninitialized local/private field) is evaluated in a boolean condition.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class DefaultResultBooleanConditionAnalyzer : DiagnosticAnalyzer
{
    /// <summary>Gets the diagnostic identifier for this analyzer rule.</summary>
    public const string DiagnosticId = "RESULT014";

    private static readonly DiagnosticDescriptor Rule = new(
        id: DiagnosticId,
        title: "Potentially uninitialized Result used in boolean condition",
        messageFormat: "Expression '{0}' is a potentially uninitialized Result used in a boolean condition",
        category: "Reliability",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Evaluating an uninitialized Result in a boolean condition invokes operator true on default(Result), which silently evaluates to false.",
        helpLinkUri: "https://github.com/ericksonlopezf/dotnet-result/blob/main/docs/analyzers.md#result014");

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics
        => ImmutableArray.Create(Rule);

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);

        context.RegisterCompilationStartAction(compilationContext =>
        {
            var uninitPrivateFieldsCache = new ConcurrentDictionary<INamedTypeSymbol, ImmutableHashSet<IFieldSymbol>>(SymbolEqualityComparer.Default);

            compilationContext.RegisterSyntaxNodeAction(
                nodeContext => AnalyzeExecutableBlock(nodeContext, uninitPrivateFieldsCache),
                SyntaxKind.MethodDeclaration,
                SyntaxKind.ConstructorDeclaration,
                SyntaxKind.GetAccessorDeclaration,
                SyntaxKind.SetAccessorDeclaration,
                SyntaxKind.InitAccessorDeclaration);
        });
    }

    private static void AnalyzeExecutableBlock(
        SyntaxNodeAnalysisContext context,
        ConcurrentDictionary<INamedTypeSymbol, ImmutableHashSet<IFieldSymbol>> uninitPrivateFieldsCache)
    {
        var semanticModel = context.SemanticModel;
        var containingType = context.ContainingSymbol?.ContainingType;
        var uninitPrivateFields = containingType is not null
            ? uninitPrivateFieldsCache.GetOrAdd(containingType, t => ComputeUninitializedPrivateFields(t, semanticModel))
            : ImmutableHashSet<IFieldSymbol>.Empty;

        var defaultLocals = new HashSet<ILocalSymbol>(SymbolEqualityComparer.Default);
        WalkSyntaxInOrder(context.Node, semanticModel, defaultLocals, uninitPrivateFields, context);
    }

    private static void WalkSyntaxInOrder(
        SyntaxNode node,
        SemanticModel semanticModel,
        HashSet<ILocalSymbol> defaultLocals,
        ImmutableHashSet<IFieldSymbol> uninitPrivateFields,
        SyntaxNodeAnalysisContext context)
    {
        switch (node)
        {
            case LocalDeclarationStatementSyntax localDecl:
                foreach (var variable in localDecl.Declaration.Variables)
                {
                    if (variable.Initializer is not null)
                    {
                        WalkSyntaxInOrder(variable.Initializer.Value, semanticModel, defaultLocals, uninitPrivateFields, context);
                    }

                    if (semanticModel.GetDeclaredSymbol(variable, context.CancellationToken) is ILocalSymbol localSymbol &&
                        IsCanonicalResultType(localSymbol.Type))
                    {
                        if (variable.Initializer is null || IsDefaultOrParameterlessResultCreation(variable.Initializer.Value, semanticModel))
                        {
                            defaultLocals.Add(localSymbol);
                        }
                    }
                }
                return;

            case AssignmentExpressionSyntax assignment:
                WalkSyntaxInOrder(assignment.Right, semanticModel, defaultLocals, uninitPrivateFields, context);
                if (UnwrapSymbolTarget(assignment.Left, semanticModel) is ILocalSymbol assignedLocal &&
                    IsCanonicalResultType(assignedLocal.Type))
                {
                    if (IsDefaultOrParameterlessResultCreation(assignment.Right, semanticModel))
                    {
                        defaultLocals.Add(assignedLocal);
                    }
                    else
                    {
                        defaultLocals.Remove(assignedLocal);
                    }
                }
                return;

            case ArgumentSyntax argument when argument.RefKindKeyword.IsKind(SyntaxKind.OutKeyword) || argument.RefKindKeyword.IsKind(SyntaxKind.RefKeyword):
                if (UnwrapSymbolTarget(argument.Expression, semanticModel) is ILocalSymbol outLocal)
                {
                    defaultLocals.Remove(outLocal);
                }
                return;

            case IfStatementSyntax ifStmt:
                CheckConditionExpression(ifStmt.Condition, semanticModel, defaultLocals, uninitPrivateFields, context);
                WalkSyntaxInOrder(ifStmt.Condition, semanticModel, defaultLocals, uninitPrivateFields, context);
                var thenLocals = new HashSet<ILocalSymbol>(defaultLocals, SymbolEqualityComparer.Default);
                WalkSyntaxInOrder(ifStmt.Statement, semanticModel, thenLocals, uninitPrivateFields, context);
                bool thenTerminates = StatementAlwaysExits(ifStmt.Statement);
                if (ifStmt.Else is not null)
                {
                    var elseLocals = new HashSet<ILocalSymbol>(defaultLocals, SymbolEqualityComparer.Default);
                    WalkSyntaxInOrder(ifStmt.Else, semanticModel, elseLocals, uninitPrivateFields, context);
                    bool elseTerminates = StatementAlwaysExits(ifStmt.Else.Statement);
                    defaultLocals.Clear();
                    if (!thenTerminates)
                    {
                        defaultLocals.UnionWith(thenLocals);
                    }
                    if (!elseTerminates)
                    {
                        defaultLocals.UnionWith(elseLocals);
                    }
                }
                else if (!thenTerminates)
                {
                    defaultLocals.UnionWith(thenLocals);
                }
                return;

            case WhileStatementSyntax whileStmt:
                CheckConditionExpression(whileStmt.Condition, semanticModel, defaultLocals, uninitPrivateFields, context);
                WalkSyntaxInOrder(whileStmt.Condition, semanticModel, defaultLocals, uninitPrivateFields, context);
                WalkSyntaxInOrder(whileStmt.Statement, semanticModel, defaultLocals, uninitPrivateFields, context);
                return;

            case DoStatementSyntax doStmt:
                WalkSyntaxInOrder(doStmt.Statement, semanticModel, defaultLocals, uninitPrivateFields, context);
                CheckConditionExpression(doStmt.Condition, semanticModel, defaultLocals, uninitPrivateFields, context);
                WalkSyntaxInOrder(doStmt.Condition, semanticModel, defaultLocals, uninitPrivateFields, context);
                return;

            case ForStatementSyntax forStmt:
                foreach (var init in forStmt.Initializers)
                {
                    WalkSyntaxInOrder(init, semanticModel, defaultLocals, uninitPrivateFields, context);
                }
                if (forStmt.Declaration is not null)
                {
                    WalkSyntaxInOrder(forStmt.Declaration, semanticModel, defaultLocals, uninitPrivateFields, context);
                }
                if (forStmt.Condition is not null)
                {
                    CheckConditionExpression(forStmt.Condition, semanticModel, defaultLocals, uninitPrivateFields, context);
                    WalkSyntaxInOrder(forStmt.Condition, semanticModel, defaultLocals, uninitPrivateFields, context);
                }
                WalkSyntaxInOrder(forStmt.Statement, semanticModel, defaultLocals, uninitPrivateFields, context);
                foreach (var inc in forStmt.Incrementors)
                {
                    WalkSyntaxInOrder(inc, semanticModel, defaultLocals, uninitPrivateFields, context);
                }
                return;

            case ConditionalExpressionSyntax ternary:
                CheckConditionExpression(ternary.Condition, semanticModel, defaultLocals, uninitPrivateFields, context);
                WalkSyntaxInOrder(ternary.Condition, semanticModel, defaultLocals, uninitPrivateFields, context);
                WalkSyntaxInOrder(ternary.WhenTrue, semanticModel, defaultLocals, uninitPrivateFields, context);
                WalkSyntaxInOrder(ternary.WhenFalse, semanticModel, defaultLocals, uninitPrivateFields, context);
                return;
        }

        foreach (var child in node.ChildNodes())
        {
            WalkSyntaxInOrder(child, semanticModel, defaultLocals, uninitPrivateFields, context);
        }
    }

    private static void CheckConditionExpression(
        ExpressionSyntax condition,
        SemanticModel semanticModel,
        HashSet<ILocalSymbol> defaultLocals,
        ImmutableHashSet<IFieldSymbol> uninitPrivateFields,
        SyntaxNodeAnalysisContext context)
    {
        var current = UnwrapParentheses(condition);

        if (current is BinaryExpressionSyntax binary &&
            (binary.IsKind(SyntaxKind.LogicalAndExpression) || binary.IsKind(SyntaxKind.LogicalOrExpression)))
        {
            CheckConditionExpression(binary.Left, semanticModel, defaultLocals, uninitPrivateFields, context);
            CheckConditionExpression(binary.Right, semanticModel, defaultLocals, uninitPrivateFields, context);
            return;
        }

        var inner = UnwrapParenthesesAndResultCast(current, semanticModel);
        var exprType = semanticModel.GetTypeInfo(current).Type ?? semanticModel.GetTypeInfo(inner).Type;
        if (!IsCanonicalNonGenericResultType(exprType))
        {
            return;
        }

        if (IsDefaultOrParameterlessResultCreation(inner, semanticModel))
        {
            context.ReportDiagnostic(Diagnostic.Create(Rule, current.GetLocation(), current.ToString()));
        }

        var symbol = UnwrapSymbolTarget(inner, semanticModel);
        if (symbol is ILocalSymbol local && defaultLocals.Contains(local))
        {
            context.ReportDiagnostic(Diagnostic.Create(Rule, current.GetLocation(), local.Name));
        }
        else if (symbol is IFieldSymbol field && uninitPrivateFields.Contains(field))
        {
            context.ReportDiagnostic(Diagnostic.Create(Rule, current.GetLocation(), field.Name));
        }
    }

    private static ImmutableHashSet<IFieldSymbol> ComputeUninitializedPrivateFields(
        INamedTypeSymbol typeSymbol,
        SemanticModel activeSemanticModel)
    {
        var candidateFields = new Dictionary<string, IFieldSymbol>(StringComparer.Ordinal);

        foreach (var member in typeSymbol.GetMembers())
        {
            if (member is IFieldSymbol field &&
                field.DeclaredAccessibility == Accessibility.Private &&
                !field.IsImplicitlyDeclared &&
                !field.IsConst &&
                IsCanonicalResultType(field.Type))
            {
                bool hasNonDefaultInitializer = false;
                foreach (var syntaxRef in field.DeclaringSyntaxReferences)
                {
                    if (syntaxRef.GetSyntax() is VariableDeclaratorSyntax declarator && declarator.Initializer is not null)
                    {
                        bool isDefault = declarator.SyntaxTree == activeSemanticModel.SyntaxTree
                            ? IsDefaultOrParameterlessResultCreation(declarator.Initializer.Value, activeSemanticModel)
                            : IsSyntacticDefaultOrParameterlessCreation(declarator.Initializer.Value);
                        if (!isDefault)
                        {
                            hasNonDefaultInitializer = true;
                        }
                    }
                }

                if (!hasNonDefaultInitializer)
                {
                    candidateFields[field.Name] = field;
                }
            }
        }

        foreach (var typeDeclRef in typeSymbol.DeclaringSyntaxReferences)
        {
            var root = typeDeclRef.GetSyntax();
            bool sameTree = root.SyntaxTree == activeSemanticModel.SyntaxTree;

            foreach (var descendant in root.DescendantNodes())
            {
                if (descendant is AssignmentExpressionSyntax assignment)
                {
                    if (sameTree)
                    {
                        if (UnwrapSymbolTarget(assignment.Left, activeSemanticModel) is IFieldSymbol assignedField &&
                            candidateFields.ContainsKey(assignedField.Name) &&
                            !IsDefaultOrParameterlessResultCreation(assignment.Right, activeSemanticModel))
                        {
                            candidateFields.Remove(assignedField.Name);
                        }
                    }
                    else if (TryGetSyntacticFieldName(assignment.Left) is string fieldName &&
                             candidateFields.ContainsKey(fieldName) &&
                             !IsSyntacticDefaultOrParameterlessCreation(assignment.Right))
                    {
                        candidateFields.Remove(fieldName);
                    }
                }
                else if (descendant is ArgumentSyntax arg &&
                         (arg.RefKindKeyword.IsKind(SyntaxKind.OutKeyword) || arg.RefKindKeyword.IsKind(SyntaxKind.RefKeyword)))
                {
                    if (sameTree)
                    {
                        if (UnwrapSymbolTarget(arg.Expression, activeSemanticModel) is IFieldSymbol outField)
                        {
                            candidateFields.Remove(outField.Name);
                        }
                    }
                    else if (TryGetSyntacticFieldName(arg.Expression) is string outFieldName)
                    {
                        candidateFields.Remove(outFieldName);
                    }
                }
            }
        }

        return candidateFields.Values.ToImmutableHashSet<IFieldSymbol>(SymbolEqualityComparer.Default);
    }

    private static string? TryGetSyntacticFieldName(ExpressionSyntax expr)
    {
        expr = UnwrapParentheses(expr);
        if (expr is IdentifierNameSyntax id)
        {
            return id.Identifier.ValueText;
        }

        if (expr is MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax } memberAccess)
        {
            return memberAccess.Name.Identifier.ValueText;
        }

        return null;
    }

    private static bool IsSyntacticDefaultOrParameterlessCreation(ExpressionSyntax expr)
    {
        expr = UnwrapParentheses(expr);
        if (expr is LiteralExpressionSyntax literal && literal.IsKind(SyntaxKind.DefaultLiteralExpression))
        {
            return true;
        }

        if (expr is DefaultExpressionSyntax)
        {
            return true;
        }

        if (expr is ObjectCreationExpressionSyntax objCreate &&
            (objCreate.ArgumentList is null || objCreate.ArgumentList.Arguments.Count == 0) &&
            objCreate.Initializer is null)
        {
            return true;
        }

        if (expr is ImplicitObjectCreationExpressionSyntax implicitCreate &&
            implicitCreate.ArgumentList.Arguments.Count == 0 &&
            implicitCreate.Initializer is null)
        {
            return true;
        }

        return false;
    }

    private static bool StatementAlwaysExits(StatementSyntax statement)
    {
        return statement switch
        {
            ReturnStatementSyntax or ThrowStatementSyntax or BreakStatementSyntax or ContinueStatementSyntax => true,
            BlockSyntax block when block.Statements.Count > 0 => StatementAlwaysExits(block.Statements[block.Statements.Count - 1]),
            _ => false
        };
    }

    private static ExpressionSyntax UnwrapParentheses(ExpressionSyntax expr)
    {
        while (expr is ParenthesizedExpressionSyntax paren)
        {
            expr = paren.Expression;
        }

        return expr;
    }

    private static ExpressionSyntax UnwrapParenthesesAndResultCast(
        ExpressionSyntax expr,
        SemanticModel semanticModel)
    {
        while (true)
        {
            if (expr is ParenthesizedExpressionSyntax paren)
            {
                expr = paren.Expression;
                continue;
            }

            if (expr is CastExpressionSyntax cast)
            {
                var castType = semanticModel.GetTypeInfo(cast.Type).Type;
                if (IsCanonicalNonGenericResultType(castType))
                {
                    expr = cast.Expression;
                    continue;
                }
            }

            break;
        }

        return expr;
    }

    private static ISymbol? UnwrapSymbolTarget(ExpressionSyntax expr, SemanticModel semanticModel)
    {
        expr = UnwrapParentheses(expr);
        return semanticModel.GetSymbolInfo(expr).Symbol;
    }

    private static bool IsDefaultOrParameterlessResultCreation(ExpressionSyntax expr, SemanticModel semanticModel)
    {
        expr = UnwrapParentheses(expr);
        if (expr is LiteralExpressionSyntax literal && literal.IsKind(SyntaxKind.DefaultLiteralExpression))
        {
            var type = semanticModel.GetTypeInfo(expr).ConvertedType;
            return IsCanonicalResultType(type);
        }

        if (expr is DefaultExpressionSyntax defaultExpr)
        {
            var type = semanticModel.GetTypeInfo(defaultExpr.Type).Type;
            return IsCanonicalResultType(type);
        }

        if (expr is ObjectCreationExpressionSyntax objCreate &&
            (objCreate.ArgumentList is null || objCreate.ArgumentList.Arguments.Count == 0) &&
            objCreate.Initializer is null)
        {
            var type = semanticModel.GetTypeInfo(objCreate).Type;
            return IsCanonicalResultType(type);
        }

        if (expr is ImplicitObjectCreationExpressionSyntax implicitCreate &&
            implicitCreate.ArgumentList.Arguments.Count == 0 &&
            implicitCreate.Initializer is null)
        {
            var type = semanticModel.GetTypeInfo(implicitCreate).ConvertedType;
            return IsCanonicalResultType(type);
        }

        return false;
    }

    private static bool IsCanonicalNonGenericResultType(ITypeSymbol? type)
    {
        if (type is not INamedTypeSymbol named || named.Arity != 0)
        {
            return false;
        }

        return string.Equals(named.Name, "Result", StringComparison.Ordinal) &&
               string.Equals(named.ContainingNamespace?.ToDisplayString(), "EricksonLopez.Result", StringComparison.Ordinal);
    }

    private static bool IsCanonicalResultType(ITypeSymbol? type)
    {
        if (type is not INamedTypeSymbol named)
        {
            return false;
        }

        return string.Equals(named.Name, "Result", StringComparison.Ordinal) &&
               (named.Arity == 0 || named.Arity == 1) &&
               string.Equals(named.ContainingNamespace?.ToDisplayString(), "EricksonLopez.Result", StringComparison.Ordinal);
    }
}
