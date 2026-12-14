# StrictTime

![StrictTime](https://raw.githubusercontent.com/nourromeo/StrictTime/main/assets/stricttime-logo.png)

Explicit date and time semantics for .NET 10. StrictTime helps prevent ambiguous conversions and makes elapsed-time and calendar arithmetic distinct.

[NuGet package](https://www.nuget.org/packages/StrictTime) | [Report an issue](https://github.com/nourromeo/StrictTime/issues) | [Research evidence](https://github.com/nourromeo/StrictTime/blob/main/docs/research-readme.md)

## Install

```sh
dotnet add package StrictTime
```

## Quick start

```csharp
using StrictTime;

var zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Stockholm");
var appointment = LocalDateTime.Create(2026, 7, 10, 12, 0).InZone(zone);
Console.WriteLine(appointment.ToUtc().ToDateTime()); // 10:00 UTC
```

## Elapsed time versus calendar time

```csharp
var start = LocalDateTime.Create(2026, 3, 28, 12, 0).InZone(zone);
var elapsed = start.AddDuration(TimeSpan.FromHours(24)); // 13:00 next day
var calendar = start.AddCalendarDays(1); // 12:00 next day
```

## Ambiguous local times

```csharp
var local = LocalDateTime.Create(2026, 10, 25, 2, 30);
var earlier = local.InZone(zone, AmbiguousTimeResolution.Earlier);
var later = local.InZone(zone, AmbiguousTimeResolution.Later);
Console.WriteLine(later.DurationSince(earlier)); // 01:00:00
```

Ambiguous times reject by default; nonexistent local times always reject.

| Type | Meaning |
| --- | --- |
| UtcDateTime | UTC instant |
| LocalDateTime | Calendar date and clock time without zone |
| OffsetDateTime | Date and time with UTC offset |
| ZonedDateTime | Instant associated with a time zone |

Use `UtcDateTime.GetNow(timeProvider)` for injectable clock access.

## Static analysis (StrictTime.Analyzers)

A separate Roslyn analyzer package, version 0.2.0, prepared for publication. It does not require the core library.

After publication:

```sh
dotnet add package StrictTime.Analyzers --version 0.2.0
```

| Rule | Warning |
| --- | --- |
| ST001 | Unspecified DateTime converted to UTC |
| ST002 | Unspecified DateTime converted to local time |
| ST003 | Direct comparison of known UTC and local DateTime values |

Configure severity with `dotnet_diagnostic.ST001.severity = warning` in .editorconfig. The initial rules recognize direct expressions, not general dataflow. No automatic fixes are provided.

[Analyzer documentation](src/StrictTime.Analyzers/README.md) | [Validation methodology](docs/analyzers)

## Scope

Early-stage library built on .NET time-zone calculations. It enforces selected validation policies; the core library does not analyze existing DateTime code or guarantee elimination of time bugs. The original academic comparison did not measure real-world defect reduction or performance.

## Development

```sh
dotnet test --solution StrictTime.sln
```

Core regression and comparison tests plus analyzer tests; CI configured for Windows, Linux and macOS. MIT license.
