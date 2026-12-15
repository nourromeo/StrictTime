# StrictTime.Analyzers — Phase 3

Independent Roslyn C# analyzer assembly. No dependency on StrictTime runtime.
Target netstandard2.0 with Roslyn 4.8 baseline; host compatibility must be tested before publication.

## Candidate rules (not yet implemented)

| Candidate | Scope | Initial policy |
| --- | --- | --- |
| Unspecified to UTC | Direct conversion of a provably unspecified DateTime | Warning |
| SpecifyKind | Relabeling mistaken for conversion | Research; no blanket warning |
| Mixed time semantics | Comparison with provably incompatible kinds | Research |
| DST ambiguity | Local-to-zone conversion without explicit policy | Research |
| Zone loss | Conversion that discards required zone identity | Research |
| Ambient clock | DateTime.Now usage | Opt-in policy candidate, not a default warning |

IDs and severities will be finalized after evidence and overlap review.
Use semantic symbols and operation analysis, not textual matching.
Skip generated code; support concurrent execution and editorconfig severity.
No automatic fix unless intent and semantic preservation can be demonstrated.

## Release gates

Positive and negative tests, false-positive review on real code, performance measurements, compiler-host compatibility, documented diagnostics, package installation test and CI. Analyzer publishing must be separate from the core package; current NuGet policy only permits StrictTime.
