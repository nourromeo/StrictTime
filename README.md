# StrictTime

StrictTime is an early-stage .NET 10 library for making time meaning explicit at selected API boundaries. Its demonstrated contribution is validation policy rather than more accurate time-zone calculations.

The library separates UTC, local, offset, and time-zone-aware values into different types. This makes the meaning of a value explicit and prevents unclear or silent conversions.

## Demonstrated contribution of StrictTime

The purpose of the study was to examine **where strict type boundaries and mandatory checks change behavior**, not to claim that .NET calculates time incorrectly.

| Evidence | Scenarios | Observation |
| --- | --- | --- |
| Additional validation at selected boundaries | 01, 02, 06 | StrictTime rejected an unspecified value at its UTC-import boundary (01), rejected machine-local import before a normalized comparison (02), and blocked unresolved autumn DST ambiguity (06) |
| Correctness controls | 03, 04 | With an explicit time zone or offset, both returned the same correct UTC instant. This confirms preserved valid behavior, **not additional safety** |
| More specific diagnostic | 05 | Both paths rejected a nonexistent Stockholm time at the same logical stage; StrictTime used a domain-specific exception |

**The operations compared in 01 and 02 are not identical.** The conclusions concern the tested paths and import guards, not equivalent method-to-method benchmarks. StrictTime did not detect the invalid time earlier in 05, and the original prototype in 06 had no built-in method to select the earlier or later valid occurrence. Version 0.1.0 adds explicit resolution while preserving rejection by default.

These results support a limited claim: particular implicit assumptions or unresolved choices can be made harder to pass through the prototype's API. The study did not measure real-world defect rates, usability, performance, or general superiority over .NET.

## Core types

| Type | Represents | Accepted input | Main operations |
| --- | --- | --- | --- |
| `UtcDateTime` | A date and time confirmed to be UTC | A `DateTime` with `DateTimeKind.Utc`, or a `DateTimeOffset` with a zero offset | `Now`, `FromDateTime`, `ToDateTime`, `ToDateTimeOffset`, `InZone` |
| `LocalDateTime` | A calendar date and clock time without a time zone | A `DateTime` with `DateTimeKind.Unspecified`, or separate date and time components | `Create`, `FromDateTime`, `ToDateTime`, `InZone` |
| `OffsetDateTime` | A date and time with a UTC offset, but without a time-zone identity | A `DateTimeOffset` | `FromDateTimeOffset`, `ToDateTimeOffset`, `ToUtc`, `InZone` |
| `ZonedDateTime` | An exact UTC value connected to a specific time zone | A `UtcDateTime` or `LocalDateTime` together with a `TimeZoneInfo` | `FromUtc`, `FromLocal`, `ToUtc`, `ToOffsetDateTime`, `ToZone` |

## Safety rules

- `UtcDateTime` accepts only `DateTimeKind.Utc`.
- `LocalDateTime` accepts only `DateTimeKind.Unspecified`, making the missing time zone explicit.
- A `LocalDateTime` cannot become UTC until a `TimeZoneInfo` is supplied.
- Invalid local times during a daylight-saving transition are rejected.
- Ambiguous local times are rejected by default; callers may explicitly select the earlier or later UTC instant.
- Conversions between UTC, offset, and time-zone values are explicit.

## Usage

### UTC date and time

```csharp
UtcDateTime utc = UtcDateTime.FromDateTime(DateTime.UtcNow);

DateTime dateTime = utc.ToDateTime();
DateTimeOffset dateTimeOffset = utc.ToDateTimeOffset();
```

`UtcDateTime.Now` can be used when the current UTC date and time is needed:

```csharp
UtcDateTime now = UtcDateTime.Now;
```

### Local date and time without a time zone

```csharp
LocalDateTime local = LocalDateTime.Create(
    2026,
    7,
    10,
    12,
    0);

DateTime dateTime = local.ToDateTime();
```

