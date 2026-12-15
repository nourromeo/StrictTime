namespace StrictTime.Analyzers.Analysis;

internal static class TemporalSafetyFacts
{
    internal static bool IsProvenMixedArithmetic(TemporalState left, TemporalState right) =>
        TemporalStateFacts.IsProvenMixedComparison(left, right);

    // A contract violation is proven only when no possible incoming kind is allowed.
    internal static bool IsProvenContractViolation(TemporalState actual, TemporalState allowed) =>
        actual != TemporalState.Bottom &&
        allowed != TemporalState.Bottom &&
        (actual & allowed) == TemporalState.Bottom;
}
