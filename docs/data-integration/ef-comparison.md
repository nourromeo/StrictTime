# Persistence comparison protocol

Status: experimental; no performance or superiority claims yet.

Compare canonical StrictTime text, structured StrictTime columns, and provider-native UTC mappings. Native UTC mappings are a narrower baseline, not a substitute for zoned identity or offset preservation. PostgreSQL timestamp precision is microseconds; SQL Server datetime2(7) supports 100 ns units. Verify these properties empirically rather than assuming provider behavior. Noda Time/Npgsql integration is a separate comparison target; pin versions before testing.

Use identical UTC fixtures (including sub-microsecond ticks), row counts, range selectivity, fresh databases, warm-up, repeated measurements and provider versions. Report median insert and query elapsed times, row counts, precision mismatches, SQL and index configuration. Do not compare unequal payloads as equivalent semantics. Separate client conversion cost from database round trips. No timing pass/fail thresholds on shared CI runners.

Initial benchmark: SQLite, 1000 rows, five measured iterations after warm-up, indexed UTC range query, native DateTime versus StrictTime tick conversion. This is a narrow UTC-only baseline, not a benchmark of full zoned storage. Subsequent work: PostgreSQL and SQL Server, text versus structured representations, Noda Time, query plans, allocations, and database size.

## Recorded evidence — 2026-12-15

Source: [run 49549061455](https://github.com/nourromeo/StrictTime/actions/runs/49549061455), commit `7afd2baa4d735b5dadd0516e0fd5d46aaa24dfb5`. EF Core 10.0.0; PostgreSQL 17 and SQL Server 2022 container tags; Noda Time 3.3.7 and Npgsql Noda Time adapter 10.0.0. Container tags are not immutable digests.

### Precision
20 consecutive UTC values separated by one .NET tick (100 ns). PostgreSQL native DateTime and native Noda Time Instant each changed 18/20 values; StrictTime bigint changed 0/20. SQLite and SQL Server native DateTime and StrictTime each changed 0/20 on the tested fixtures. Native Noda Time range predicate translated to SQL and returned the expected ten rows. The difference is the database representation, not the internal precision of Noda Time.

### Performance (median milliseconds, five measured iterations, 1000 inserts / 500 returned rows)

| Provider | Native insert/query | StrictTime ticks | StrictTime text | Noda Unix ticks |
|---|---:|---:|---:|---:|
| SQLite | 101.010 / 1.736 | 124.784 / 1.757 | 111.200 / 3.287 | 166.576 / 1.265 |
| PostgreSQL | 80.563 / 2.190 | 63.647 / 2.046 | 69.734 / 3.033 | 69.714 / 2.113 |
| SQL Server | 30.835 / 3.593 | 32.327 / 2.982 | 33.686 / 4.044 | 32.207 / 3.053 |

PostgreSQL timing fixtures are aligned to microseconds to compare equivalent representable values. Noda performance uses a custom Unix tick converter, not the native plugin. No native Noda timing claim is made. Shared CI timings vary between runs; no statistical superiority claim.

### Storage and plans
Source: [run 49548474660](https://github.com/nourromeo/StrictTime/actions/runs/49548474660), commit `452b669ce93e86a40b938316ce54c32e3c740a54`.

| Provider | Native bytes | StrictTime ticks | StrictTime text | Noda Unix ticks |
|---|---:|---:|---:|---:|
| SQLite | 118784 | 73728 | 126976 | 73728 |
| PostgreSQL | 155648 | 155648 | 212992 | 155648 |
| SQL Server | 147456 | 147456 | 278528 | 147456 |

SQLite measures whole database pages including empty tables; PostgreSQL total relation size and SQL Server reserved pages include indexes but use different accounting. Compare only within each provider. All four mappings used indexes for the separate ordered top-ten plan probe (SQLite covering index, PostgreSQL and SQL Server index scan). This does not establish index use for the timed 500-row range query or performance at scale.

### Scope and remaining work
UTC-only benchmark; no equivalent full zoned persistence benchmark, allocation analysis, native Noda timing, or production workload validation. At recording time macOS and general CI/JSON checks for the latest evidence commit had not completed. Release requires independent package consumption, review of model validation and mapping edge cases, and successful final CI. No publication or merge is implied.
