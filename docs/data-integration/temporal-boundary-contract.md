# Phase 4 — Temporal Boundary Safety

Status: proposed contract; no implementation or uniqueness claim. Core public UTC type is UtcDateTime (not UtcInstant), as documented on main. Keep JSON and EF Core integrations independently packaged; no new core dependencies without review.

## Research and differentiation

Compare against NodaTime.Serialization.SystemTextJson, Npgsql NodaTime mappings, System.Text.Json and EF Core value converters. Existing libraries already provide strict parsing and reject some lossy mappings. Our hypothesis is that a shared, testable boundary contract spanning serialization, persistence and future diagnostics offers additional value. Record versions, reproducible inputs, actual outputs and limitations before claiming differentiation.

Primary references:
- https://nodatime.org/userguide/serialization
- https://www.npgsql.org/efcore/mapping/nodatime.html
- https://www.npgsql.org/doc/types/datetime.html
- https://learn.microsoft.com/en-us/ef/core/modeling/value-conversions
- https://learn.microsoft.com/en-us/dotnet/standard/datetime/system-text-json-support

## Normative requirements

| ID | Contract | Acceptance |
|---|---|---|
| TB001 | Explicit semantics | Reject missing required fields, wrong JSON token types, duplicate semantic fields and incompatible offsets. |
| TB002 | Lossless round trip | Preserve all required semantic components and supported tick precision. |
| TB003 | Zone integrity | Preserve zone identifier; reject unknown zones; never silently substitute local zone. |
| TB004 | Offset consistency | Validate local time, offset and instant against explicitly selected zone rules. |
| TB005 | Precision safety | Reject unsupported precision or require explicit documented lossy policy; no silent truncation. |
| TB006 | Environment independence | Invariant parsing; explicit zone resolution; no ambient local zone. |
| TB007 | Rule drift detection | Reject stored tuples inconsistent with current selected rules; distinguish inconsistency from proven rule-version change. |

## Proposed wire contract (v1, pending API review)

UtcDateTime: ISO 8601 UTC string with Z and seven fractional digits.
LocalDateTime: ISO 8601 local string with seven fractional digits and no offset.
OffsetDateTime: ISO 8601 string with explicit numeric offset and seven fractional digits.
ZonedDateTime: object with schemaVersion, localDateTime, zoneId, offset, utcInstant. Validate redundant components on read. Preserve the selected occurrence in overlaps. Reject gaps. Unknown schema versions reject. Canonical output; input grammar and exception mapping must be documented before release. Zone IDs are resolved explicitly; do not silently canonicalize aliases. Verify public constructors and representable ranges before freezing this format.

TimeZoneInfo does not expose a portable authoritative TZDB version. A tuple mismatch alone cannot distinguish corruption from rule drift. Test with injected deterministic zone rules; optional provenance is a later design decision. Do not promise detection of every rule change.

## Acceptance matrix

- All four types: min/max representable values, fractional ticks, nullability, malformed tokens, overflow, culture changes, serialization round trips.
- UTC: reject nonzero offsets and missing Z under canonical contract.
- Local: reject Z and numeric offsets.
- Offset: preserve positive, negative and zero offsets; reject out-of-range values.
- Zoned: Stockholm 2026-03-29 02:30 gap rejects; 2026-10-25 02:30 overlap accepts both valid offsets separately and preserves distinct instants; July 1 14:00 +01:00 rejects, +02:00 accepts; missing/unknown zone rejects; inconsistent UTC rejects.
- Drift: serialize with synthetic zone rules A, read with rules B that change offset at the stored instant; reject; unchanged tuple remains valid and is not evidence that rules are identical.
- EF Core: begin with explicit lossless text mapping as baseline; verify actual provider round trips and precision. Native mappings are optional and must prove semantic preservation. Document query/index limitations of text mapping, collation, migrations and change tracking. Never claim chronological ordering for arbitrary offset strings.
- Test Windows, Linux, macOS with equivalent rules; record environment and SDK. Test SQLite and at least one real server provider before general database claims.
- Compare competitors using identical fixtures, pinned versions and documented configurations. Report overlap, gaps and tradeoffs; no invented performance or defect-reduction claims.

## Delivery sequence

4.1 competitor evidence; 4.2 contract/API review; 4.3 JSON implementation and tests; 4.4 JSON compatibility and comparison; 4.5 EF Core implementation; 4.6 provider tests; 4.7 performance and compatibility; 4.8 independent consumer validation; 4.9 docs and review; 4.10 independent package release after authorization.

Future: map boundary violations to analyzer diagnostics only after semantic contracts stabilize. No automatic fixes that guess temporal intent.
