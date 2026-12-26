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
/// Provides a code fix provider for <c>RESULT004</c> — rewrites capturing lambdas into zero-allocation
/// <c>TState</c> overloads with <c>static</c> lambdas.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(ClosureCaptureCodeFix)), Shared]
public sealed class ClosureCaptureCodeFix : CodeFixProvider
{
    /// <inheritdoc/>
    public override ImmutableArray<string> FixableDiagnosticIds
        => ImmutableArray.Create(ClosureCaptureAnalyzer.DiagnosticId);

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

        var semanticModel = await context.Document.GetSemanticModelAsync(context.CancellationToken).ConfigureAwait(false);
        if (semanticModel is null)
        {
            return;
        }

        var diagnostic = context.Diagnostics[0];
        var node = root.FindNode(diagnostic.Location.SourceSpan);
        var invocation = node.FirstAncestorOrSelf<InvocationExpressionSyntax>()
            ?? node.DescendantNodes().OfType<InvocationExpressionSyntax>().FirstOrDefault();
        if (invocation is null)
        {
            return;
        }

        if (!TryBuildRewritePlan(invocation, semanticModel, out var plan, context.CancellationToken))
        {
            return;
        }

        context.RegisterCodeFix(
            CodeAction.Create(
                title: "Rewrite using TState overload",
                createChangedDocument: _ => Task.FromResult(ApplyTStateRewrite(context.Document, root, invocation, semanticModel, plan)),
                equivalenceKey: "ClosureCaptureCodeFix_TState"),
            diagnostic);
    }

    private static bool TryBuildRewritePlan(
        InvocationExpressionSyntax invocation,
        SemanticModel semanticModel,
        out RewritePlan plan,
        CancellationToken cancellationToken)
    {
        plan = default;

        // Disallow anonymous `delegate { }` syntax and Named Arguments before state insertion when unsafe
        var lambdas = new List<LambdaExpressionSyntax>();
        foreach (var arg in invocation.ArgumentList.Arguments)
        {
            if (arg.Expression is AnonymousMethodExpressionSyntax)
            {
                return false;
            }

            if (arg.Expression is LambdaExpressionSyntax lambda &&
                !lambda.Modifiers.Any(SyntaxKind.StaticKeyword))
            {
                if (lambda.DescendantNodes().OfType<BaseExpressionSyntax>().Any())
                {
                    return false;
                }

                // A static lambda cannot invoke an enclosing non-static local function (CS8821).
                foreach (var id in lambda.DescendantNodes().OfType<SimpleNameSyntax>())
                {
                    if (semanticModel.GetSymbolInfo(id, cancellationToken).Symbol is IMethodSymbol
                        {
                            MethodKind: MethodKind.LocalFunction,
                            IsStatic: false
                        })
                    {
                        return false;
                    }
                }

                lambdas.Add(lambda);
            }
        }

        if (lambdas.Count == 0)
        {
            return false;
        }

        var symbolInfo = semanticModel.GetSymbolInfo(invocation, cancellationToken);
        var methodSymbol = symbolInfo.Symbol as IMethodSymbol
            ?? symbolInfo.CandidateSymbols.OfType<IMethodSymbol>().FirstOrDefault();

        int stateInsertIndex = 0;
        if (methodSymbol is not null)
        {
            if (!HasMatchingStateOverload(methodSymbol))
            {
                return false;
            }

            if (methodSymbol.IsExtensionMethod && methodSymbol.MethodKind == MethodKind.Ordinary)
            {
                stateInsertIndex = 1;
            }
        }
        else if (invocation.Expression is not MemberAccessExpressionSyntax)
        {
            return false;
        }

        var captures = new List<CapturedValue>();
        var seenSymbols = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
        bool hasThis = false;
        ITypeSymbol? thisType = null;

        foreach (var lambda in lambdas)
        {
            var dataFlow = semanticModel.AnalyzeDataFlow(lambda);
            if (dataFlow is null || !dataFlow.Succeeded)
            {
                return false;
            }

            var declaredInside = new HashSet<ISymbol>(dataFlow.VariablesDeclared, SymbolEqualityComparer.Default);
            var writtenInside = new HashSet<ISymbol>(dataFlow.WrittenInside, SymbolEqualityComparer.Default);

            foreach (var sym in dataFlow.ReadInside.Concat(dataFlow.WrittenInside))
            {
                if (declaredInside.Contains(sym) || sym is ILocalSymbol { IsConst: true })
                {
                    continue;
                }

                // If the lambda mutates an outer variable (`count++`), copying it into TState by value would alter semantics!
                if (writtenInside.Contains(sym))
                {
                    return false;
                }

                if (sym is IParameterSymbol { IsThis: true } thisParam)
                {
                    if (!hasThis)
                    {
                        hasThis = true;
                        thisType = thisParam.Type;
                    }
                    continue;
                }

                if (sym is IParameterSymbol { RefKind: not RefKind.None })
                {
                    return false;
                }

                if (sym is ILocalSymbol localSym)
                {
                    if (seenSymbols.Add(localSym))
                    {
                        captures.Add(new CapturedValue(localSym, localSym.Name, localSym.Type, IsThis: false));
                    }
                }
                else if (sym is IParameterSymbol paramSym)
                {
                    if (seenSymbols.Add(paramSym))
                    {
                        captures.Add(new CapturedValue(paramSym, paramSym.Name, paramSym.Type, IsThis: false));
                    }
                }
                else
                {
                    return false;
                }
            }
        }

        if (hasThis)
        {
            captures.Add(new CapturedValue(null, "self", thisType, IsThis: true));
        }

        // ValueTuple direct syntax cleanly supports 1..7 elements without nested Rest chains.
        if (captures.Count == 0 || captures.Count > 7)
        {
            return false;
        }

        var usedNames = CollectUsedIdentifiers(invocation, semanticModel);
        string baseStateParam = captures.Count == 1 && captures[0].IsThis ? "self" : "state";
        string stateParamName = ChooseUniqueIdentifier(baseStateParam, usedNames);

        plan = new RewritePlan(lambdas, captures, stateParamName, stateInsertIndex);
        return true;
    }

    private static Document ApplyTStateRewrite(
        Document document,
        SyntaxNode root,
        InvocationExpressionSyntax invocation,
        SemanticModel semanticModel,
        RewritePlan plan)
    {
        var lambdaReplacements = new Dictionary<LambdaExpressionSyntax, LambdaExpressionSyntax>();

        foreach (var lambda in plan.Lambdas)
        {
            var rewriter = new CapturedReferenceRewriter(semanticModel, plan.Captures, plan.StateParameterName, lambda);
            var rewrittenLambda = (LambdaExpressionSyntax)rewriter.Visit(lambda);
            var updatedLambda = PrependStateParameterAndMakeStatic(
                rewrittenLambda,
                lambda,
                plan.StateParameterName,
                plan.Captures,
                semanticModel);
            lambdaReplacements[lambda] = updatedLambda;
        }

        var updatedArguments = new List<ArgumentSyntax>(invocation.ArgumentList.Arguments.Count + 1);
        for (int i = 0; i < invocation.ArgumentList.Arguments.Count; i++)
        {
            if (i == plan.StateInsertIndex)
            {
                updatedArguments.Add(BuildStateArgument(plan.Captures, invocation.ArgumentList.Arguments[0].NameColon is not null));
            }

            var existingArg = invocation.ArgumentList.Arguments[i];
            if (existingArg.Expression is LambdaExpressionSyntax origLambda &&
                lambdaReplacements.TryGetValue(origLambda, out var newLambda))
            {
                existingArg = existingArg.WithExpression(newLambda);
            }

            updatedArguments.Add(existingArg);
        }

        var newArgList = invocation.ArgumentList.WithArguments(SyntaxFactory.SeparatedList(updatedArguments));
        var newInvocation = invocation.WithArgumentList(newArgList);
        return document.WithSyntaxRoot(root.ReplaceNode(invocation, newInvocation));
    }

    private static ArgumentSyntax BuildStateArgument(List<CapturedValue> captures, bool useNamedState)
    {
        ExpressionSyntax expr;
        if (captures.Count == 1)
        {
            var single = captures[0];
            expr = single.IsThis
                ? SyntaxFactory.ThisExpression()
                : SyntaxFactory.IdentifierName(SyntaxFactory.ParseToken(EscapeIdentifier(single.Name)));
        }
        else
        {
            var tupleArgs = new List<ArgumentSyntax>(captures.Count);
            foreach (var cap in captures)
            {
                if (cap.IsThis)
                {
                    tupleArgs.Add(
                        SyntaxFactory.Argument(SyntaxFactory.ThisExpression())
                            .WithNameColon(SyntaxFactory.NameColon(SyntaxFactory.IdentifierName(SyntaxFactory.ParseToken(cap.TupleElementName)))));
                }
                else
                {
                    var idExpr = SyntaxFactory.IdentifierName(SyntaxFactory.ParseToken(EscapeIdentifier(cap.Name)));
                    if (cap.TupleElementName != cap.Name)
                    {
                        tupleArgs.Add(
                            SyntaxFactory.Argument(idExpr)
                                .WithNameColon(SyntaxFactory.NameColon(SyntaxFactory.IdentifierName(SyntaxFactory.ParseToken(cap.TupleElementName)))));
                    }
                    else
                    {
                        tupleArgs.Add(SyntaxFactory.Argument(idExpr));
                    }
                }
            }

            expr = SyntaxFactory.TupleExpression(SyntaxFactory.SeparatedList(tupleArgs));
        }

        var arg = SyntaxFactory.Argument(expr);
        if (useNamedState)
        {
            arg = arg.WithNameColon(SyntaxFactory.NameColon(SyntaxFactory.IdentifierName("state")));
        }

        return arg;
    }

    private static ParenthesizedLambdaExpressionSyntax PrependStateParameterAndMakeStatic(
        LambdaExpressionSyntax rewrittenLambda,
        LambdaExpressionSyntax originalLambdaForModel,
        string stateParamName,
        List<CapturedValue> captures,
        SemanticModel semanticModel)
    {
        var staticToken = SyntaxFactory.Token(SyntaxKind.StaticKeyword).WithTrailingTrivia(SyntaxFactory.Space);

        if (rewrittenLambda is SimpleLambdaExpressionSyntax simple)
        {
            var stateParam = SyntaxFactory.Parameter(SyntaxFactory.Identifier(stateParamName));
            var existingParam = simple.Parameter.WithoutTrivia();
            var paramList = SyntaxFactory.ParameterList(
                SyntaxFactory.SeparatedList(new[] { stateParam, existingParam }));

            var modifiers = simple.Modifiers.Insert(0, staticToken);
            return SyntaxFactory.ParenthesizedLambdaExpression(
                attributeLists: simple.AttributeLists,
                modifiers: modifiers,
                returnType: null,
                parameterList: paramList.WithTrailingTrivia(SyntaxFactory.Space),
                arrowToken: simple.ArrowToken,
                block: simple.Block,
                expressionBody: simple.ExpressionBody)
                .WithLeadingTrivia(simple.GetLeadingTrivia())
                .WithTrailingTrivia(simple.GetTrailingTrivia());
        }

        var paren = (ParenthesizedLambdaExpressionSyntax)rewrittenLambda;
        bool requiresExplicitType = paren.ParameterList.Parameters.Any(static p => p.Type is not null);

        var newStateParam = SyntaxFactory.Parameter(SyntaxFactory.Identifier(stateParamName));
        if (requiresExplicitType)
        {
            var stateTypeSyntax = BuildExplicitStateTypeSyntax(captures, semanticModel, originalLambdaForModel.SpanStart);
            if (stateTypeSyntax is not null)
            {
                newStateParam = newStateParam.WithType(stateTypeSyntax.WithTrailingTrivia(SyntaxFactory.Space));
            }
        }

        var newParams = paren.ParameterList.Parameters.Insert(0, newStateParam);
        var updatedModifiers = paren.Modifiers.Insert(0, staticToken);

        return paren
            .WithModifiers(updatedModifiers)
            .WithParameterList(paren.ParameterList.WithParameters(newParams));
    }

    private static TypeSyntax? BuildExplicitStateTypeSyntax(
        List<CapturedValue> captures,
        SemanticModel semanticModel,
        int position)
    {
        if (captures.Count == 1)
        {
            var type = captures[0].Type;
            return type is not null
                ? SyntaxFactory.ParseTypeName(type.ToMinimalDisplayString(semanticModel, position))
                : null;
        }

        var elements = new List<TupleElementSyntax>(captures.Count);
        foreach (var cap in captures)
        {
            if (cap.Type is null)
            {
                return null;
            }

            var elemType = SyntaxFactory.ParseTypeName(cap.Type.ToMinimalDisplayString(semanticModel, position))
                .WithTrailingTrivia(SyntaxFactory.Space);
            elements.Add(SyntaxFactory.TupleElement(elemType, SyntaxFactory.ParseToken(cap.TupleElementName)));
        }

        return SyntaxFactory.TupleType(SyntaxFactory.SeparatedList(elements));
    }

    private static bool HasMatchingStateOverload(IMethodSymbol method)
    {
        var orig = method.ReducedFrom ?? method.OriginalDefinition;
        int expectedParamCount = orig.Parameters.Length + 1;
        int expectedTypeArity = orig.TypeParameters.Length + 1;
        int stateParamSlot = orig.IsExtensionMethod ? 1 : 0;

        foreach (var candidate in orig.ContainingType.GetMembers(orig.Name).OfType<IMethodSymbol>())
        {
            if (candidate.Parameters.Length == expectedParamCount &&
                candidate.TypeParameters.Length == expectedTypeArity &&
                candidate.Parameters[stateParamSlot].Name == "state" &&
                candidate.Parameters[stateParamSlot].Type.TypeKind == TypeKind.TypeParameter)
            {
                return true;
            }
        }

        return false;
    }

    private static HashSet<string> CollectUsedIdentifiers(InvocationExpressionSyntax invocation, SemanticModel semanticModel)
    {
        var used = new HashSet<string>(StringComparer.Ordinal);
        foreach (var sym in semanticModel.LookupSymbols(invocation.SpanStart))
        {
            if (sym is ILocalSymbol or IParameterSymbol or IRangeVariableSymbol)
            {
                used.Add(sym.Name);
            }
        }

        foreach (var id in invocation.DescendantTokens().Where(static t => t.IsKind(SyntaxKind.IdentifierToken)))
        {
            used.Add(id.ValueText);
        }

        return used;
    }

    private static string ChooseUniqueIdentifier(string baseName, HashSet<string> usedNames)
    {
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

    private static string EscapeIdentifier(string identifier)
    {
        return SyntaxFacts.GetKeywordKind(identifier) != SyntaxKind.None
            ? "@" + identifier
            : identifier;
    }

    private readonly struct CapturedValue
    {
        public readonly ISymbol? Symbol;
        public readonly string Name;
        public readonly ITypeSymbol? Type;
        public readonly bool IsThis;
        public readonly string TupleElementName;

        public CapturedValue(ISymbol? symbol, string name, ITypeSymbol? type, bool IsThis)
        {
            Symbol = symbol;
            Name = name;
            Type = type;
            this.IsThis = IsThis;
            TupleElementName = EscapeIdentifier(name);
        }
    }

    private readonly struct RewritePlan
    {
        public readonly List<LambdaExpressionSyntax> Lambdas;
        public readonly List<CapturedValue> Captures;
        public readonly string StateParameterName;
        public readonly int StateInsertIndex;

        public RewritePlan(
            List<LambdaExpressionSyntax> lambdas,
            List<CapturedValue> captures,
            string stateParameterName,
            int stateInsertIndex)
        {
            Lambdas = lambdas;
            Captures = captures;
            StateParameterName = stateParameterName;
            StateInsertIndex = stateInsertIndex;
        }
    }

    private sealed class CapturedReferenceRewriter : CSharpSyntaxRewriter
    {
        private readonly SemanticModel _semanticModel;
        private readonly List<CapturedValue> _captures;
        private readonly string _stateParamName;
        private readonly LambdaExpressionSyntax _rootLambda;

        public CapturedReferenceRewriter(
            SemanticModel semanticModel,
            List<CapturedValue> captures,
            string stateParamName,
            LambdaExpressionSyntax rootLambda)
        {
            _semanticModel = semanticModel;
            _captures = captures;
            _stateParamName = stateParamName;
            _rootLambda = rootLambda;
        }

        public override SyntaxNode? VisitThisExpression(ThisExpressionSyntax node)
        {
            if (TryGetThisReplacement(out var replacement))
            {
                return replacement
                    .WithLeadingTrivia(node.GetLeadingTrivia())
                    .WithTrailingTrivia(node.GetTrailingTrivia());
            }

            return base.VisitThisExpression(node);
        }

        public override SyntaxNode? VisitIdentifierName(IdentifierNameSyntax node)
        {
            if (IsRightHandMemberOrLabelName(node))
            {
                return base.VisitIdentifierName(node);
            }

            var symbol = _semanticModel.GetSymbolInfo(node).Symbol;
            if (symbol is not null)
            {
                for (int i = 0; i < _captures.Count; i++)
                {
                    var cap = _captures[i];
                    if (!cap.IsThis && SymbolEqualityComparer.Default.Equals(cap.Symbol, symbol))
                    {
                        return BuildCaptureAccessExpression(cap)
                            .WithLeadingTrivia(node.GetLeadingTrivia())
                            .WithTrailingTrivia(node.GetTrailingTrivia());
                    }
                }

                // Implicit `this` instance member reference (`_field`, `Prop`, `Compute(x)`)
                if (IsImplicitThisInstanceMember(node, symbol) && TryGetThisReplacement(out var thisExpr))
                {
                    return SyntaxFactory.MemberAccessExpression(
                        SyntaxKind.SimpleMemberAccessExpression,
                        thisExpr,
                        node.WithoutTrivia())
                        .WithLeadingTrivia(node.GetLeadingTrivia())
                        .WithTrailingTrivia(node.GetTrailingTrivia());
                }
            }

            return base.VisitIdentifierName(node);
        }

        public override SyntaxNode? VisitGenericName(GenericNameSyntax node)
        {
            var visited = (GenericNameSyntax)base.VisitGenericName(node)!;
            if (IsRightHandMemberOrLabelName(node))
            {
                return visited;
            }

            var symbol = _semanticModel.GetSymbolInfo(node).Symbol;
            if (symbol is not null &&
                IsImplicitThisInstanceMember(node, symbol) &&
                TryGetThisReplacement(out var thisExpr))
            {
                return SyntaxFactory.MemberAccessExpression(
                    SyntaxKind.SimpleMemberAccessExpression,
                    thisExpr,
                    visited.WithoutTrivia())
                    .WithLeadingTrivia(node.GetLeadingTrivia())
                    .WithTrailingTrivia(node.GetTrailingTrivia());
            }

            return visited;
        }

        private ExpressionSyntax BuildCaptureAccessExpression(CapturedValue cap)
        {
            if (_captures.Count == 1)
            {
                return SyntaxFactory.IdentifierName(_stateParamName);
            }

            return SyntaxFactory.MemberAccessExpression(
                SyntaxKind.SimpleMemberAccessExpression,
                SyntaxFactory.IdentifierName(_stateParamName),
                SyntaxFactory.IdentifierName(SyntaxFactory.ParseToken(cap.TupleElementName)));
        }

        private bool TryGetThisReplacement(out ExpressionSyntax expr)
        {
            for (int i = 0; i < _captures.Count; i++)
            {
                if (_captures[i].IsThis)
                {
                    expr = BuildCaptureAccessExpression(_captures[i]);
                    return true;
                }
            }

            expr = null!;
            return false;
        }

        private bool IsImplicitThisInstanceMember(SimpleNameSyntax node, ISymbol symbol)
        {
            if (symbol.IsStatic)
            {
                return false;
            }

            if (symbol is not (IFieldSymbol or IPropertySymbol or IMethodSymbol { MethodKind: MethodKind.Ordinary } or IEventSymbol))
            {
                return false;
            }

            // Ensure it is not an object initializer target `new Foo { Prop = 1 }`
            if (node.Parent is AssignmentExpressionSyntax assign &&
                ReferenceEquals(assign.Left, node) &&
                assign.Parent is InitializerExpressionSyntax)
            {
                return false;
            }

            var enclosingSymbol = _semanticModel.GetEnclosingSymbol(_rootLambda.SpanStart);
            var enclosingType = enclosingSymbol?.ContainingType;
            if (enclosingType is null || symbol.ContainingType is null)
            {
                return false;
            }

            for (INamedTypeSymbol? cur = enclosingType; cur != null; cur = cur.BaseType)
            {
                if (SymbolEqualityComparer.Default.Equals(cur.OriginalDefinition, symbol.ContainingType.OriginalDefinition))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsRightHandMemberOrLabelName(SimpleNameSyntax node)
        {
            return (node.Parent is MemberAccessExpressionSyntax ma && ReferenceEquals(ma.Name, node))
                || (node.Parent is MemberBindingExpressionSyntax mb && ReferenceEquals(mb.Name, node))
                || (node.Parent is NameColonSyntax nc && ReferenceEquals(nc.Name, node))
                || (node.Parent is NameEqualsSyntax ne && ReferenceEquals(ne.Name, node))
                || (node.Parent is QualifiedNameSyntax qn && ReferenceEquals(qn.Right, node));
        }
    }
}
