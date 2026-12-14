# Compatibility validation

The analyzer targets netstandard2.0 and references Roslyn 4.8.0. The compatibility workflow selects SDK 8.0, 9.0 and 10.0 explicitly outside the repository global.json, builds the analyzer and loads its DLL into an independent consumer targeting the corresponding framework. Each SDK is tested on Windows, Linux and macOS.

Acceptance: consumer builds successfully, all three diagnostic IDs appear as warnings, and no known analyzer loading or execution failure appears. No StrictTime core reference is used.

This matrix verifies CLI compiler hosts only, not Visual Studio, Rider, VS Code or NuGet package installation. SDK 9 is a historical compatibility check, not a promise of ongoing platform support. Package loading and IDE validation remain release follow-ups. Results must be verified before claiming compatibility.
