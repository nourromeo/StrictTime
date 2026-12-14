# StrictTime.Analyzers

Roslyn warnings for selected unsafe System.DateTime operations. No StrictTime core dependency.

Install after publication: `dotnet add package StrictTime.Analyzers --version 0.2.0`.

| Rule | Warning |
| --- | --- |
| ST001 | Unspecified DateTime converted to UTC |
| ST002 | Unspecified DateTime converted to local time |
| ST003 | Direct comparison of known UTC and local DateTime values |

Examples: `default(DateTime).ToUniversalTime()`, `default(DateTime).ToLocalTime()`, `DateTime.UtcNow == DateTime.Now`.

Configure severity in .editorconfig with `dotnet_diagnostic.ST001.severity = warning` (likewise ST002 and ST003). No automatic fixes: select the intended zone and semantics explicitly.

The initial rules recognize direct expressions, not general dataflow or all temporal errors. CLI compatibility verified on Windows and Linux with SDK 8, 9 and 10; macOS pending. IDE compatibility not independently verified. MIT license.
