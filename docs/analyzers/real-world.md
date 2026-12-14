# Real-world validation

Initial external candidates: Newtonsoft.Json 13.0.3 and Dapper 2.1.35. These are independently developed libraries, selected for serialization and data access relevance. The workflow records the resolved revision, compiler output and SARIF diagnostics, injecting the analyzer through a temporary MSBuild targets file without editing upstream source.

Build compatibility and analyzer execution must be verified before interpreting results. Review each unique ST001–ST003 location against its source and classify as justified, false positive or uncertain. Zero findings are not evidence of zero temporal defects: current rules intentionally abstain from unknown kinds and do not implement dataflow. No recall or production defect reduction claim is supported by this scan. If the external build fails, fix the harness or document the limitation rather than count it as a successful scan.

The initial sample is small and not representative of the .NET ecosystem. A successful scan is not an endorsement by upstream maintainers.