This value represents a calendar date and clock time only. A time zone must be supplied before it can be converted to an exact UTC value:

```csharp
TimeZoneInfo stockholm =
    TimeZoneInfo.FindSystemTimeZoneById("Europe/Stockholm");

ZonedDateTime zoned = local.InZone(stockholm);
UtcDateTime utc = zoned.ToUtc();
```

### Date and time with an offset

```csharp
DateTimeOffset value = new(
    2026,
    7,
    10,
    12,
    0,
    0,
    TimeSpan.FromHours(2));

OffsetDateTime offset =
    OffsetDateTime.FromDateTimeOffset(value);

UtcDateTime utc = offset.ToUtc();
```

An offset such as `+02:00` does not identify a time zone. More than one time zone can use the same offset.

### Date and time with a time zone

```csharp
UtcDateTime utc = UtcDateTime.Now;

TimeZoneInfo stockholm =
    TimeZoneInfo.FindSystemTimeZoneById("Europe/Stockholm");

ZonedDateTime zoned = utc.InZone(stockholm);

UtcDateTime utcValue = zoned.UtcDateTime;
LocalDateTime localValue = zoned.LocalDateTime;
TimeSpan currentOffset = zoned.Offset;
```

The same instant can be represented in another time zone explicitly:

```csharp
TimeZoneInfo newYork =
    TimeZoneInfo.FindSystemTimeZoneById("America/New_York");

ZonedDateTime inNewYork = zoned.ToZone(newYork);
```

## Core maturity (0.1.0)

```csharp
var zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Stockholm");
var local = LocalDateTime.Create(2026, 10, 25, 2, 30);
var earlier = local.InZone(zone, AmbiguousTimeResolution.Earlier);
var later = local.InZone(zone, AmbiguousTimeResolution.Later);
TimeSpan difference = later.DurationSince(earlier); // 1 hour

var start = LocalDateTime.Create(2026, 3, 28, 12, 0).InZone(zone);
var elapsed = start.AddDuration(TimeSpan.FromHours(24)); // 13:00 next day
var calendar = start.AddCalendarDays(1); // 12:00 next day

var now = UtcDateTime.GetNow(TimeProvider.System);
```

- UTC, offset and zoned values support elapsed arithmetic and explicit instant comparison.
- Local values support calendar arithmetic and local comparison; zoned calendar arithmetic resolves the target local time using the specified policy.
- Calendar month addition clamps to the last valid day of the target month.
- Invalid local times always throw. Ambiguous targets reject by default.
- Cross-type instant comparisons require explicit conversion to a common type. Existing record equality is unchanged.
- Time-zone rules come from the underlying .NET and operating-system time-zone data.

## Build and package

Requires the .NET 10 SDK.

```sh
dotnet test --solution StrictTime.sln
dotnet pack src/StrictTime/StrictTime.csproj -c Release -o artifacts/packages
```

CI builds and tests on Windows, Ubuntu and macOS. Version 0.1.0 is an early release candidate; public NuGet availability is not assumed. No performance or real-world defect reduction claim is made.

## Exceptions

| Exception | Thrown when |
| --- | --- |
| `TimeKindException` | A `DateTime` has a different `DateTimeKind` than the receiving type requires |
| `InvalidLocalTimeException` | A local date and time does not exist because the clock moves forward during a daylight-saving transition |
| `AmbiguousLocalTimeException` | A local date and time maps to more than one UTC value because the clock moves backward during a daylight-saving transition |

All StrictTime validation exceptions inherit from `StrictTimeException`.

## Comparison experiment

The comparison runner implements six .NET and six StrictTime scenarios with corresponding inputs. In scenarios 01 and 02 the operations differ, so they are comparisons of workflows rather than identical API calls.

