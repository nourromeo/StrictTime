# Precision evaluation

The synthetic labeled corpus in PrecisionCorpusTests contains 24 cases: six expected diagnostics, fourteen safe/non-target expressions, and four unknown-kind expressions intentionally outside the current inference scope. The latter are abstention controls, not proof of semantic correctness.

Acceptance: six true positives, eighteen expected non-reports, no unexpected diagnostics or missed in-scope labels. For the fourteen safe/non-target controls, the target false-positive rate is 0/14. Precision target is 6/6; in-scope recall target is 6/6. These are acceptance targets until CI confirms execution.

False-positive rate = FP / (FP + TN); precision = TP / (TP + FP); recall = TP / (TP + FN). Unknown-kind cases are excluded from semantic accuracy claims. A diagnostic on an intentionally accepted risk can still be correct under the rule contract.

This authored corpus is small and not independent of implementation. It cannot establish production false-positive rates or general temporal-defect recall. Dataflow, variable assignments and interprocedural inference are out of scope. Phase 3.11 will evaluate external projects and manually classify observed diagnostics.
