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

## Run the experiment

From the repository root in PowerShell:

```powershell
dotnet run --project .\experiments\Standard-StrictTime.Comparison\StrictTime.Comparison.csproj -- --strict |
    Tee-Object -FilePath .\docs\experiments\strict-time\strict-time-output.txt
```

The `--strict` option runs only the StrictTime scenarios. The observations are saved separately from the standard .NET output so that the two raw result sets remain independently traceable.

## Run the repeatable tests

The repository-level `global.json` selects `Microsoft.Testing.Platform`, which is required for the xUnit v3 test project when `dotnet test` is executed with the .NET 10 SDK.

```powershell
dotnet test .\StrictTime.sln |
    Tee-Object -FilePath .\docs\experiments\strict-time\strict-time-test-output.txt
```

The test run is the measured verification. The expected results in this document must not be reported as observed results until the command has completed successfully. Commit `strict-time-output.txt` and `strict-time-test-output.txt` after running them on the project machine.

## Sources

Microsoft documentation checked on 2026-09-16:

- [DateTime.ToUniversalTime](https://learn.microsoft.com/en-us/dotnet/api/system.datetime.touniversaltime?view=net-10.0)
- [DateTime equality operator](https://learn.microsoft.com/en-us/dotnet/api/system.datetime.op_equality?view=net-10.0)
- [TimeZoneInfo.ConvertTimeToUtc](https://learn.microsoft.com/en-us/dotnet/api/system.timezoneinfo.converttimetoutc?view=net-10.0)
- [TimeZoneInfo.IsInvalidTime](https://learn.microsoft.com/en-us/dotnet/api/system.timezoneinfo.isinvalidtime?view=net-10.0)
- [TimeZoneInfo.IsAmbiguousTime](https://learn.microsoft.com/en-us/dotnet/api/system.timezoneinfo.isambiguoustime?view=net-10.0)
- [Compare DateTime, DateOnly, DateTimeOffset, and TimeOnly](https://learn.microsoft.com/en-us/dotnet/standard/datetime/choosing-between-datetime)
