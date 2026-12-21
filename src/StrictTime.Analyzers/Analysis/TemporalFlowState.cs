using System.Collections.Generic;
using Microsoft.CodeAnalysis;

namespace StrictTime.Analyzers.Analysis;

internal sealed class TemporalFlowState
{
    private readonly Dictionary<ILocalSymbol, TemporalState> locals =
        new Dictionary<ILocalSymbol, TemporalState>(SymbolEqualityComparer.Default);

    internal TemporalState Read(ILocalSymbol local) =>
        locals.TryGetValue(local, out var value) ? value : TemporalState.Unknown;

    internal void Write(ILocalSymbol local, TemporalState value)
    {
        if (value == TemporalState.Unknown) locals.Remove(local);
        else locals[local] = value;
    }

    internal bool EquivalentTo(TemporalFlowState other)
    {
        if (locals.Count != other.locals.Count) return false;
        foreach (var pair in locals)
            if (other.Read(pair.Key) != pair.Value) return false;
        return true;
    }

    internal void Invalidate() => locals.Clear();

    internal TemporalFlowState Copy()
    {
        var copy = new TemporalFlowState();
        foreach (var pair in locals) copy.Write(pair.Key, pair.Value);
        return copy;
    }

    internal TemporalFlowState Join(TemporalFlowState other)
    {
        var result = new TemporalFlowState();
        foreach (var pair in locals)
            result.Write(pair.Key, TemporalStateFacts.Join(pair.Value, other.Read(pair.Key)));
        foreach (var pair in other.locals)
            result.Write(pair.Key, TemporalStateFacts.Join(Read(pair.Key), pair.Value));
        return result;
    }
}
