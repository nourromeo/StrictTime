# Code fix safety policy

Phase 3.5 decision: no automatic code fixes for ST001–ST003 in the initial release. Diagnostics remain useful independently.

## ST001
Determine the source time zone. If the value represents wall-clock time, resolve invalid and ambiguous times before converting to UTC. Do not assume UTC or the machine zone, and do not use SpecifyKind as a conversion.

## ST002
Determine whether the input represents UTC, a local wall-clock value, or another zone. Convert using the explicitly established semantics. Do not automatically relabel the input.

## ST003
Determine whether the comparison concerns instants or wall-clock fields. For instant comparisons, normalize both operands using their established source semantics. Intentional wall-clock comparisons may suppress the diagnostic. Do not automatically insert ToUniversalTime calls.

## Future acceptance criteria
A code fix must have a documented semantic precondition, preserve intended behavior, compile after application, and have positive, negative and fix-all tests where applicable. If intent is unknown, provide documentation rather than an executable fix.

No CodeFixProvider or additional Workspaces dependency is required for the initial three diagnostics. Revisit this decision when a demonstrably safe transformation is identified.
