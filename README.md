# StrictTime

StrictTime is a small .NET library prototype for safer and clearer handling of date and time values.

The library separates four time concepts:

- `UtcDateTime`: a date and time confirmed to be UTC.
- `LocalDateTime`: a local date and time without a time zone.
- `OffsetDateTime`: a date and time with a UTC offset.
- `ZonedDateTime`: a date and time connected to a specific time zone.

## Safety rules

- `UtcDateTime` accepts only `DateTimeKind.Utc`.
- `LocalDateTime` accepts only `DateTimeKind.Unspecified`, making the missing time zone explicit.
- A `LocalDateTime` cannot become UTC until a `TimeZoneInfo` is supplied.
- Invalid local times during a daylight-saving transition are rejected.
- Ambiguous local times during a daylight-saving transition are rejected instead of silently choosing an offset.
- Conversions between UTC, offset, and time-zone values are explicit.

## Example

```csharp
using StrictTime;

LocalDateTime local = LocalDateTime.Create(2026, 7, 10, 12, 0);
TimeZoneInfo stockholm = TimeZoneInfo.FindSystemTimeZoneById("Europe/Stockholm");

ZonedDateTime zoned = local.InZone(stockholm);
UtcDateTime utc = zoned.ToUtc();
OffsetDateTime offset = zoned.ToOffsetDateTime();
```

## Project structure

```text
StrictTime.sln
src/
└── StrictTime/
    ├── Exceptions/
    │   ├── AmbiguousLocalTimeException.cs
    │   ├── InvalidLocalTimeException.cs
    │   ├── StrictTimeException.cs
    │   └── TimeKindException.cs
    ├── LocalDateTime.cs
    ├── OffsetDateTime.cs
    ├── StrictTime.csproj
    ├── UtcDateTime.cs
    └── ZonedDateTime.cs
```
