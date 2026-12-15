# Verified competitive baseline

2026-12-15. Run https://github.com/nourromeo/StrictTime/actions/runs/49658498256 — all three jobs succeeded. Reviewed job logs 152950374156, 152950374842, 152950374850.

| Fixture | StrictTime 0.2.0 | SonarAnalyzer.CSharp 10.38.0.16364 | Meziantou.Analyzer 3.0.344 |
|---|---|---|---|
| Direct mixed comparison | ST003 | none | none |
| Indirect mixed comparison | none | none | none |
| Direct unspecified conversion | ST001 | none | none |
| Indirect unspecified conversion | none | none | none |
| AcrossMethods | none | none | none |
| Safe UTC comparison | none | none | none |
| Unknown parameter | none | none | none |
| Calendar constructor | none | S6562 | none |
| Local source method | none | none | none |

Sonar also emitted S3903; Meziantou emitted MA0047 and MA0048 (non-temporal style diagnostics). StrictTime detected 2/5 targeted hazards; competitors 0/5 under tested default settings. This is a narrow synthetic baseline, not a general superiority or precision claim. Enabled-all policies, full source audit, independent demand validation and larger representative corpus remain outstanding. Calendar constructor warning is not automatically a false positive without intent evidence.