In the updated NET-02 run, direct equality returned `True`. The local clock fields were then explicitly reinterpreted as `Unspecified` using `DateTime.SpecifyKind(local, DateTimeKind.Unspecified)` and converted with `TimeZoneInfo.ConvertTimeToUtc(clockTime, stockholm)`. The result was `10:00Z`, and comparison with `12:00Z` returned `False`, matching ST-02 after normalization. This reinterpretation assumes the clock reading belongs to Stockholm; it is not a general conversion of arbitrary machine-local values. The observed difference is enforcement at the import boundary, not the ability to calculate the correct instant.

Run the comparison project from Visual Studio or with the command below:

```powershell
dotnet run --project .\experiments\Standard-StrictTime.Comparison\StrictTime.Comparison.csproj
```

Each run writes both raw result sets automatically:

- `docs/experiments/standard/standard-dotnet-output.txt`
- `docs/experiments/strict-time/strict-time-output.txt`

Use `--standard` or `--strict` when only one side should run and be updated.

The automated scenario checks are in `tests/StrictTime.Tests/StrictTimeScenarioTests.cs` and `tests/StandardDotNet.Tests/StandardDotNetScenarioTests.cs`. The checked-in summaries dated 1 December 2026 record six passing tests in each project. Current test runs write readable scenario summaries under `artifacts/test-results/`, separate from archived thesis evidence. Generate TRX reports using:

```powershell
dotnet test --solution StrictTime.sln -- --report-trx
```

Evidence files:

- `docs/experiments/strict-time/strict-time-test-output.txt` and `docs/experiments/standard/standard-dotnet-test-output.txt`: readable test summaries.
- `docs/experiments/strict-time/strict-time-test-results.trx` and `docs/experiments/standard/standard-dotnet-test-results.trx`: detailed test reports.

Generated test artifacts are ignored by Git. The comparison runner itself still writes its raw experiment outputs to the historical paths; avoid overwriting those files unintentionally.

- [Standard .NET scenario documentation](docs/experiments/standard/standard-dotnet-scenarios.md)
- [StrictTime scenario and test documentation](docs/experiments/strict-time/strict-time-scenarios.md)
- [Final comparison table](docs/comparison/final-comparison.md)
- [Analysis of results](docs/comparison/analysis.md)

## Project structure

```text
StrictTime.sln
├── src/
│   └── StrictTime/
│       ├── Exceptions/
│       │   ├── AmbiguousLocalTimeException.cs
│       │   ├── InvalidLocalTimeException.cs
│       │   ├── StrictTimeException.cs
│       │   └── TimeKindException.cs
│       ├── LocalDateTime.cs
│       ├── OffsetDateTime.cs
│       ├── StrictTime.csproj
│       ├── UtcDateTime.cs
│       └── ZonedDateTime.cs
├── tests/
│   ├── StandardDotNet.Tests/
│   │   ├── StandardDotNet.Tests.csproj
│   │   ├── StandardDotNetScenarioTests.cs
│   │   ├── StandardTestRunSummaryFixture.cs
│   │   └── testconfig.json
│   └── StrictTime.Tests/
│       ├── StrictTime.Tests.csproj
│       ├── StrictTimeScenarioTests.cs
│       ├── TestRunSummaryFixture.cs
│       └── testconfig.json
├── experiments/
│   └── Standard-StrictTime.Comparison/
│       ├── Program.cs
│       ├── ScenarioObservation.cs
│       ├── StandardDotNetScenarios.cs
│       ├── StrictTimeScenarios.cs
│       └── StrictTime.Comparison.csproj
└── docs/
    ├── comparison/
    │   ├── analysis.md
    │   └── final-comparison.md
    └── experiments/
        ├── standard/
        │   ├── standard-dotnet-output.txt
        │   ├── standard-dotnet-scenarios.md
        │   ├── standard-dotnet-test-output.txt
        │   └── standard-dotnet-test-results.trx
        └── strict-time/
            ├── strict-time-output.txt
            ├── strict-time-scenarios.md
            ├── strict-time-test-output.txt
            └── strict-time-test-results.trx
```
