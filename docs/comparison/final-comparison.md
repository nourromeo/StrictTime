# Final comparison results

## Purpose

This document completes step 30 of the graduation-project plan. It records the inputs, operations, and observed results of six paired scenarios using standard .NET date-and-time APIs and StrictTime.

Interpretation and comparative judgments are kept in [analysis.md](analysis.md). The wording in this file is deliberately limited to what the experiment actually executed and observed.

## Evidence

- [Standard .NET experiment output](../experiments/standard/standard-dotnet-output.txt)
- [Standard .NET unit-test summary](../experiments/standard/standard-dotnet-test-output.txt)
- [Standard .NET scenario tests](../../tests/StandardDotNet.Tests/StandardDotNetScenarioTests.cs)
- [StrictTime experiment output](../experiments/strict-time/strict-time-output.txt)
- [StrictTime unit-test summary](../experiments/strict-time/strict-time-test-output.txt)
- [StrictTime scenario tests](../../tests/StrictTime.Tests/StrictTimeScenarioTests.cs)
- [Standard .NET scenario runner](../../experiments/Standard-StrictTime.Comparison/StandardDotNetScenarios.cs)
- [StrictTime scenario runner](../../experiments/Standard-StrictTime.Comparison/StrictTimeScenarios.cs)

## Recorded execution environment

| Item | Recorded value |
| --- | --- |
| Target framework | `net10.0` |
| Test framework | xUnit v3 `4.0.1` |
| Test platform | Microsoft Testing Platform; TRX extension `2.4.0` |
| Machine time-zone identifier observed by the standard runner | `W. Europe Standard Time` |
| Named zone requested by the scenarios | `Europe/Stockholm`, with `W. Europe Standard Time` fallback |
| Standard .NET test run | 1 December 2026; 6 passed, 0 failed |
| StrictTime test run | 1 December 2026; 6 passed, 0 failed |
| OS | `Microsoft Windows 10.0.19045` |
| .NET runtime | `.NET 10.0.15` |
| SDK and architecture in comparison logs | `11.0.100`, `X64` |
| Git commit recorded in comparison logs | `f6271c0d26b8ca87241c44f22af8eb7436b86160` |

## How the results are recorded

The following stages are distinguished because they are not equivalent:

1. **Value construction:** whether a date-and-clock value can exist before a zone is attached.
2. **Risky operation:** the conversion, import, comparison, or zone binding being examined.
3. **Detection point:** the exact stage at which a risk is reported.
4. **Final outcome:** a returned value or a thrown exception.

The word “rejected” refers to the named risky operation, not necessarily to construction of the original zone-free value or to the entire scenario.

## Scenario 01: Unspecified value treated as UTC

### Question tested

What happens when a clock value without declared UTC or zone meaning is passed into a path that is expected to produce a UTC value?

### Fixed input

```text
2026-07-10 12:00:00
DateTimeKind.Unspecified
```

### Standard .NET operation and result

```csharp
input.ToUniversalTime()
```

The operation completed without warning or exception. Because the input was `Unspecified`, the tested API treated it as machine-local time. On the experiment machine, whose local zone was `W. Europe Standard Time`, the result was `2026-07-10 10:00:00Z`.

### StrictTime operation and result

```csharp
UtcDateTime.FromDateTime(input)
```

The UTC factory rejected the value with `TimeKindException` because its `Kind` was not `Utc`. No machine-local zone was used by this operation.

### Factual comparison

The two calls are related but not identical operations: standard .NET performed a conversion, while StrictTime validated whether the input was already a confirmed UTC value. The experiment therefore demonstrates that StrictTime blocks direct admission of an unspecified value at its UTC type boundary. It does not demonstrate that StrictTime can verify the programmer’s real-world intent if the input is falsely labelled.

### Executable StrictTime evidence

`ST01_UnspecifiedDateTime_CannotBecomeUtcImplicitly`

## Scenario 02: UTC and machine-local values mixed before normalization

### Question tested

Can two `DateTime` values with the same clock ticks but different `Kind` meanings be compared directly, and how does StrictTime prevent an equivalent unnormalized path?

### Fixed input

```text
UTC value:   2026-07-10 12:00:00, DateTimeKind.Utc
Local value: 2026-07-10 12:00:00, DateTimeKind.Local
```

### Standard .NET operation and result

```csharp
utc == local
```

The comparison completed without warning or exception and returned `True`. The equality operator compared the clock ticks and did not require the values to be normalized to a common time basis.

