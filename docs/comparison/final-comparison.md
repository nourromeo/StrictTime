# Final comparison results

## Purpose and separation from analysis

This document completes step 30 of the graduation-project plan. It records the experimental setup and the factual results of six paired scenarios: one execution with standard .NET date-and-time APIs and one execution with StrictTime.

Interpretation, benefits, limitations, and comparative judgments are kept in [analysis.md](analysis.md). This separation makes it possible to distinguish what was observed from what was concluded.

## Evidence

The comparison is based on generated output and executable tests:

- [Standard .NET experiment output](../experiments/standard/standard-dotnet-output.txt)
- [StrictTime experiment output](../experiments/strict-time/strict-time-output.txt)
- [StrictTime unit-test summary](../experiments/strict-time/strict-time-test-output.txt)
- [StrictTime scenario tests](../../tests/StrictTime.Tests/StrictTimeScenarioTests.cs)

## Recorded execution environment

| Item | Recorded value |
| --- | --- |
| Target framework | `net10.0` |
| Test framework | xUnit v3 `4.0.1` |
| Test platform | Microsoft Testing Platform; TRX extension `2.4.0` |
| Machine time-zone identifier observed by the standard runner | `W. Europe Standard Time` |
| Named zone requested by the scenarios | `Europe/Stockholm`, with `W. Europe Standard Time` fallback |
| StrictTime unit-test run | `2026-09-17T20:58:10.9273099Z`; duration `0.418` seconds |
| Operating system | A Windows-compatible run is evidenced by the recorded Windows zone identifier; the exact OS version was not captured |
| Exact .NET SDK version | Not pinned or written into the raw output; only the `net10.0` target is recorded |
| Exact Git commit used for the recorded run | Not embedded in the raw output |

The missing OS, SDK, and commit details are documented rather than reconstructed after the run. A future rerun can add them to the generated output.

## Result fields

Each scenario records:

1. the risk being examined;
2. the fixed input;
3. the exact standard .NET operation;
4. the matching StrictTime operation;
5. the expected safe behavior used by the project;
6. the actual result for each approach;
7. the point at which a risk was detected or left undetected;
8. the executable test that verifies the StrictTime behavior.

## Scenario 01: Unspecified value converted to UTC

### Risk examined

A date and clock value has no declared time-zone meaning. Converting it to UTC may depend on an unstated machine setting.

### Fixed input

```text
2026-07-10 12:00:00
DateTimeKind.Unspecified
```

### Operations

Standard .NET:

```csharp
input.ToUniversalTime()
```

StrictTime:

```csharp
UtcDateTime.FromDateTime(input)
```

### Expected safe behavior

The missing meaning must not be replaced silently by the machine-local time zone. The caller should be required to state whether the value is UTC or a local clock value belonging to a specific zone.

### Actual standard .NET result

The operation was accepted. No warning or exception was produced. The experiment machine's local zone was assumed, and the value became `2026-07-10 10:00:00Z`.

### Actual StrictTime result

The operation was rejected immediately with `TimeKindException`. No machine-local zone was assumed.

### Detection point

- Standard .NET: the missing meaning was not reported.
- StrictTime: detected at the `UtcDateTime.FromDateTime` boundary.

### Executable evidence

`ST01_UnspecifiedDateTime_CannotBecomeUtcImplicitly`

## Scenario 02: UTC and local values compared directly

### Risk examined

Two values show the same clock reading but represent different time bases. A direct comparison may report equality without first converting both values to comparable instants.

### Fixed input

```text
UTC value:   2026-07-10 12:00:00, DateTimeKind.Utc
Local value: 2026-07-10 12:00:00, DateTimeKind.Local
```

### Operations

Standard .NET:

```csharp
utc == local
```

StrictTime:

```csharp
UtcDateTime.FromDateTime(utcInput)
LocalDateTime.FromDateTime(machineLocalInput)
```

The valid StrictTime comparison path then assigned `Europe/Stockholm` to a local 12:00 clock value and converted it to UTC before comparison.

### Expected safe behavior

Values with different time meanings should not be compared as instants until the local clock has a declared zone and both values use a common basis.

### Actual standard .NET result

The direct comparison was accepted and returned `True`. The equality operator compared the internal clock ticks without requiring normalization.

### Actual StrictTime result

The machine-local `DateTime` was rejected with `TimeKindException`. After the local clock was explicitly assigned to Stockholm, it converted to `10:00Z`, which was not equal to `12:00Z`.

### Detection point

- Standard .NET: no warning or exception was produced.
- StrictTime: the incompatible local value was rejected when it entered the typed API.

### Executable evidence

`ST02_UtcAndLocalClock_MustBeNormalizedBeforeComparison`

## Scenario 03: Explicit Stockholm conversion

### Risk examined

A valid local clock value must be converted using the intended source time zone rather than a machine default.

### Fixed input

```text
2026-07-10 12:00:00
DateTimeKind.Unspecified
Zone: Europe/Stockholm
```

### Operations

Standard .NET:

