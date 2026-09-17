namespace StrictTime.Comparison;

/// <summary>
/// Captures one observable result from a comparison scenario.
/// </summary>
/// <param name="Id">Stable scenario identifier.</param>
/// <param name="Title">Short description of the scenario.</param>
/// <param name="Input">Exact input used by the scenario.</param>
/// <param name="Operation">The standard .NET operation that was executed.</param>
/// <param name="Accepted">Whether the operation completed without an exception.</param>
/// <param name="Detection">How standard .NET exposed or detected the time-related risk.</param>
/// <param name="ObservedBehavior">The value or behavior produced by the operation.</param>
internal sealed record ScenarioObservation(
    string Id,
    string Title,
    string Input,
    string Operation,
    bool Accepted,
    string Detection,
    string ObservedBehavior);
