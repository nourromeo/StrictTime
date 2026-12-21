using System.Collections.Generic;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.FlowAnalysis;
using Microsoft.CodeAnalysis.Operations;

namespace StrictTime.Analyzers.Analysis;

internal static class TemporalControlFlow
{
    internal static TemporalState Evaluate(IOperation? operation, TemporalFlowState state, INamedTypeSymbol dateTime, System.Func<IOperation?, TemporalState> infer)
    {
        if (operation is ILocalReferenceOperation local &&
            SymbolEqualityComparer.Default.Equals(local.Type, dateTime))
            return state.Read(local.Local);
        return infer(operation);
    }

    // Compute a conservative fixed point before reporting diagnostics.
    internal static bool TryAnalyze(ControlFlowGraph graph, INamedTypeSymbol dateTime,
        CancellationToken cancellationToken, System.Func<IOperation?, TemporalState> infer,
        System.Action<IOperation, TemporalFlowState> inspect)
    {
        if (graph.Blocks.Length > 256 || !SupportedRegion(graph.Root)) return false;
        foreach (var block in graph.Blocks)
        {
            cancellationToken.ThrowIfCancellationRequested();
            foreach (var operation in block.Operations)
                if (!Supported(operation)) return false;
            if (block.BranchValue is IOperation branch && !Supported(branch)) return false;
        }

        var inputs = new TemporalFlowState?[graph.Blocks.Length];
        var outputs = new TemporalFlowState?[graph.Blocks.Length];
        bool stable = false;
        for (int pass = 0; pass < 256; pass++)
        {
            bool changed = false;
            foreach (var block in graph.Blocks)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!block.IsReachable) continue;
                TemporalFlowState? input = block.Kind == BasicBlockKind.Entry ? new TemporalFlowState() : null;
                foreach (var predecessor in block.Predecessors)
                {
                    var previous = outputs[predecessor.Source.Ordinal];
                    if (previous is null) continue;
                    input = input is null ? previous.Copy() : input.Join(previous);
                }
                if (input is null) continue;
                inputs[block.Ordinal] = input;
                var output = input.Copy();
                Transfer(block, output, dateTime, infer, (_, __) => { });
                if (outputs[block.Ordinal] is null || !output.EquivalentTo(outputs[block.Ordinal]!))
                {
                    outputs[block.Ordinal] = output;
                    changed = true;
                }
            }
            if (!changed) { stable = true; break; }
        }
        if (!stable) return false;

        foreach (var block in graph.Blocks)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (inputs[block.Ordinal] is TemporalFlowState input)
                Transfer(block, input.Copy(), dateTime, infer, inspect);
        }
        return true;
    }

    private static bool SupportedRegion(ControlFlowRegion region)
    {
        // Exception/finally edges need their own transfer semantics.
        if (region.Kind != ControlFlowRegionKind.Root && region.Kind != ControlFlowRegionKind.LocalLifetime)
            return false;
        foreach (var nested in region.NestedRegions)
            if (!SupportedRegion(nested)) return false;
        return true;
    }

    private static void Transfer(BasicBlock block, TemporalFlowState state, INamedTypeSymbol dateTime, System.Func<IOperation?, TemporalState> infer,
        System.Action<IOperation, TemporalFlowState> inspect)
    {
        foreach (var operation in block.Operations)
            Visit(operation, state, dateTime, infer, inspect);
        if (block.BranchValue is IOperation branch)
            Visit(branch, state, dateTime, infer, inspect);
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
            case ISimpleAssignmentOperation assignment when assignment.IsRef ||
                (assignment.Parent is not null && assignment.Parent is not IExpressionStatementOperation):
                return false;
        }
        foreach (var child in operation.ChildOperations)
            if (!Supported(child)) return false;
        return true;
    }

    private static void Visit(IOperation operation, TemporalFlowState state, INamedTypeSymbol dateTime, System.Func<IOperation?, TemporalState> infer,
        System.Action<IOperation, TemporalFlowState> inspect)
    {
        foreach (var child in operation.ChildOperations)
            Visit(child, state, dateTime, infer, inspect);
        inspect(operation, state);
        if (operation is ISimpleAssignmentOperation assignment &&
            assignment.Target is ILocalReferenceOperation local)
            state.Write(local.Local, Evaluate(assignment.Value, state, dateTime, infer));
        // Unknown calls may mutate captured state; discard facts conservatively.
        if (operation is IInvocationOperation invocation &&
            !SymbolEqualityComparer.Default.Equals(invocation.TargetMethod.ContainingType, dateTime))
            state.Invalidate();
    }
}
