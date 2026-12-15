# Temporal Persistence Contract v1 (proposed)

## Scope
An optional StrictTime.EntityFrameworkCore package targeting EF Core 10 and .NET 10. Core remains independent. Start with portable single-column lossless mapping; structured provider-specific mapping is a separate milestone, not a promise of transparent LINQ translation.

## Invariants
- TP001: UTC, local, offset and zoned values retain their distinct semantics.
- TP002: round trips preserve all representable ticks, original offset and zone identifier.
- TP003: zoned values retain local time, offset, zone ID and UTC evidence; reject inconsistent tuples using current configured rules. A mismatch is not proof of rule drift.
- TP004: no implicit machine-local conversion or culture-dependent formatting.
- TP005: unsupported precision or mapping must fail explicitly where detectable; do not claim protection against arbitrary database-side transformations.
- TP006: nullability follows EF Core semantics; converters do not receive null.
- TP007: distinguish instant equality from representation equality in change tracking.

## Portable baseline
Use canonical invariant strings for scalar types and a versioned zoned representation. Reuse the validated JSON contract rather than duplicating zone validation. Document the package dependency and storage schema. Do not promise lexical chronological ordering for offset or zoned values. Explicitly configure each mapped property; no global silent replacement of DateTime.

Value converters map one property to one column. Configure value comparers where representation equality differs from default equality. Verify actual change tracking, including equal instants with different offsets or zones. Reject unsupported column length/precision configurations when metadata makes detection possible; database constraints and direct SQL writes remain separate concerns.

## Structured mapping (later)
Evaluate EF Core complex types with explicit persistence DTOs or supported immutable mappings. Preserve separate UTC, local, offset and zone columns; index UTC. Validate materialization and writes. Verify SQL translation with actual provider queries, not in-memory evaluation. Do not promise arbitrary member translation through a value converter.

## Acceptance matrix
SQLite real relational database first; PostgreSQL and SQL Server real instances before claiming support. Test migrations, nullable properties, all four types, min/max representable values, fractional ticks, non-hour offsets, DST overlap and gap, corrupted raw rows, synthetic rule mismatch, culture and host-zone independence, change tracking, transaction behavior and isolated NuGet consumer. Record provider versions and actual schema. Native precision limits must be tested separately from text storage.

## Competitive evidence
Compare against EF Core native mappings and Npgsql Noda Time integration using equivalent semantic fixtures. Record preservation, rejection, query translation, payload size and measured performance separately. No general superiority or uniqueness claims from a small fixture set.

## Delivery gates
1. Portable converters and relational SQLite tests.
2. Real PostgreSQL and SQL Server verification.
3. Model validation and precision guards.
4. Structured queryable mapping feasibility and tests.
5. Comparative evidence, package smoke tests and documentation.
No release before supported-provider claims match evidence. JSON PR remains unmerged; this specification is staged on its existing branch to avoid assuming a stable released dependency.
