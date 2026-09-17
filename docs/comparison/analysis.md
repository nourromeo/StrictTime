# Analysis of the comparison results

This document completes steps 31–34 of the graduation-project plan. It interprets the factual observations in [final-comparison.md](final-comparison.md).

The analysis is symmetrical: it records what standard .NET prevented or handled correctly, what it left to the programmer, what StrictTime prevented, and what StrictTime did not prevent. This avoids treating rejection by StrictTime as an automatic improvement.

## Analysis rule

StrictTime is considered safer in a scenario only when it prevents an unclear or unsafe operation without rejecting a fully specified valid input.

Three outcomes are possible:

1. **StrictTime safer:** it blocks an unsafe assumption or unresolved ambiguity that standard .NET permits.
2. **Equal correctness, different API clarity:** both approaches produce the same correct result.
3. **Both protect the conversion:** both reject the unsafe operation, while one may provide clearer guidance or a more specific failure.

## Balanced scenario judgments

| Scenario | Standard .NET protection | Standard .NET limitation | StrictTime protection | StrictTime limitation | Comparative judgment |
| --- | --- | --- | --- | --- | --- |
| **01: Unspecified to UTC** | It completed the requested conversion using documented machine-local semantics. | It did not require the caller to declare the intended source zone, so the result depended on machine configuration. | It rejected an unspecified value at the UTC boundary. | The caller must perform an additional explicit conversion path. | **StrictTime safer:** it prevented a machine-dependent assumption. |
| **02: Local compared with UTC** | It provided a valid equality operation for two `DateTime` values. | The equality operation did not require a common time basis and returned `True` for different meanings with equal ticks. | Separate types and validation prevented the unnormalized mixed comparison. | The programmer must explicitly assign a zone and normalize before comparison. | **StrictTime safer:** it required comparable instants. |
| **03: Explicit zone conversion** | It required the source zone in the selected conversion overload and returned the correct instant. | Other, less explicit APIs remain available if the programmer chooses them. | Its normal local-to-UTC path includes explicit zone binding and returned the correct instant. | It did not improve the numerical result of the already-safe standard operation. | **Equal correctness:** StrictTime made the intended path more explicit. |
| **04: Offset to UTC** | `DateTimeOffset` preserved the offset and returned the correct instant. | A numeric offset does not identify a named time zone. | A dedicated offset type preserved the same distinction and returned the correct instant. | It also cannot infer a named zone from an offset. | **Equal correctness:** StrictTime mainly improved type separation. |
| **05: Nonexistent DST time** | `IsInvalidTime` identified the risk and conversion rejected it. | A zone-free `DateTime` could be created, and the programmer must use a zone-aware operation for the issue to surface. | Zone binding automatically rejected the invalid clock with a domain-specific exception. | A zone-free `LocalDateTime` could still be created; detection was not earlier than zone binding. | **Both protected the conversion:** StrictTime provided clearer guidance and failure classification, not earlier detection. |
| **06: Ambiguous DST time** | `IsAmbiguousTime` and `GetAmbiguousTimeOffsets` exposed the two possibilities. | Conversion still completed and selected standard time if the caller did not resolve the ambiguity. | Zone binding rejected the ambiguity and selected no offset. | The prototype has no API for choosing the earlier or later occurrence. | **StrictTime safer:** it prevented silent selection of one possible instant. |

## Step 31: What StrictTime successfully prevented

### Machine-dependent interpretation

Scenario 01 showed that StrictTime prevented an unspecified value from entering a UTC type. The caller must first give the value an explicit meaning.

### Comparison before normalization

Scenario 02 showed that StrictTime prevented a local clock and a UTC instant from being treated as directly comparable. The local value had to be assigned a zone and converted first.

### Silent resolution of ambiguity

Scenario 06 showed that StrictTime prevented the conversion API from selecting one of two possible instants without an explicit resolution policy.

### Incompatible `DateTimeKind` values at typed boundaries

The factories rejected values whose `DateTimeKind` did not match the receiving StrictTime type. The declared time meaning therefore became part of API validation rather than only a programming convention.

## What standard .NET handled or prevented correctly

### Fully specified zone conversion

In scenario 03, the explicit `TimeZoneInfo.ConvertTimeToUtc` overload received the Stockholm zone and produced the correct UTC result.

### Offset conversion

In scenario 04, `DateTimeOffset` already contained enough information to identify the instant and produced the correct result.

### Nonexistent DST time

In scenario 05, standard .NET exposed the invalid clock through `IsInvalidTime` and rejected conversion. StrictTime did not discover this condition earlier; it made the zone-binding path and exception category clearer.

### Ambiguity inspection

In scenario 06, standard .NET provided APIs that reported the ambiguity and returned both possible offsets. The limitation was not absence of detection capability, but that the programmer had to request and act on it.

## What standard .NET left to the programmer

- Choosing an explicit source zone instead of relying on machine-local conversion semantics.
- Normalizing local and UTC values before equality comparison.
- Calling the ambiguity check before conversion and deciding which offset is intended.
- Selecting the appropriate type and overload for the intended meaning.

