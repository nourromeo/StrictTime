# Final comparison

## Purpose

This document completes step 30 of the graduation-project plan by comparing the six recorded standard .NET scenarios with the six matching StrictTime scenarios.

The table is based on the generated experiment outputs, not on expected behavior alone:

- [Standard .NET output](../experiments/standard/standard-dotnet-output.txt)
- [StrictTime output](../experiments/strict-time/strict-time-output.txt)
- [StrictTime unit-test summary](../experiments/strict-time/strict-time-test-output.txt)

## Evaluation rule

StrictTime is judged safer when it does at least one of the following without rejecting a fully specified valid input:

1. rejects a value whose meaning is not sufficiently clear;
2. requires the caller to supply missing time information explicitly;
3. prevents values with different meanings from being mixed directly;
4. rejects an invalid or ambiguous local time instead of silently choosing a result.

Returning the same correct result as standard .NET is recorded as equal correctness, not automatically as an improvement.

## Comparison table

| Scenario | Problem tested | Standard .NET result | StrictTime result | Detection point | What StrictTime prevented or clarified | Judgment |
| --- | --- | --- | --- | --- | --- | --- |
| **01: Unspecified to UTC** | A clock value has no declared time zone but is converted to UTC. | The value was accepted. The machine-local zone was assumed silently and the result became 10:00 UTC on the experiment machine. | The value was rejected with `TimeKindException`. | .NET did not report the missing meaning. StrictTime detected it at the `UtcDateTime` creation boundary. | It prevented a machine-dependent local-zone assumption from being treated as explicit UTC conversion. | **StrictTime was safer** because unclear input was rejected instead of interpreted from machine settings. |
| **02: Local compared with UTC** | Two equal clock readings represent different time bases but are compared directly. | The comparison was accepted and returned `True` because the clock ticks were compared without normalization. | A machine-local `DateTime` was rejected, and the local clock had to be assigned a zone and converted before comparison. The normalized values were not equal. | .NET gave no warning. StrictTime detected the mismatch when the local value entered the typed API. | It prevented a direct comparison between a UTC instant and an unnormalized local clock value. | **StrictTime was safer** because it required a common time basis before the comparison. |
| **03: Explicit time-zone conversion** | A valid Stockholm local time is converted to UTC with the source zone supplied. | The conversion was accepted and returned 10:00 UTC. | The conversion was accepted and returned 10:00 UTC. | Both approaches received the zone before conversion. StrictTime expresses the requirement through `InZone`. | It made the zone requirement part of the conversion path, but it did not correct an error in this already-safe .NET operation. | **Equal numerical correctness.** StrictTime made the intent clearer, but the recorded .NET operation was also safe. |
| **04: Offset to UTC** | A value with offset `+02:00` is converted to UTC. | The conversion was accepted and returned 10:00 UTC. | The conversion was accepted and returned 10:00 UTC. | The offset was present before conversion in both approaches. | It kept offset-based values in a dedicated type and did not claim that an offset identifies a named zone. | **Equal numerical correctness.** StrictTime improved type clarity, but standard `DateTimeOffset` already represented the instant correctly. |
| **05: Nonexistent DST time** | The local clock shows 02:30 during the spring transition, although that time does not exist in Stockholm. | The `DateTime` could be constructed. `IsInvalidTime` detected the problem, and conversion threw `ArgumentException`. | The local clock value could be created, but binding it to Stockholm was rejected with `InvalidLocalTimeException`. | Both detected the problem when the local clock was evaluated against the zone, not when the zone-free clock value was created. | It exposed the failure as a specific domain exception inside the normal zone-binding operation. | **Both rejected the conversion.** StrictTime gave a clearer domain-specific failure, but it did not detect the problem earlier. |
| **06: Ambiguous DST time** | The local clock shows 02:30 twice during the autumn transition and therefore maps to two possible offsets. | Ambiguity was detectable, but conversion still completed and silently selected standard time, producing 01:30 UTC. | Zone binding was rejected with `AmbiguousLocalTimeException`; no offset was selected. | .NET exposed the ambiguity only when explicitly checked but still allowed conversion. StrictTime stopped the operation during zone binding. | It prevented silent selection of one of two possible instants. | **StrictTime was safer** because the unresolved ambiguity could not pass as one definite instant. |

## Test verification

The repeatable StrictTime test run recorded:

| Result | Count |
| --- | ---: |
| Total | 6 |
| Succeeded | 6 |
| Failed | 0 |
| Not run | 0 |

The unit tests confirm that the six StrictTime behaviors used in the comparison are reproducible. They do not by themselves prove that StrictTime is universally safer in every date-and-time use case; the judgment is limited to the six defined scenarios.
