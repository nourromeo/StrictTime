# Temporal failure modes — initial research

This is an API-behavior review, not a measurement of production defect frequency.

| Failure mode | Evidence and consequence | Candidate priority |
| --- | --- | --- |
| Unspecified DateTime converted with ToUniversalTime | Assumes machine local zone; results depend on host | First |
| Unspecified DateTime converted with ToLocalTime | Assumes UTC; opposite assumption | First |
| SpecifyKind on known Local or UTC value | Relabels ticks rather than converting | Investigate narrow diagnostic |
| Comparing different known DateTime kinds | Thesis NET-02 illustrates semantic mismatch | First, after comparison API review |
| Ambiguous or invalid DST wall time | Conversion policy can silently choose an instant | Investigate flow-sensitive detection |
| Implicit DateTimeOffset conversion | Existing MA0132/MA0133 overlap | Defer |
| Ambient clock access | Existing banned-symbol and TimeProvider rules overlap | Opt-in only, defer |

## Existing tools

- SonarSource S6562 checks DateTime construction without Local or UTC kind: https://github.com/SonarSource/sonar-dotnet/issues/7081
- Meziantou.Analyzer MA0132/MA0133 address implicit DateTimeOffset conversion; MA0166/MA0167 address TimeProvider forwarding/overloads: https://github.com/meziantou/Meziantou.Analyzer
- Banned-symbol analyzers can already prohibit DateTime.Now.

Prefer diagnostics at unsafe consumption sites over blanket prohibition of Unspecified values, which are legitimate wall-clock representations. This is a proposed differentiation, not proof of market uniqueness.

## Primary references

- https://learn.microsoft.com/en-us/dotnet/api/system.datetime.touniversaltime
- https://learn.microsoft.com/en-us/dotnet/api/system.datetime.tolocaltime
- https://learn.microsoft.com/en-us/dotnet/api/system.datetime.specifykind
- https://learn.microsoft.com/en-us/dotnet/standard/datetime/resolve-ambiguous-times

## Next step

Specify exact trigger, exclusions, severity, diagnostic ID, examples and test matrix for each initial rule. Unknown kind is not proof of Unspecified. No automatic timezone selection. Validate overlap and false positives on real projects before release.