These are not calculation failures. They are places where the flexible API permits the program to continue without enforcing the safer decision.

## Step 32: What StrictTime did not prevent

### Selection of the wrong named zone

StrictTime requires a zone, but it cannot know whether the programmer selected the business-correct zone. Supplying Stockholm when New York was intended remains a caller error.

### Creation of a zone-free local clock

`LocalDateTime` intentionally represents a calendar date and clock reading without a zone. Its validity for a particular zone cannot be checked until `InZone` is called.

### Inferring a named zone from an offset

An offset such as `+02:00` does not uniquely identify a named zone. `OffsetDateTime` preserves this distinction but cannot recover missing zone identity.

### Resolution of an ambiguous local time

The prototype rejects ambiguity but does not let the caller select the earlier or later occurrence. Applications that need such a policy require additional functionality.

### Bypassing the library

Code outside the StrictTime API can still use `DateTime`, `DateTimeOffset`, and `TimeZoneInfo` directly. The current project contains no Roslyn analyzer or project-wide enforcement mechanism.

### Risks outside the experiment

The library was not evaluated for serialization, database storage, clock injection, distributed systems, all operating systems, or all time zones.

## Step 33: Why the results occurred

| Observation | Technical reason |
| --- | --- |
| Unspecified input was rejected as UTC. | `UtcDateTime.FromDateTime` validates that `DateTime.Kind` is `Utc`. |
| The machine-local value was rejected. | `LocalDateTime.FromDateTime` accepts a zone-free `Unspecified` value, not a machine-dependent `Local` value. |
| UTC and local clock values required different operations. | They are represented by separate types and no direct mixed comparison API is exposed. |
| Explicit Stockholm conversion matched standard .NET. | StrictTime uses the supplied `TimeZoneInfo` rules rather than a separate zone database. |
| Offset conversion matched standard `DateTimeOffset`. | Both inputs contained a clock value and an offset, which was sufficient to identify the instant. |
| Both approaches rejected the nonexistent time. | Stockholm's spring-transition rules classify the clock reading as invalid. |
| StrictTime rejected the ambiguous time while standard conversion completed. | StrictTime treats ambiguity as unresolved input; the standard conversion API can apply its standard-time assumption unless the caller intervenes. |

The principal contribution is therefore API constraint, not a new time-zone calculation engine. StrictTime wraps selected standard .NET capabilities in types and validation rules that make chosen unsafe paths harder to take silently.

## Step 34: Strengths and weaknesses

### Strengths

| Strength | Evidence |
| --- | --- |
| Explicit meanings | UTC, local clock, offset, and zoned values use separate types. |
| Boundary validation | Scenarios 01 and 02 rejected incompatible kinds before the unsafe operation continued. |
| Safe default for ambiguity | Scenario 06 selected no offset silently. |
| Preservation of valid behavior | Scenarios 03 and 04 matched the correct standard .NET results. |
| Specific error categories | Wrong kind, nonexistent time, and ambiguous time have separate exceptions. |
| Reproducibility | Six unit tests passed and both experiment runners save their observations. |

### Weaknesses

| Weakness | Consequence |
| --- | --- |
| More types and explicit steps | The programmer must learn the model and write additional conversion code. |
| No ambiguity resolver | A valid business decision between the two occurrences cannot be expressed inside the current API. |
| No project-wide enforcement | Standard APIs can be used directly outside the library. |
| Dependence on `TimeZoneInfo` | Behavior depends on platform time-zone data and the standard conversion engine. |
| Limited scenario set | The evidence supports the six selected cases, not every date-and-time problem. |
| No performance evaluation | Runtime and memory overhead were not measured. |

## Threats to validity

### Construct validity

The study defines a safer result as either correct conversion from explicit information or rejection of unclear, invalid, or unresolved input. A different definition that prioritizes convenience or automatic fallback could judge the trade-off differently.

### Internal validity

The same fixed values and zones were used for both approaches, reducing input differences. However, StrictTime was designed by the study author, so the chosen scenarios may favor the risks the prototype was designed to prevent.

### External validity

The executions cover six scenarios, the Stockholm zone, a `net10.0` target, and a Windows-compatible environment. The findings must not be generalized to every zone, operating system, framework version, storage mechanism, or application.

### Reliability and reproducibility

The scenario inputs are fixed, the source code is available, raw output is stored, and six automated tests passed. Reproduction is weakened because the raw comparison output did not capture the exact OS version, SDK version, or Git commit. These values should be included in a future rerun.

## Evidence relevant to the research question

The evidence supports a limited conclusion for the later report:

- StrictTime prevented the selected machine-zone assumption, mixed-time comparison, and silent ambiguity resolution.
- StrictTime preserved the correct outcomes of explicit zone and offset conversions.
- For the nonexistent DST time, both approaches rejected conversion; StrictTime improved API guidance and error specificity rather than detection timing.
- The prototype improves safety only when application code uses its types and remains within the tested scope.

This section is evidence for the final answer to the research question; the final report should phrase that answer together with the literature review and the stated limitations.
