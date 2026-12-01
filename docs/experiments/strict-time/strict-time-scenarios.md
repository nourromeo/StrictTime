# StrictTime comparison scenarios

## Purpose

This experiment implements step 20 of the graduation-project plan. It sends the same six fixed inputs used in the standard .NET experiment through StrictTime and records whether the library accepts the operation, rejects it, or requires the time meaning to be made explicit.

The experiment keeps the dates, clock times, offsets, and Stockholm time zone unchanged. This isolates the effect of the API design and validation rules.

## Evaluation criteria

Each scenario records:

- the exact input;
- the StrictTime operation;
- whether the operation completed or threw an exception;
- when and how the risk was detected;
- the resulting UTC value or rejection behavior.

A result is considered safer when the library either produces the correct instant from explicit information or rejects an input whose meaning cannot be determined safely. Rejecting a valid, fully specified input is not considered an improvement.

## Scenario mapping

| Standard ID | StrictTime ID | Fixed input | Expected StrictTime behavior |
| --- | --- | --- | --- |
| `NET-01` | `ST-01` | `2026-07-10 12:00:00`, `Unspecified` | Reject conversion to `UtcDateTime`; do not assume the machine zone. |
| `NET-02` | `ST-02` | `2026-07-10 12:00:00`, UTC and Local | Reject the machine-local value at the boundary and require normalization before instant comparison. |
| `NET-03` | `ST-03` | `2026-07-10 12:00:00`, Stockholm | Accept the explicit zone and produce `2026-07-10 10:00:00Z`. |
| `NET-04` | `ST-04` | `2026-07-10 12:00:00 +02:00` | Accept the explicit offset and produce `2026-07-10 10:00:00Z`. |
| `NET-05` | `ST-05` | `2026-03-29 02:30:00`, Stockholm | Reject with `InvalidLocalTimeException`. |
| `NET-06` | `ST-06` | `2026-10-25 02:30:00`, Stockholm | Reject with `AmbiguousLocalTimeException`; do not choose an offset silently. |

## Important interpretation

The third and fourth scenarios are positive controls. StrictTime must accept them and return the same correct instants as standard .NET. The other scenarios measure whether unclear, invalid, or ambiguous values are stopped earlier or made explicit.

`ST-02` cannot execute the unsafe expression used by standard .NET because `UtcDateTime` and `LocalDateTime` are separate types. The executable test therefore verifies two observable parts of the rule: a `DateTimeKind.Local` value is rejected by `LocalDateTime`, and the same Stockholm clock reading differs from `12:00 UTC` after explicit normalization.

In the updated NET-02 run, direct equality returned `True`. The local clock fields were then explicitly reinterpreted as `Unspecified` using `DateTime.SpecifyKind(local, DateTimeKind.Unspecified)` and converted with `TimeZoneInfo.ConvertTimeToUtc(clockTime, stockholm)`. The result was `10:00Z`, and comparison with `12:00Z` returned `False`, matching ST-02 after normalization. This reinterpretation assumes the clock reading belongs to Stockholm; it is not a general conversion of arbitrary machine-local values. The observed difference is enforcement at the import boundary, not the ability to calculate the correct instant.

## Run the experiment

Run the comparison project from Visual Studio, or run only the StrictTime scenarios from the repository root:

```powershell
dotnet run --project .\experiments\Standard-StrictTime.Comparison\StrictTime.Comparison.csproj -- --strict
```

The runner automatically overwrites `docs/experiments/strict-time/strict-time-output.txt`. The observations remain separate from the standard .NET output so that the two raw result sets are independently traceable. The output also records the generation time, operating system, .NET runtime, .NET SDK, process architecture, local time zone, and Git commit.

## Run the repeatable tests

The repository-level `global.json` selects `Microsoft.Testing.Platform` for both xUnit v3 test projects. Each project has its own `testconfig.json` and results directory; TRX filenames are supplied explicitly.

Run all tests from Visual Studio Test Explorer, or use:

```powershell
dotnet test .\StrictTime.sln
```

The `StrictTime.Tests` project writes its readable summary automatically. Generate the TRX report explicitly:

```powershell
dotnet run --project tests/StrictTime.Tests -- --report-trx --report-trx-filename strict-time-test-results.trx
```

Evidence files:

- `docs/experiments/strict-time/strict-time-test-output.txt` is the small human-readable summary. It lists `ST-01` through `ST-06`, the counts of succeeded, failed, and not-run tests, the duration, and a UTC generation timestamp.
- `docs/experiments/strict-time/strict-time-test-results.trx` is the official detailed report produced by Microsoft Testing Platform.

The text summary is written by an xUnit assembly fixture after the test assembly finishes. Its timestamp changes on every complete run, so Visual Studio shows it in Git Changes even when the six tests produce the same successful result. Scenario `ST-03` now uses `LocalDateTime.FromDateTime(input)` exactly as the experiment runner does. Commit both updated reports together with `strict-time-output.txt` after running them on the project machine.

## Sources

Documentation checked on 2026-09-17:

- [xUnit shared context: assembly fixtures](https://xunit.net/docs/shared-context#assembly-fixture)

Microsoft date and time documentation checked on 2026-09-16:

- [DateTime.ToUniversalTime](https://learn.microsoft.com/en-us/dotnet/api/system.datetime.touniversaltime?view=net-10.0)
- [DateTime equality operator](https://learn.microsoft.com/en-us/dotnet/api/system.datetime.op_equality?view=net-10.0)
- [TimeZoneInfo.ConvertTimeToUtc](https://learn.microsoft.com/en-us/dotnet/api/system.timezoneinfo.converttimetoutc?view=net-10.0)
- [TimeZoneInfo.IsInvalidTime](https://learn.microsoft.com/en-us/dotnet/api/system.timezoneinfo.isinvalidtime?view=net-10.0)
- [TimeZoneInfo.IsAmbiguousTime](https://learn.microsoft.com/en-us/dotnet/api/system.timezoneinfo.isambiguoustime?view=net-10.0)
- [Compare DateTime, DateOnly, DateTimeOffset, and TimeOnly](https://learn.microsoft.com/en-us/dotnet/standard/datetime/choosing-between-datetime)
