# Initial diagnostic specifications

Status: proposed implementation contract, not implemented.

All rules target C# semantic operations on System.DateTime, not names or textual patterns. Skip generated code, enable concurrent execution, and report at the unsafe operation. Default severity Warning; configurable via dotnet_diagnostic.STxxx.severity. No automatic fixes in the initial set because intended time zone or comparison semantics cannot be inferred.

## ST001 — Unspecified DateTime converted to UTC

Trigger: parameterless System.DateTime.ToUniversalTime() on a receiver provably Unspecified, initially direct DateTime construction with no kind or constant Unspecified, default(DateTime), or direct SpecifyKind(..., Unspecified).
Message: Converting an unspecified DateTime to UTC assumes the machine's local time zone.
Positive: new DateTime(2026, 7, 1).ToUniversalTime()
Negative: DateTime.UtcNow.ToUniversalTime(); new DateTime(2026, 7, 1, 0, 0, 0, DateTimeKind.Local).ToUniversalTime()
Unknown receiver kind: no warning in initial version.
Remediation: establish the intended zone and resolve invalid/ambiguous wall times explicitly before conversion.

## ST002 — Unspecified DateTime converted to local time

Same proof requirements as ST001, but parameterless System.DateTime.ToLocalTime().
Message: Converting an unspecified DateTime to local time assumes the input is UTC.
Positive: new DateTime(2026, 7, 1).ToLocalTime()
Negative: DateTime.UtcNow.ToLocalTime()
Unknown receiver kind: no warning.
Remediation: establish the source time semantics explicitly.

## ST003 — Comparison of known UTC and local DateTime values

Trigger: built-in DateTime equality or relational operators with one provably UTC and one provably Local operand. Initial proof covers direct constructors with constant kind and DateTime.UtcNow/Now. Compare/CompareTo/Equals APIs deferred until individually specified.
Message: DateTime comparison does not normalize UTC and local operands to the same instant.
Positive: DateTime.UtcNow == DateTime.Now
Negative: DateTime.UtcNow < DateTime.UtcNow
Unknown or Unspecified operands: no warning in initial version.
Remediation: compare explicitly normalized instants when instant comparison is intended. Intentional wall-clock comparisons may suppress the diagnostic.

## Shared acceptance matrix

Each rule: positive and negative cases, aliases, fully qualified names, custom lookalike types, generated code, unknown values, constant enum kinds, invalid code without analyzer crashes, severity configuration, diagnostic location and no duplicate diagnostics. Constructor overload recognition must use bound parameter symbols, not argument count. Do not infer kinds from variable names. Extend dataflow only after measuring accuracy.

## Deferred candidates

ST004+ IDs remain unassigned pending evidence for SpecifyKind misuse, DST policy, zone loss and ambient clock usage. Do not reuse published diagnostic IDs for unrelated semantics.

## Release gate

Implement and test rules before packaging; evaluate real-world false positives, host compatibility and performance. Separate NuGet publishing authorization required for StrictTime.Analyzers.
