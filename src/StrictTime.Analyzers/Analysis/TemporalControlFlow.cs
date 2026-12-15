using System.Collections.Generic;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.FlowAnalysis;
using Microsoft.CodeAnalysis.Operations;

namespace StrictTime.Analyzers.Analysis;

internal static class TemporalControlFlow
{
    internal static TemporalState Evaluate(IOperation? operation, TemporalFlowState state, INamedTypeSymbol dateTime)
    {
        if (operation is ILocalReferenceOperation local &&
            SymbolEqualityComparer.Default.Equals(local.Type, dateTime))
            return state.Read(local.Local);
        return TemporalStateFacts.FromKind(DateTimeKindFacts.GetKind(operation, dateTime));
    }

    // Initial bounded implementation: only acyclic, straight-line graphs.
    // Unsupported graphs are deliberately left to the existing expression analyzer.
    internal static bool TryAnalyze(ControlFlowGraph graph, INamedTypeSymbol dateTime,
        CancellationToken cancellationToken,
        System.Action<IOperation, TemporalFlowState> inspect)
    {
        if (graph.Blocks.Length > 256) return false;
        foreach (var block in graph.Blocks)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (block.Predecessors.Length > 1 || block.ConditionalSuccessor?.Destination != null ||
                (block.FallThroughSuccessor?.Destination is BasicBlock next && next.Ordinal <= block.Ordinal))
                return false;
            foreach (var operation in block.Operations)
                if (!Supported(operation)) return false;
            if (block.BranchValue is IOperation branch && !Supported(branch)) return false;
        }

        var state = new TemporalFlowState();
        foreach (var block in graph.Blocks)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!block.IsReachable) continue;
            foreach (var operation in block.Operations)
                Visit(operation, state, dateTime, inspect);
            if (block.BranchValue is IOperation branch)
                Visit(branch, state, dateTime, inspect);
        }
        return true;
    }

    private static bool Supported(IOperation operation)
    {
        switch (operation)
        {
            case IAnonymousFunctionOperation:
            case IFlowAnonymousFunctionOperation:
            case ILocalFunctionOperation:
            case IAddressOfOperation:
            case IFlowCaptureOperation:
            case IFlowCaptureReferenceOperation:
            case ICompoundAssignmentOperation:
            case IIncrementOrDecrementOperation:
            case IDeconstructionAssignmentOperation:
                return false;
            case IArgumentOperation argument when argument.Parameter?.RefKind != RefKind.None:
                return false;
            case ILocalReferenceOperation local when local.Local.RefKind != RefKind.None:
                return false;
            case ISimpleAssignmentOperation assignment when assignment.IsRef:
                return false;
        }
        foreach (var child in operation.ChildOperations)
            if (!Supported(child)) return false;
        return true;
    }

    private static void Visit(IOperation operation, TemporalFlowState state, INamedTypeSymbol dateTime,
        System.Action<IOperation, TemporalFlowState> inspect)
    {
        foreach (var child in operation.ChildOperations)
            Visit(child, state, dateTime, inspect);
        inspect(operation, state);
        if (operation is ISimpleAssignmentOperation assignment &&
            assignment.Target is ILocalReferenceOperation local)
            state.Write(local.Local, Evaluate(assignment.Value, state, dateTime));
        // Unknown calls may mutate captured state; discard facts conservatively.
        if (operation is IInvocationOperation invocation &&
            !SymbolEqualityComparer.Default.Equals(invocation.TargetMethod.ContainingType, dateTime))
            state.Invalidate();
    }
}
