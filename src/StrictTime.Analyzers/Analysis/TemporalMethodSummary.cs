using System.Collections.Generic;

namespace StrictTime.Analyzers.Analysis;

internal static class TemporalMethodSummary
{
    internal static TemporalState MergeReturns(IEnumerable<TemporalState> returns)
    {
        var result = TemporalState.Bottom;
        foreach (var state in returns)
            result = TemporalStateFacts.Join(result, state);
        return result == TemporalState.Bottom ? TemporalState.Unknown : result;
    }
}