```csharp
TimeZoneInfo.ConvertTimeToUtc(input, stockholm)
```

StrictTime:

```csharp
LocalDateTime.FromDateTime(input)
    .InZone(stockholm)
    .ToUtc()
```

### Expected safe behavior

Both approaches should accept the fully specified valid input and return `2026-07-10 10:00:00Z`.

### Actual results

Both standard .NET and StrictTime accepted the operation and returned `10:00Z`.

### Detection point

No error existed to detect. The source zone was supplied before conversion in both approaches.

### Executable evidence

`ST03_ExplicitStockholmZone_ConvertsLocalNoonToTenUtc`

## Scenario 04: Offset value converted to UTC

### Risk examined

A clock value with a numeric offset identifies an instant, but the offset must not be treated as the identity of a named time zone.

### Fixed input

```text
2026-07-10T12:00:00+02:00
```

### Operations

Standard .NET:

```csharp
input.ToUniversalTime()
```

StrictTime:

```csharp
OffsetDateTime.FromDateTimeOffset(input).ToUtc()
```

### Expected safe behavior

Both approaches should preserve the `+02:00` offset information and return `2026-07-10 10:00:00Z`.

### Actual results

Both standard .NET and StrictTime accepted the value and returned `10:00Z`.

### Detection point

No invalid value existed to detect. Both approaches had enough information to identify the instant.

### Executable evidence

`ST04_OffsetPlusTwo_ConvertsToTenUtc`

## Scenario 05: Nonexistent local time during the spring DST transition

### Risk examined

On 29 March 2026, the Stockholm clock moves forward. The local clock reading 02:30 does not exist and must not be converted into an instant.

### Fixed input

```text
2026-03-29 02:30:00
Zone: Europe/Stockholm
```

### Operations

Standard .NET:

```csharp
stockholm.IsInvalidTime(input)
TimeZoneInfo.ConvertTimeToUtc(input, stockholm)
```

StrictTime:

```csharp
LocalDateTime.Create(2026, 3, 29, 2, 30)
    .InZone(stockholm)
```

### Expected safe behavior

The zone-free clock value may exist as data, but binding it to Stockholm must be rejected because the reading does not exist in that zone.

### Actual standard .NET result

`IsInvalidTime` returned `True`. The conversion was rejected with `ArgumentException`.

### Actual StrictTime result

`LocalDateTime` could be created. Binding it to Stockholm was rejected with `InvalidLocalTimeException`.

### Detection point

Both approaches detected the problem when the local clock was evaluated against the zone, not when the zone-free clock value was created.

### Executable evidence

`ST05_InvalidDstTime_IsRejected`

## Scenario 06: Ambiguous local time during the autumn DST transition

### Risk examined

On 25 October 2026, the Stockholm clock repeats 02:30. The clock value can therefore identify two different instants and must not become one definite instant without a resolution decision.

### Fixed input

```text
2026-10-25 02:30:00
Zone: Europe/Stockholm
Possible offsets: +01:00 and +02:00
```

### Operations

Standard .NET:

```csharp
stockholm.IsAmbiguousTime(input)
stockholm.GetAmbiguousTimeOffsets(input)
TimeZoneInfo.ConvertTimeToUtc(input, stockholm)
```

StrictTime:

```csharp
LocalDateTime.Create(2026, 10, 25, 2, 30)
    .InZone(stockholm)
```

### Expected safe behavior

The ambiguity should either be rejected or require the caller to choose one of the two offsets explicitly.

### Actual standard .NET result

The ambiguity check returned `True` and exposed both possible offsets. Conversion nevertheless completed, assumed standard time, and returned `2026-10-25 01:30:00Z`.

### Actual StrictTime result

Zone binding was rejected with `AmbiguousLocalTimeException`. No offset was selected.

### Detection point

- Standard .NET: ambiguity was visible only through an explicit check; the conversion API still completed.
- StrictTime: the operation stopped during zone binding.

### Executable evidence

`ST06_AmbiguousDstTime_IsRejected`

## Compact factual matrix

| Scenario | Standard .NET accepted the final operation | Standard .NET detection | StrictTime accepted the final operation | StrictTime detection |
| --- | ---: | --- | ---: | --- |
| 01 | Yes | None | No | `TimeKindException` at UTC creation |
| 02 | Yes | None | No | `TimeKindException` at the typed boundary |
| 03 | Yes | No error present | Yes | No error present |
| 04 | Yes | No error present | Yes | No error present |
| 05 | No | Invalid-zone check and conversion | No | `InvalidLocalTimeException` during zone binding |
| 06 | Yes | Ambiguity check reported risk, but conversion completed | No | `AmbiguousLocalTimeException` during zone binding |

## Test verification

The repeatable StrictTime test run recorded:

| Result | Count |
| --- | ---: |
| Total | 6 |
| Succeeded | 6 |
| Failed | 0 |
| Not run | 0 |

The test run verifies that the six StrictTime behaviors are reproducible in the recorded test environment. It does not by itself establish safety for every date-and-time use case.
