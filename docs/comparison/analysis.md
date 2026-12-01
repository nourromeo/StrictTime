# Analysis of the comparison results

This document completes steps 31–34 of the graduation-project plan. It interprets the factual observations in [final-comparison.md](final-comparison.md).

## Objective comparison criteria

A result is not considered better merely because StrictTime throws an exception. The comparison uses the following criteria:

1. **Correctness:** did the operation return the expected instant from the information supplied?
2. **Missing-information control:** did the API prevent an undeclared machine-zone or time-basis assumption?
3. **Mandatory versus optional detection:** must the risk be resolved before the operation continues, or is detection available only when the caller requests it?
4. **Detection point:** was the problem found at construction, import, comparison, conversion, or zone binding?
5. **Failure specificity:** did the error identify the time-domain cause rather than only report a general argument error?
6. **Preservation of valid behavior:** did the prototype accept fully specified valid input and match the correct standard result?

Three comparative outcomes are used:

- **StrictTime provides an observed safety advantage:** it blocks an unsafe assumption or unresolved ambiguity that the tested standard operation permits.
- **Equal safety and correctness in the tested path:** both approaches produce or reject the same outcome at the same logical stage.
- **Control scenario:** both produce the same valid result, so the scenario demonstrates absence of regression rather than superiority.

## Scenario-by-scenario judgments

| Scenario | What standard .NET did | What StrictTime did | Precise judgment |
| --- | --- | --- | --- |
| **01: Unspecified to UTC** | `ToUniversalTime` treated `Unspecified` as machine-local and returned a machine-dependent UTC value | The UTC factory rejected a value that was not already marked `Utc` | **Observed boundary-safety advantage**, with a qualification: the calls were not identical operations, and StrictTime cannot verify real-world intent if a caller falsely labels a value |
| **02: Local and UTC mixing** | Direct equality returned `True`; explicit Stockholm normalization returned `10:00Z` and equality `False` | Machine-local import into the zone-free local type was rejected; a valid Stockholm value was normalized before comparison | **Observed safety advantage in the tested path**, but the rejection occurred during import, not during a mixed comparison |
| **03: Explicit zone conversion** | The explicit overload received Stockholm and returned `10:00Z` | The typed local-to-zoned-to-UTC path returned `10:00Z` | **Equal correctness and safety for the tested operations; control scenario** |
| **04: Offset to UTC** | `DateTimeOffset` preserved the instant and returned `10:00Z` | The wrapper preserved the same instant and returned `10:00Z` | **Equal correctness and safety; control scenario with no observed additional protection** |
| **05: Nonexistent DST time** | Zone-free construction succeeded; the explicit Stockholm conversion rejected the invalid time with `ArgumentException` | Zone-free construction succeeded; Stockholm binding rejected it with `InvalidLocalTimeException` | **Equal prevention at the same logical stage; StrictTime’s demonstrated advantage was failure specificity** |
| **06: Ambiguous DST time** | Explicit checks exposed both offsets, but conversion did not require a choice and applied standard time | Zone binding rejected the unresolved ambiguity and chose no offset | **Observed safety advantage under the project criterion that ambiguity must be resolved explicitly; the prototype lacks a resolution API** |

## Demonstrated contribution of StrictTime

The purpose of the study was to examine **where strict type boundaries and mandatory checks change behavior**, not to claim that .NET calculates time incorrectly.

| Evidence | Scenarios | Observation |
| --- | --- | --- |
| Additional validation at selected boundaries | 01, 02, 06 | StrictTime rejected an unspecified value at its UTC-import boundary (01), rejected machine-local import before a normalized comparison (02), and blocked unresolved autumn DST ambiguity (06) |
| Correctness controls | 03, 04 | With an explicit time zone or offset, both returned the same correct UTC instant. This confirms preserved valid behavior, **not additional safety** |
| More specific diagnostic | 05 | Both paths rejected a nonexistent Stockholm time at the same logical stage; StrictTime used a domain-specific exception |

**The operations compared in 01 and 02 are not identical.** The conclusions concern the tested paths and import guards, not equivalent method-to-method benchmarks. StrictTime did not detect the invalid time earlier in 05, and in 06 it has no built-in method to select the earlier or later valid occurrence.

These results support a limited claim: particular implicit assumptions or unresolved choices can be made harder to pass through the prototype's API. The study did not measure real-world defect rates, usability, performance, or general superiority over .NET.

## Step 31: What StrictTime successfully prevented

### Direct admission of an unspecified value to the UTC type

Scenario 01 showed that `UtcDateTime.FromDateTime` did not accept an `Unspecified` value. This prevents the tested direct path from replacing missing meaning with the machine-local zone.

This is a boundary guarantee, not proof that the supplied UTC label is true. A caller can still provide incorrectly labelled data or bypass the library.

### The tested unnormalized comparison path

Scenario 02 showed two different protections:

- `LocalDateTime.FromDateTime` rejected a machine-dependent `DateTimeKind.Local` value.
- The type model exposes no direct equality operation between `LocalDateTime` and `UtcDateTime`.

In the updated NET-02 run, direct equality returned `True`. The local clock fields were then explicitly reinterpreted as `Unspecified` using `DateTime.SpecifyKind(local, DateTimeKind.Unspecified)` and converted with `TimeZoneInfo.ConvertTimeToUtc(clockTime, stockholm)`. The result was `10:00Z`, and comparison with `12:00Z` returned `False`, matching ST-02 after normalization. This reinterpretation assumes the clock reading belongs to Stockholm; it is not a general conversion of arbitrary machine-local values. The observed difference is enforcement at the import boundary, not the ability to calculate the correct instant.

The runtime experiment directly demonstrated the first protection and then demonstrated a normalized UTC-to-UTC comparison. It did not execute or record a compiler-failure test for mixed-type equality.

### Automatic resolution of an ambiguous local time

Scenario 06 showed that StrictTime would not construct a zoned instant from an ambiguous clock value. The caller could not continue without handling the ambiguity outside the current prototype.

The advantage is not that .NET lacks ambiguity detection. Standard .NET detected the ambiguity and returned both possible offsets. The difference is that its tested conversion method did not make explicit resolution mandatory.

## What the tested standard .NET APIs handled correctly

### Explicit named-zone conversion

Scenario 03 demonstrated that `TimeZoneInfo.ConvertTimeToUtc(input, stockholm)` was already explicit and correct. StrictTime did not improve the result or demonstrate stronger protection in that case.

### Offset conversion

Scenario 04 demonstrated that `DateTimeOffset` already represented an offset-bearing value and preserved its instant correctly. StrictTime added no observed validation or information in that scenario.

### Nonexistent local time

Scenario 05 demonstrated that the tested `TimeZoneInfo` path both exposed the invalid clock through `IsInvalidTime` and rejected conversion. StrictTime rejected it at the same logical point, when zone rules were applied.

### Ambiguity inspection

Scenario 06 demonstrated that `IsAmbiguousTime` and `GetAmbiguousTimeOffsets` can identify the ambiguity and expose both candidates. The limitation was the absence of a mandatory resolution step in the tested conversion call, not the absence of detection capability.

## What standard .NET left to the caller in the tested cases

- Avoiding machine-local interpretation when calling `ToUniversalTime` on an `Unspecified` value.
- Ensuring that `DateTime` values use a common time basis before equality comparison.
- Calling ambiguity inspection APIs and acting on their result before conversion.
- Selecting an appropriate type and overload for the intended meaning.

These are API-policy differences, not evidence that the standard conversion engine calculates time-zone offsets incorrectly.

## Step 32: What StrictTime did not prevent

### Incorrectly labelled input

StrictTime validates `DateTime.Kind`, but it cannot prove that a value labelled `Utc` actually represents UTC.

### Selection of the wrong named zone

The library requires a zone in the local-to-zoned path, but it cannot determine whether the chosen zone matches the business meaning.

### Zone-free local clock construction

`LocalDateTime` intentionally permits a date and clock without a zone. A nonexistent or ambiguous condition cannot be evaluated until a zone is applied.

### Inferring a named zone from an offset

An offset such as `+02:00` does not uniquely identify a named zone. StrictTime preserves the offset distinction but cannot restore missing zone identity.

### Resolution of ambiguity

The prototype rejects an ambiguous local time but cannot express “choose the earlier occurrence” or “choose the later occurrence.” This is safer than an automatic fallback under the project’s rule, but incomplete for applications that require a legitimate choice.

### Use of standard APIs outside the library

The current project has no analyzer or project-wide rule that prevents application code from bypassing StrictTime and using `DateTime`, `DateTimeOffset`, or `TimeZoneInfo` directly.

### Risks outside the experiment

The experiment does not cover serialization, database mapping, parsing, clock injection, distributed systems, every operating system, every zone, or performance.

## Step 33: Technical reasons for the results

| Observation | Technical reason |
| --- | --- |
| Standard scenario 01 produced a machine-dependent result | `DateTime.ToUniversalTime` treats `Unspecified` as machine-local |
| StrictTime scenario 01 rejected the input | `UtcDateTime.FromDateTime` requires `DateTimeKind.Utc` |
| Standard scenario 02 direct equality returned `True` | `DateTime` equality compares ticks and does not normalize different `Kind` meanings |
| StrictTime scenario 02 rejected the imported local value | `LocalDateTime.FromDateTime` requires `DateTimeKind.Unspecified`, not `Local` |
| Both scenario 03 paths returned the same value | Both ultimately used the supplied `TimeZoneInfo` rules for Stockholm |
| Both scenario 04 paths returned the same value | The input offset already identified an exact instant; StrictTime wrapped the standard offset-bearing value |
| Both scenario 05 paths rejected the zone operation | Stockholm’s spring-transition rules classified the local clock as invalid |
| Standard scenario 06 converted an ambiguous clock | The tested .NET conversion applied its documented standard-time assumption |
| StrictTime scenario 06 rejected the same clock | `ZonedDateTime.FromLocal` treats ambiguity as unresolved input and throws before conversion |

