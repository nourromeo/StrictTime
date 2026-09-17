# StrictTime

StrictTime is a small .NET library prototype for safer and clearer handling of date and time values.

The library separates UTC, local, offset, and time-zone-aware values into different types. This makes the meaning of a value explicit and prevents unclear or silent conversions.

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
- Ambiguous local times during a daylight-saving transition are rejected instead of silently choosing an offset.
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

## Exceptions

| Exception | Thrown when |
| --- | --- |
| `TimeKindException` | A `DateTime` has a different `DateTimeKind` than the receiving type requires |
| `InvalidLocalTimeException` | A local date and time does not exist because the clock moves forward during a daylight-saving transition |
| `AmbiguousLocalTimeException` | A local date and time maps to more than one UTC value because the clock moves backward during a daylight-saving transition |

All StrictTime validation exceptions inherit from `StrictTimeException`.

## Comparison experiment

The comparison runner implements the six standard .NET scenarios from step 19 and the matching StrictTime scenarios from step 20. Both sides use the same dates, clock times, offsets, and Stockholm time zone.

Run the comparison project from Visual Studio or with the command below:

```powershell
dotnet run --project .\experiments\Standard-StrictTime.Comparison\StrictTime.Comparison.csproj
```

Each run writes both raw result sets automatically:

- `docs/experiments/standard/standard-dotnet-output.txt`
- `docs/experiments/strict-time/strict-time-output.txt`

Use `--standard` or `--strict` when only one side should run and be updated.

The repeatable StrictTime checks are implemented in `tests/StrictTime.Tests/StrictTimeScenarioTests.cs`. Running all tests from Visual Studio Test Explorer or with `dotnet test .\StrictTime.sln` automatically overwrites two reports:

- `docs/experiments/strict-time/strict-time-test-output.txt`: a small readable summary with every scenario, totals, duration, and a UTC timestamp.
- `docs/experiments/strict-time/strict-time-test-results.trx`: the official detailed test-platform report.

The timestamp makes the text summary appear in Git Changes after every complete run, even when all result counts remain unchanged.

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
