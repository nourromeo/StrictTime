# Temporal competitor rule inventory

Reviewed 2026-12-15. Scope: documented relevant rules of selected competitors, not every analyzer on the market. Catalog review, not executable comparison.

## Sonar
S6354 testable clock; S6561 elapsed timing; S6562 explicit Kind; S6563 UTC recording; S6566 prefer DateTimeOffset; S6575 timezone lookup; S6580 parsing culture; S6585 formatting; S6588 UnixEpoch; temporal primary-key guidance. Sources: https://community.sonarsource.com/t/date-and-time-rules-for-net/95501 and https://sonar-dotnet.github.sellara.dev/index.html (unofficial catalog mirror; verify pinned package). S6354 C# applicability and primary-key rule ID require verification. Historical maintainer statement about S6562 lifetime tracking: https://community.sonarsource.com/t/false-positive-s6562-provide-the-datetimekind-when-creating-a-date-without-time/98439 — not proof of current behavior.

## Meziantou
MA0011 format provider; MA0113/MA0114 UnixEpoch; MA0132/MA0133 implicit DateTimeOffset conversion; MA0166/MA0167 TimeProvider forwarding/overloads; MA0178 TimeSpan.Zero; MA0188 clock abstraction. Source: https://github.com/meziantou/Meziantou.Analyzer. Avoid duplicating style rules; compare conversion rules experimentally.

## Microsoft and other layers
https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/quality-rules/ — general analyzers and culture rules; banned-symbol policies can prohibit clock APIs but do not establish value semantics. Noda Time and Npgsql are type/runtime/storage comparisons, not equivalent analyzer suites. See competitive-research.md.

## Decisions
Prioritize conservative provenance and mixed-kind consumption diagnostics, then contracts and boundary analysis. Do not claim exclusive features or absence of competitor detection based on catalog descriptions. Test default and enabled rules separately with pinned versions. Inventory is a scoped initial baseline; full source audit, current C# rule applicability, executable comparison and customer validation remain open.
