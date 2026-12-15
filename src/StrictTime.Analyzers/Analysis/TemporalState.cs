namespace StrictTime.Analyzers.Analysis;

// A set of possible DateTime kinds. Bottom represents unreachable flow;
// Unknown represents all possible kinds, not a proven defect.
[System.Flags]
internal enum TemporalState : byte
{
    Bottom = 0,
    Unspecified = 1,
    Utc = 2,
    Local = 4,
    Unknown = Unspecified | Utc | Local
}

internal static class TemporalStateFacts
{
    internal static TemporalState FromKind(int? kind) => kind switch
    {
        0 => TemporalState.Unspecified,
        1 => TemporalState.Utc,
        2 => TemporalState.Local,
        _ => TemporalState.Unknown
    };

    internal static TemporalState Join(TemporalState left, TemporalState right) =>
        left | right;

    internal static bool IsProvenMixedComparison(TemporalState left, TemporalState right) =>
        (left == TemporalState.Utc && right == TemporalState.Local) ||
        (left == TemporalState.Local && right == TemporalState.Utc);

    internal static bool IsProvenUnspecified(TemporalState state) =>
        state == TemporalState.Unspecified;
}
