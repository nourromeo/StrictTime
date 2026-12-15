# Phase 5 — Advanced Temporal Safety Engine

Status: planned; no competitive superiority or enterprise adoption established.

## Acceptance corpus

Each case must be executable in a Roslyn test harness with pinned compiler and competitor versions. Record expected diagnostic location, actual diagnostics, configuration, and abstentions. Separate default settings from enabled-all policies.

| ID | Case | Expected |
|---|---|---|
| T01 | DateTime.Now == DateTime.UtcNow | ST003 |
| T02 | Local and UTC assigned to locals, then compared | ST003 |
| T03 | Local returned from a method, compared with UTC | ST003 |
| T04 | default(DateTime).ToUniversalTime() | ST001 |
| T05 | Unspecified assigned to local then converted | ST001 |
| T06 | SpecifyKind relabeling with proven semantic mismatch | Future policy |
| T07 | UTC minus Local | Future rule |
| T08 | Wall-clock elapsed measurement | Optional policy |
| T09 | Offset discarded at a proven instant boundary | Future rule |
| T10 | Proven DST ambiguity | Future rule |
| T11 | UTC compared with UTC | No diagnostic |
| T12 | Explicit valid zone conversion | No diagnostic |
| T13 | Unknown parameter compared with UTC | Abstain |
| T14 | Declared temporal contract violation | Future rule |
| T15 | Proven storage precision loss | Future rule |
| T16 | Local overwritten with UTC before comparison | No diagnostic |
| T17 | Branches assign different kinds before join | Abstain |
| T18 | Both branches assign Local before UTC comparison | ST003 |
| T19 | Loop may change kind | Abstain unless proven |
| T20 | Ref/out or captured local mutation | Abstain unless proven |

## Engine constraints

Use Roslyn IOperation and ControlFlowGraph, bounded fixed-point analysis, conservative joins, cancellation and no duplicate diagnostics. Preserve existing rule IDs and default severity. Unknown values must not be reported as proven defects. Start with intraprocedural locals; interprocedural summaries, provenance, contracts and boundary policies follow only after validation.

## Release gates

Run existing tests and new positive/negative/abstention fixtures. Compare pinned competitors on identical sources; publish actual findings and limitations. Measure build overhead on reference repositories with repeated runs. Proposed targets: 95% precision on labeled findings and 5% median build overhead; neither is an established result. No production or demand claims without independent evidence.
