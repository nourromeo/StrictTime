# Changelog

## 0.1.0 — Unreleased

- Four explicit temporal types: UTC, local, offset and zoned.
- Explicit earlier/later DST ambiguity resolution; rejection remains the default.
- Elapsed duration arithmetic and instant comparisons.
- Local calendar arithmetic with explicit DST policy for zoned targets.
- Injectable TimeProvider for deterministic clock access.
- Expanded regression coverage: 57 StrictTime cases and 6 historical .NET comparison cases.
- Cross-platform CI on Windows, Ubuntu and macOS.
- Generated test reports separated from archived thesis evidence.
- NuGet package metadata and MIT license.

This is an early release; API stability and real-world defect reduction have not been established.
