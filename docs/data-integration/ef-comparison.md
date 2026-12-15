# Persistence comparison protocol

Status: experimental; no performance or superiority claims yet.

Compare canonical StrictTime text, structured StrictTime columns, and provider-native UTC mappings. Native UTC mappings are a narrower baseline, not a substitute for zoned identity or offset preservation. PostgreSQL timestamp precision is microseconds; SQL Server datetime2(7) supports 100 ns units. Verify these properties empirically rather than assuming provider behavior. Noda Time/Npgsql integration is a separate comparison target; pin versions before testing.

Use identical UTC fixtures (including sub-microsecond ticks), row counts, range selectivity, fresh databases, warm-up, repeated measurements and provider versions. Report median insert and query elapsed times, row counts, precision mismatches, SQL and index configuration. Do not compare unequal payloads as equivalent semantics. Separate client conversion cost from database round trips. No timing pass/fail thresholds on shared CI runners.

Initial benchmark: SQLite, 1000 rows, five measured iterations after warm-up, indexed UTC range query, native DateTime versus StrictTime tick conversion. This is a narrow UTC-only baseline, not a benchmark of full zoned storage. Subsequent work: PostgreSQL and SQL Server, text versus structured representations, Noda Time, query plans, allocations, and database size.
