# Competitive research — 2026-12-15

## Evidence
- Microsoft DateTime Compare ignores Kind: https://learn.microsoft.com/en-us/dotnet/api/system.datetime.compare
- Microsoft TimeProvider supplies elapsed-time timestamps: https://learn.microsoft.com/en-us/dotnet/standard/datetime/timeprovider-overview
- Noda Time uses distinct temporal types: https://nodatime.org/3.2.x/userguide/rationale
- Npgsql 6 introduced explicit UTC/non-UTC storage semantics and rejected lossy representations: https://www.npgsql.org/doc/release-notes/6.0.html
- Meziantou analyzer catalog: https://github.com/meziantou/Meziantou.Analyzer (review temporal conversion and clock rules MA0132, MA0133, MA0166, MA0167, MA0188).
- Sonar rule catalog URL redirected to general product page; exact current temporal coverage remains unverified.

## Product hypothesis
Complement existing analyzers with conservative DateTime provenance tracking, mixed-kind consumption diagnostics, explicit contracts and storage-boundary analysis. Noda Time and Npgsql already provide important safety guarantees; do not claim exclusivity. Existing enterprise migration requirements demonstrate a technical problem, not demand for StrictTime itself.

## Validation gates
Run identical labeled fixtures with pinned analyzer versions, record diagnostics by location and rule, distinguish policy warnings from defect findings, and report precision/recall and abstention separately. Noda Time is a runtime/type-system comparison, not a drop-in static analyzer. Compare default and explicitly enabled configurations separately. Validate demand through independent developer interviews and pilot adoption. No comparative execution or customer interviews completed in this research step.
