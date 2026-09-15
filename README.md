# StrictTime

StrictTime is a small .NET library prototype for safer and clearer handling of date and time values.

The library will separate four time concepts:

- `UtcDateTime`: a date and time confirmed to be UTC.
- `LocalDateTime`: a local date and time without a time zone.
- `OffsetDateTime`: a date and time with a UTC offset.
- `ZonedDateTime`: a date and time connected to a specific time zone.

## Project structure

```text
StrictTime.sln
src/
└── StrictTime/
    └── StrictTime.csproj
```

The repository currently contains the initial .NET library project. The time types and their validation and conversion logic will be implemented in later steps of the thesis project.
