using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace StrictTime.Analyzers.Analysis;

// A deliberately bounded source-only summary. Calls with dynamic dispatch, ref
// arguments, multiple statements or unknown return expressions are not inferred.
internal sealed class TemporalMethodSummary
{
    private readonly Compilation compilation;
    private readonly INamedTypeSymbol dateTime;
    private readonly ConcurrentDictionary<IMethodSymbol, TemporalState> cache =
        new ConcurrentDictionary<IMethodSymbol, TemporalState>(SymbolEqualityComparer.Default);

    internal TemporalMethodSummary(Compilation compilation, INamedTypeSymbol dateTime)
    {
        this.compilation = compilation;
        this.dateTime = dateTime;
    }

    internal TemporalState Infer(IOperation? operation, CancellationToken cancellationToken) =>
        InferCore(operation, cancellationToken, 0);

    private TemporalState InferCore(IOperation? operation, CancellationToken cancellationToken, int depth)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var immediate = TemporalStateFacts.FromKind(DateTimeKindFacts.GetKind(operation, dateTime));
        if (immediate != TemporalState.Unknown) return immediate;
        if (depth >= 4 || operation is null ||
            !SymbolEqualityComparer.Default.Equals(operation.Type, dateTime))
            return TemporalState.Unknown;

        if (operation is IConditionalOperation conditional)
            return TemporalStateFacts.Join(InferCore(conditional.WhenTrue, cancellationToken, depth + 1),
                InferCore(conditional.WhenFalse, cancellationToken, depth + 1));
        if (operation is IConversionOperation conversion && conversion.Conversion.IsIdentity)
            return InferCore(conversion.Operand, cancellationToken, depth + 1);
        if (operation is not IInvocationOperation invocation) return TemporalState.Unknown;
        var method = invocation.TargetMethod;
        if (!method.IsStatic || method.MethodKind != MethodKind.Ordinary || method.IsGenericMethod ||
            method.ReturnsByRef || method.ReturnsByRefReadonly || method.Parameters.Length != 0 ||
            method.DeclaringSyntaxReferences.Length != 1)
            return TemporalState.Unknown;
        if (depth == 0 && cache.TryGetValue(method, out var cached)) return cached;

        var syntax = method.DeclaringSyntaxReferences[0].GetSyntax(cancellationToken);
        if (syntax is not MethodDeclarationSyntax declaration) return TemporalState.Unknown;
        ExpressionSyntax? expression = declaration.ExpressionBody?.Expression;
        if (expression is null && declaration.Body?.Statements.Count == 1 &&
            declaration.Body.Statements[0] is ReturnStatementSyntax ret)
            expression = ret.Expression;
        if (expression is null || !compilation.ContainsSyntaxTree(expression.SyntaxTree))
            return TemporalState.Unknown;
#pragma warning disable RS1030 // Bounded source-only query; top-level summaries are cached per compilation.
        var model = compilation.GetSemanticModel(expression.SyntaxTree);
#pragma warning restore RS1030
        var result = InferCore(model.GetOperation(expression, cancellationToken), cancellationToken, depth + 1);
        if (depth == 0) cache.TryAdd(method, result);
        return result;
    }

    internal static TemporalState MergeReturns(IEnumerable<TemporalState> returns)
    {
        var result = TemporalState.Bottom;
        foreach (var state in returns)
            result = TemporalStateFacts.Join(result, state);
        return result == TemporalState.Bottom ? TemporalState.Unknown : result;
    }
}