In the updated NET-02 run, direct equality returned `True`. The local clock fields were then explicitly reinterpreted as `Unspecified` using `DateTime.SpecifyKind(local, DateTimeKind.Unspecified)` and converted with `TimeZoneInfo.ConvertTimeToUtc(clockTime, stockholm)`. The result was `10:00Z`, and comparison with `12:00Z` returned `False`, matching ST-02 after normalization. This reinterpretation assumes the clock reading belongs to Stockholm; it is not a general conversion of arbitrary machine-local values. The observed difference is enforcement at the import boundary, not the ability to calculate the correct instant.

### StrictTime operations and results

```csharp
UtcDateTime.FromDateTime(utcInput)
LocalDateTime.FromDateTime(machineLocalInput)
```

The UTC value was accepted. Importing the machine-local value into `LocalDateTime` was rejected with `TimeKindException`, because that type accepts a zone-free `Unspecified` clock value rather than a machine-dependent `Local` value.

The scenario then used the valid path:

```csharp
LocalDateTime.Create(2026, 7, 10, 12, 0)
    .InZone(stockholm)
    .ToUtc()
```

The Stockholm clock converted to `10:00Z`. It was then compared with `12:00Z`, and the result was `False`.

### Factual comparison

StrictTime did not detect an error during a mixed comparison, because no mixed-type comparison was executed. It stopped the tested unsafe path earlier by rejecting the machine-local import. Its public model also exposes no direct equality operation between `LocalDateTime` and `UtcDateTime`; the runtime experiment itself verifies the import guard and the normalized comparison, not a compiler diagnostic.

### Executable StrictTime evidence

`ST02_UtcAndLocalClock_MustBeNormalizedBeforeComparison`

## Scenario 03: Explicit Stockholm conversion

### Question tested

Do both approaches preserve a correct result when the local clock and its source zone are supplied explicitly?

### Fixed input

```text
2026-07-10 12:00:00
DateTimeKind.Unspecified
Zone: Europe/Stockholm
```

### Standard .NET operation and result

```csharp
TimeZoneInfo.ConvertTimeToUtc(input, stockholm)
```

The operation accepted the input and returned `2026-07-10 10:00:00Z`.

### StrictTime operation and result

```csharp
LocalDateTime.FromDateTime(input)
    .InZone(stockholm)
    .ToUtc()
```

The operation accepted the input and returned `2026-07-10 10:00:00Z`.

### Factual comparison

Both tested paths required the source zone and produced the same correct instant. No safety advantage was observed for StrictTime in this scenario. StrictTime expressed the stages through separate domain types, while the tested .NET overload expressed the source value and zone in one conversion call. This scenario is a control showing that the prototype preserves correct explicit conversion behavior.

### Executable StrictTime evidence

`ST03_ExplicitStockholmZone_ConvertsLocalNoonToTenUtc`

## Scenario 04: Offset value converted to UTC

### Question tested

Do both approaches preserve the instant represented by a clock value with a numeric offset?

### Fixed input

```text
2026-07-10T12:00:00+02:00
```

### Standard .NET operation and result

```csharp
input.ToUniversalTime()
```

The `DateTimeOffset` value was converted to `2026-07-10T10:00:00+00:00` while preserving the same instant.

### StrictTime operation and result

```csharp
OffsetDateTime.FromDateTimeOffset(input).ToUtc()
```

The value was converted to `2026-07-10T10:00:00+00:00`.

### Factual comparison

Both approaches had sufficient information and produced the same correct result. Standard .NET already used the offset-aware `DateTimeOffset` type. The experiment observed no additional validation, information, or safety benefit from StrictTime in this case. Its benefit here is limited to consistency with the prototype’s wider type model. Neither approach can infer a unique named time zone from `+02:00` alone.

### Executable StrictTime evidence

`ST04_OffsetPlusTwo_ConvertsToTenUtc`

## Scenario 05: Nonexistent local time during the spring DST transition

### Question tested

What happens when the zone-free clock reading `02:30` is bound to Stockholm on a date when that reading does not exist?

### Fixed input

```text
2026-03-29 02:30:00
Zone: Europe/Stockholm
```

### Standard .NET operations and results

The zone-free `DateTime` value was constructed successfully. The following zone check returned `True`:

```csharp
stockholm.IsInvalidTime(input)
```

The following conversion then threw `ArgumentException`:

```csharp
TimeZoneInfo.ConvertTimeToUtc(input, stockholm)
```

### StrictTime operations and results

The zone-free value was also constructed successfully:

```csharp
LocalDateTime.Create(2026, 3, 29, 2, 30)
```

Binding that value to Stockholm threw `InvalidLocalTimeException`:

```csharp
input.InZone(stockholm)
```

### Factual comparison

Both approaches allowed the zone-free clock value to be created. When the value was evaluated using Stockholm’s time-zone rules, both approaches rejected it because 02:30 did not exist on that date. StrictTime did not detect the problem earlier or provide additional prevention in this scenario. Its demonstrated difference was a domain-specific InvalidLocalTimeException, while the tested .NET conversion threw the more general ArgumentException.

