# Standard .NET time scenarios

## Purpose

This experiment implements step 19 of the graduation-project plan. It records how the standard .NET date and time APIs behave before the same inputs are evaluated with StrictTime in step 20.

The experiment runner and its matching unit-test project use only `DateTime`, `DateTimeOffset`, and `TimeZoneInfo`. No StrictTime type is referenced. The runner records readable observations, while the tests assert the six expected standard .NET behaviors automatically.

## Comparison rules

Each scenario records:

- the exact input;
- the operation that was executed;
- whether the operation completed or threw an exception;
- whether .NET exposed the time-related risk;
- the value or behavior that was observed.

The same dates, clock times, offsets, and time zone will be reused in the StrictTime scenarios.

## Fixed inputs

| ID | Scenario | Fixed input |
| --- | --- | --- |
| `NET-01` | Unspecified value converted with the machine default | `2026-07-10 12:00:00`, `DateTimeKind.Unspecified` |
| `NET-02` | Direct and normalized comparison of Local and UTC values | `2026-07-10 12:00:00` with `Local` and `Utc` kinds |
| `NET-03` | Explicit time-zone conversion | `2026-07-10 12:00:00`, `Europe/Stockholm` |
| `NET-04` | Offset-to-UTC conversion | `2026-07-10 12:00:00 +02:00` |
| `NET-05` | Invalid local time during the DST spring transition | `2026-03-29 02:30:00`, `Europe/Stockholm` |
| `NET-06` | Ambiguous local time during the DST autumn transition | `2026-10-25 02:30:00`, `Europe/Stockholm` |

The runner falls back to the Windows identifier `W. Europe Standard Time` if the IANA identifier `Europe/Stockholm` is unavailable.

## Documented .NET behavior

| ID | Behavior to observe |
| --- | --- |
| `NET-01` | `DateTime.ToUniversalTime()` accepts an `Unspecified` value and treats it as machine-local time. The result can therefore depend on the machine configuration. |
| `NET-02` | Standard `DateTime` comparison allows values with different `DateTimeKind` values to be compared without requiring an explicit conversion. |
| `NET-03` | `TimeZoneInfo.ConvertTimeToUtc` can perform an explicit conversion when the source time zone is supplied. |
| `NET-04` | `DateTimeOffset` identifies an exact instant through its offset, but the offset does not retain a named time-zone identity. |
| `NET-05` | The `DateTime` value can be constructed. `IsInvalidTime` reports the DST gap, and `ConvertTimeToUtc` throws `ArgumentException`. |
| `NET-06` | `IsAmbiguousTime` reports the overlap. `ConvertTimeToUtc` still completes and assumes standard time unless the caller handles the ambiguity explicitly. |

In the updated NET-02 run, direct equality returned `True`. The local clock fields were then explicitly reinterpreted as `Unspecified` using `DateTime.SpecifyKind(local, DateTimeKind.Unspecified)` and converted with `TimeZoneInfo.ConvertTimeToUtc(clockTime, stockholm)`. The result was `10:00Z`, and comparison with `12:00Z` returned `False`, matching ST-02 after normalization. This reinterpretation assumes the clock reading belongs to Stockholm; it is not a general conversion of arbitrary machine-local values. The observed difference is enforcement at the import boundary, not the ability to calculate the correct instant.

## Run and capture the observations

Run the comparison project from Visual Studio, or run only the standard scenarios from the repository root:

```powershell
dotnet run --project .\experiments\Standard-StrictTime.Comparison\StrictTime.Comparison.csproj -- --standard
```

The runner automatically overwrites `docs/experiments/standard/standard-dotnet-output.txt`. In addition to every observed result, the output records the generation time, operating system, .NET runtime, .NET SDK, process architecture, local time zone, and Git commit.

## Run the repeatable standard .NET tests

Run all tests from Visual Studio Test Explorer, or use:

```powershell
dotnet test .\StrictTime.sln
```

The separate `StandardDotNet.Tests` project asserts `NET-01` through `NET-06` and writes a readable summary. Generate the detailed TRX report explicitly:

```powershell
dotnet run --project tests/StandardDotNet.Tests -- --report-trx --report-trx-filename standard-dotnet-test-results.trx
```

Evidence files:

- `docs/experiments/standard/standard-dotnet-test-output.txt`: readable per-scenario status, totals, duration, UTC timestamp, and basic environment data.
- `docs/experiments/standard/standard-dotnet-test-results.trx`: the detailed Microsoft Testing Platform report.

Commit these two generated files together with `standard-dotnet-output.txt` after the run.

## Sources

Microsoft documentation checked on 2026-09-16:

- [DateTime.Kind](https://learn.microsoft.com/en-us/dotnet/api/system.datetime.kind?view=net-10.0)
- [DateTime.ToUniversalTime](https://learn.microsoft.com/en-us/dotnet/api/system.datetime.touniversaltime?view=net-10.0)
- [DateTime equality operator](https://learn.microsoft.com/en-us/dotnet/api/system.datetime.op_equality?view=net-10.0)
- [TimeZoneInfo.ConvertTimeToUtc](https://learn.microsoft.com/en-us/dotnet/api/system.timezoneinfo.converttimetoutc?view=net-10.0)
- [TimeZoneInfo.IsInvalidTime](https://learn.microsoft.com/en-us/dotnet/api/system.timezoneinfo.isinvalidtime?view=net-10.0)
- [TimeZoneInfo.IsAmbiguousTime](https://learn.microsoft.com/en-us/dotnet/api/system.timezoneinfo.isambiguoustime?view=net-10.0)
- [Compare DateTime, DateOnly, DateTimeOffset, and TimeOnly](https://learn.microsoft.com/en-us/dotnet/standard/datetime/choosing-between-datetime)
