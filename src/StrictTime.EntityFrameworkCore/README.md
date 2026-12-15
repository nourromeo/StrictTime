# StrictTime.EntityFrameworkCore

Explicit temporal persistence for EF Core 10 and .NET 10. Version 0.1.0 is a release candidate; installation from public NuGet is intended after publication.

```sh
dotnet add package StrictTime.EntityFrameworkCore --version 0.1.0
```

Add your EF Core relational provider separately.

## Canonical text mapping

```csharp
using StrictTime;
using StrictTime.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

protected override void OnModelCreating(ModelBuilder model)
{
    var entity = model.Entity<Appointment>();
    entity.Property(x => x.Utc).HasStrictTimeStorage();
    entity.Property(x => x.Local).HasStrictTimeStorage();
    entity.Property(x => x.Offset).HasStrictTimeStorage();
    entity.Property(x => x.Zoned).HasStrictTimeStorage();
}
```

The example assumes an Appointment entity with the corresponding four StrictTime properties. Call `db.Model.ValidateStrictTimeStorage()` explicitly after model construction, before using the database. Validation is not automatic and checks model facets, not the deployed database schema.

Canonical JSON text preserves .NET ticks, offset representation and zoned identity. Use Unicode text with no maximum length for zoned values. Minimum configured lengths for UTC, local and offset text are 30, 29 and 40 respectively, including JSON quoting and possible escaping. Nullable scalar properties are supported; EF handles database NULL separately. Do not use offset or zoned text ordering as chronological ordering.

## Numeric tick mapping

```csharp
entity.Property(x => x.Utc).HasStrictTimeUtcTicks();
entity.Property(x => x.Local).HasStrictTimeLocalTicks();
```

These are alternative mappings, not additional converters to apply on top of canonical text. Store as signed 64-bit integers. UTC ticks represent instants; local ticks represent wall-clock values, not instants. Both use the .NET epoch (0001-01-01) and 100 ns units. They are not Unix timestamps. Test provider-specific query translation and index behavior for your queries.

## Structured columns

```csharp
model.Entity<StoredAppointment>().ComplexProperty(x => x.Zoned);
model.Entity<StoredAppointment>().ComplexProperty(x => x.Offset);
```

Here Zoned and Offset are TemporalZonedColumns and TemporalOffsetColumns respectively. Convert using TemporalZonedColumns.FromValue(value) or TemporalOffsetColumns.FromValue(value) before persistence. Call ToValue() explicitly after materialization, before using the temporal value. Zoned ToValue optionally accepts a zone resolver and verifies zone identity, local ticks and offset against the instant. EF does not automatically validate these DTOs on materialization. Query Zoned.UtcTicks for instant ordering; design and verify indexes on the actual mapped columns.

## Compatibility and limitations

Relational contract tests cover SQLite, PostgreSQL and SQL Server; see [comparison evidence](../../docs/data-integration/ef-comparison.md) and [persistence contract](../../docs/data-integration/temporal-persistence-contract.md). No guarantee is made for other providers, arbitrary column transformations, schema drift, migration safety, or production performance. Time zone rules depend on the resolved TimeZoneInfo; inconsistent tuples are rejected but cannot establish the cause of the mismatch. Canonical text and structured representations have different validation boundaries. Existing schemas require an explicit migration plan and round-trip verification before adoption.