The prototype’s demonstrated contribution is therefore a selected set of API constraints and domain-specific failure categories. It is not a new time-zone database or calculation engine.

## Step 34: Strengths and weaknesses

### Strengths demonstrated by the experiment

| Strength | Evidence |
| --- | --- |
| UTC boundary validation | Scenario 01 rejected `Unspecified` at the UTC factory |
| Protection against the tested mixed-time path | Scenario 02 rejected machine-local import and required normalization before the recorded comparison |
| Mandatory ambiguity handling | Scenario 06 did not select an offset automatically |
| Preservation of valid results | Scenarios 03 and 04 matched standard .NET |
| Domain-specific invalid-time classification | Scenario 05 returned `InvalidLocalTimeException` rather than a general `ArgumentException` |
| Separate meanings in the public model | UTC, zone-free local, offset, and zoned values use different types |

### Weaknesses and costs

| Weakness | Consequence |
| --- | --- |
| More types and conversion steps | Additional learning and code are required |
| No ambiguity resolver | Valid earlier/later-occurrence decisions cannot be expressed in the prototype |
| No project-wide enforcement | Standard APIs remain available outside StrictTime |
| Dependence on `TimeZoneInfo` | Zone rules and conversion calculations still come from the platform |
| Limited scenario set | The evidence supports the six cases only |
| No performance evaluation | Runtime and memory cost were not measured |

## Methodological limitations discovered during review

### The paired calls are not identical in scenarios 01 and 02

Scenario 01 compares a standard conversion call with a StrictTime UTC-factory validation. Scenario 02 compares standard direct equality with a StrictTime import guard, and both paths also perform a normalized comparison. These are relevant safety paths, but the report must describe the different stages rather than call them identical operations.

### The result model uses an overloaded “Accepted” field

In different scenarios, `Accepted` can refer to import, conversion, or zone binding. In scenario 02, one import is rejected but the scenario then continues through a valid path. The documentation must therefore name the exact operation that was accepted or rejected instead of interpreting the field as success or failure of the whole scenario.

### Both test runs are now recorded

The checked-in test summaries dated 1 December 2026 show six passed tests each for StandardDotNet.Tests and StrictTime.Tests, with zero failures or tests not run. These are recorded outcomes for selected scenario assertions, not comprehensive safety verification. Both projects were rerun on 1 December 2026; the updated results are committed in `687bf23`.

### Scenario 03 paths are now aligned

The StrictTime experiment and its unit test now both use `LocalDateTime.FromDateTime(input)` before binding the value to Stockholm. This removes the earlier construction-path mismatch.

### Recorded environment and reproducibility

The checked-in comparison outputs dated 1 December 2026 include Windows 10.0.19045, .NET runtime 10.0.15, SDK 11.0.100, X64, local time zone and a Git commit ID. The commit ID does not prove whether uncommitted changes were present during execution.

## Evidence relevant to the research question

Within the six tested cases:

- StrictTime demonstrated additional enforcement in scenarios 01, 02, and 06, subject to the operation-stage qualifications above.
- StrictTime produced the same correct results as standard .NET in scenarios 03 and 04; these cases demonstrate compatibility, not superiority.
- Both approaches rejected the tested nonexistent-time conversion in scenario 05; StrictTime’s observed improvement was a more specific domain exception, not earlier detection or stronger prevention.
- The results support the claim that selected unsafe paths can be made harder to take through constrained types and validation rules.
- The results do not support a claim that StrictTime is generally more correct than .NET or safer in every date-and-time operation.

The final report should use these bounded claims together with the literature review and the stated threats to validity.

## Verification references

- [Microsoft: `DateTime.ToUniversalTime`](https://learn.microsoft.com/dotnet/api/system.datetime.touniversaltime)
- [Microsoft: `DateTime` equality](https://learn.microsoft.com/dotnet/api/system.datetime.op_equality)
- [Microsoft: `TimeZoneInfo.ConvertTimeToUtc`](https://learn.microsoft.com/dotnet/api/system.timezoneinfo.converttimetoutc)
- [Microsoft: `TimeZoneInfo.IsInvalidTime`](https://learn.microsoft.com/dotnet/api/system.timezoneinfo.isinvalidtime)
- [Microsoft: `TimeZoneInfo.IsAmbiguousTime`](https://learn.microsoft.com/dotnet/api/system.timezoneinfo.isambiguoustime)
- [Microsoft: `DateTimeOffset.ToUniversalTime`](https://learn.microsoft.com/dotnet/api/system.datetimeoffset.touniversaltime)
