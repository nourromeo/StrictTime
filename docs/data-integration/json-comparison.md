# JSON comparison evidence

Baseline: commit b7ffa2079f2248eee2f784221f0cd969d5ed06e7, [CI run](https://github.com/nourromeo/StrictTime/actions/runs/49533467964). All three JSON jobs passed. macOS logs report 41 contract assertions and successful NuGet-only consumer.

| Fixture | StrictTime | Noda Time native JSON |
|---|---|---|
| Earlier/later overlap | Preserved | Preserved |
| Wrong zone offset | Rejected | Rejected |
| Inconsistent separately stored UTC instant | Rejected | Not applicable |

The baseline resolved TZDB 2020a. The comparison now explicitly references NodaTime 3.3.7; updated results remain pending. The serialization adapter remains 1.3.0. Run the comparison project to reproduce and inspect the actual TZDB version.

StrictTime's versioned object stores redundant UTC evidence for consistency checking. Noda Time's compact native string derives the instant from local time and offset. Redundancy enables a particular integrity check but increases payload size and cannot detect coordinated changes to all fields. This is a wire-contract distinction, not proof of superior general temporal safety. The comparison covers selected Stockholm fixtures only; OS zone rules and TZDB may differ. No performance, uniqueness, or defect-reduction claim is supported.