This result applies to the tested `TimeZoneInfo.ConvertTimeToUtc` path and must not be generalized to every .NET conversion API.

### Executable StrictTime evidence

`ST05_InvalidDstTime_IsRejected`

## Scenario 06: Ambiguous local time during the autumn DST transition

### Question tested

Does conversion require the caller to resolve a local clock reading that maps to two possible instants?

### Fixed input

```text
2026-10-25 02:30:00
Zone: Europe/Stockholm
Possible offsets: +01:00 and +02:00
```

### Standard .NET operations and results

```csharp
stockholm.IsAmbiguousTime(input)
stockholm.GetAmbiguousTimeOffsets(input)
```

The explicit checks reported the ambiguity and returned both possible offsets. The conversion call nevertheless completed:

```csharp
TimeZoneInfo.ConvertTimeToUtc(input, stockholm)
```

It applied the standard-time assumption and returned `2026-10-25 01:30:00Z`.

### StrictTime operation and result

```csharp
LocalDateTime.Create(2026, 10, 25, 2, 30)
    .InZone(stockholm)
```

Zone binding threw `AmbiguousLocalTimeException`. No offset was selected.

### Factual comparison

Standard .NET provided APIs that detected the ambiguity, so the experiment must not describe the condition as undetectable. The observed limitation was that the conversion API did not require the caller to resolve it and applied a documented default. StrictTime made unresolved ambiguity a blocking condition. The current prototype does not provide a method for selecting the earlier or later occurrence.

### Executable StrictTime evidence

`ST06_AmbiguousDstTime_IsRejected`

## Demonstrated contribution of StrictTime

The purpose of the study was to examine **where strict type boundaries and mandatory checks change behavior**, not to claim that .NET calculates time incorrectly.

| Evidence | Scenarios | Observation |
| --- | --- | --- |
| Additional validation at selected boundaries | 01, 02, 06 | StrictTime rejected an unspecified value at its UTC-import boundary (01), rejected machine-local import before a normalized comparison (02), and blocked unresolved autumn DST ambiguity (06) |
| Correctness controls | 03, 04 | With an explicit time zone or offset, both returned the same correct UTC instant. This confirms preserved valid behavior, **not additional safety** |
| More specific diagnostic | 05 | Both paths rejected a nonexistent Stockholm time at the same logical stage; StrictTime used a domain-specific exception |

**The operations compared in 01 and 02 are not identical.** The conclusions concern the tested paths and import guards, not equivalent method-to-method benchmarks. StrictTime did not detect the invalid time earlier in 05, and in 06 it has no built-in method to select the earlier or later valid occurrence.

These results support a limited claim: particular implicit assumptions or unresolved choices can be made harder to pass through the prototype's API. The study did not measure real-world defect rates, usability, performance, or general superiority over .NET.

## Compact factual matrix

| Scenario | Standard .NET observed result | StrictTime observed result | Observed difference |
| --- | --- | --- | --- |
| 01 | `Unspecified` was treated as machine-local and converted | UTC factory rejected `Unspecified` | StrictTime guarded its UTC type boundary; the calls were not identical operations |
| 02 | Direct equality `True`; explicit Stockholm conversion to `10:00Z` followed by equality `False` | Machine-local import was rejected; normalized instants compared as `False` | StrictTime prevented the tested unnormalized path before comparison |
| 03 | Explicit Stockholm conversion returned `10:00Z` | Explicit Stockholm conversion returned `10:00Z` | No safety advantage observed; control scenario |
| 04 | Offset conversion returned `10:00Z` | Offset conversion returned `10:00Z` | No additional safety or information observed; control scenario |
| 05 | Zone-free construction succeeded; Stockholm conversion was rejected | Zone-free construction succeeded; Stockholm binding was rejected | Same logical detection stage; StrictTime used a more specific exception |
| 06 | Ambiguity was detectable, but conversion applied the standard-time default | Zone binding rejected unresolved ambiguity | StrictTime required resolution, but supplied no resolver |

## Test verification and limits

The checked-in test summaries from 1 December 2026 show:

| Test project | Total | Passed | Failed | Not run |
| --- | ---: | ---: | ---: | ---: |
| StandardDotNet.Tests | 6 | 6 | 0 | 0 |
| StrictTime.Tests | 6 | 6 | 0 | 0 |
| **Combined** | **12** | **12** | **0** | **0** |

Passing tests confirm their **selected assertions**, including tests expecting exceptions. They do not guarantee full safety. The comparison and both test projects were rerun on 1 December 2026; the updated evidence is committed in `687bf23`. The comparison logs include OS, runtime, SDK, architecture, local zone and a commit ID; the recorded commit ID does not prove the working tree was clean.
