# Analysis of the comparison results

This document completes steps 31–34 of the graduation-project plan. It interprets the measured results in the [final comparison](final-comparison.md). Factual observations remain in the experiment output files; the statements below are the analysis derived from those observations.

## Step 31: What StrictTime successfully prevented

### Silent interpretation of an unspecified value

In scenario 01, standard `DateTime.ToUniversalTime()` interpreted an unspecified value using the machine-local time zone. StrictTime rejected the same unclear input when it was supplied as UTC. This prevented a result from depending silently on the machine configuration.

### Direct comparison of different time meanings

In scenario 02, standard `DateTime` allowed a UTC value and a local value with the same clock ticks to compare as equal. StrictTime separated UTC and local clock values into different types and required the local value to be assigned a zone and normalized before the instants could be compared.

### Silent resolution of an ambiguous local time

In scenario 06, standard .NET reported that the local time was ambiguous when explicitly checked, but conversion still selected the standard-time offset. StrictTime rejected the ambiguous value and therefore prevented one of two possible instants from being selected without an explicit decision.

### Accidental acceptance of invalid input at a UTC boundary

StrictTime factories rejected incompatible `DateTimeKind` values with `TimeKindException`. This made the declared meaning of a value part of the API boundary rather than a convention that the caller must remember.

## Step 32: What StrictTime did not prevent

### Choosing the wrong named time zone

StrictTime requires a zone for a local clock conversion, but it cannot know whether the programmer selected the intended zone. Supplying Stockholm when the business meaning was New York remains a caller error.

### Creating a zone-free local clock value

A `LocalDateTime` intentionally represents a date and clock reading without a zone. It can therefore be created before its validity for a particular zone is known. Scenario 05 showed that a nonexistent DST time is rejected during `InZone`, not during `LocalDateTime.Create`.

### Inferring a named zone from an offset

An offset such as `+02:00` identifies an instant together with the clock value, but it does not uniquely identify a named time zone. `OffsetDateTime` preserves this distinction and does not attempt to infer a zone.

### Resolving an ambiguous time

The prototype detects and rejects an ambiguous local time, but it does not provide an API for choosing the earlier or later offset. Resolution must be performed outside the current prototype.

### Use of standard types outside the library

The prototype protects code that uses its types. It does not prevent other application code from bypassing the library and using `DateTime` directly. No Roslyn analyzer or project-wide enforcement tool is included in the current scope.

### Errors outside the six scenarios

The experiment covers six fixed cases in one named time zone. It does not establish behavior for every time zone, serialization format, database provider, operating system configuration, or application architecture.

## Step 33: Why the results occurred

| Observed result | Technical reason |
| --- | --- |
| Unspecified input was rejected as UTC. | `UtcDateTime.FromDateTime` validates that `DateTime.Kind` is `Utc`. |
| Local and UTC values could not be mixed directly. | UTC instants and zone-free local clocks are represented by separate types with no direct mixed comparison operation. |
| Valid explicit zone conversion produced the same UTC value in both approaches. | Both ultimately used the supplied `TimeZoneInfo` rules for Stockholm. |
| Offset conversion produced the same UTC value in both approaches. | Both had enough information to identify the instant: the clock value and the `+02:00` offset. |
| The nonexistent DST time was rejected by both approaches. | Stockholm's time-zone rules mark the spring-transition clock reading as invalid. StrictTime integrates the check into zone binding and throws a specific exception. |
| The ambiguous DST time was rejected only by StrictTime. | StrictTime treats ambiguity as an unresolved input error, while the standard conversion API can apply its documented standard-time assumption unless the caller handles the ambiguity. |

The main difference is therefore not a different time-zone calculation engine. StrictTime uses the standard .NET time-zone data and conversion capabilities. Its contribution is a narrower API design that separates meanings into types and turns selected unsafe assumptions into explicit failures.

## Step 34: Strengths and weaknesses

### Strengths

| Strength | Evidence from the experiment |
| --- | --- |
| Explicit time meanings | UTC, local clock, offset, and zoned values are represented by separate types. |
| Early validation at type boundaries | Scenarios 01 and 02 rejected incompatible `DateTimeKind` values before an unsafe operation could continue. |
| Safe handling of ambiguity | Scenario 06 did not silently choose an offset. |
| Correct handling of valid inputs | Scenarios 03 and 04 produced the same correct UTC results as standard .NET. |
| Clear failure categories | Separate exceptions identify wrong kind, nonexistent local time, and ambiguous local time. |
| Repeatable evidence | All six unit tests passed, and both experiment runners save their outputs. |

### Weaknesses

| Weakness | Consequence |
| --- | --- |
| Additional types and conversion steps | Callers must learn the model and write more explicit code. |
| No built-in ambiguity resolver | Applications that intentionally choose the earlier or later occurrence need additional functionality. |
| No project-wide enforcement | Developers can bypass the layer by using standard `DateTime` APIs directly. |
| Dependence on `TimeZoneInfo` | The prototype depends on the platform's installed time-zone data and behavior. |
| Limited experimental scope | Six scenarios demonstrate the selected risks but do not support claims about every time-handling problem. |
| No performance evaluation | The study evaluates correctness and safety behavior, not runtime or memory overhead. |

## Analytical boundary

The results do not show that standard .NET date-and-time APIs are generally incorrect. Scenarios 03, 04, and 05 demonstrate that standard .NET can convert fully specified values correctly and can reject an invalid conversion. The observed risk is that its flexible types and APIs permit unclear comparisons or implicit decisions unless the programmer performs the necessary checks. StrictTime trades some flexibility for stronger guidance and explicit failure in the selected scenarios.
