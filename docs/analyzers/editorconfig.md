# Configure StrictTime.Analyzers

Roslyn supports per-diagnostic severity through .editorconfig. All three initial diagnostics are enabled by default with Warning severity. No custom configuration parser is needed.

Add to the consuming project's .editorconfig:

```ini
[*.cs]
dotnet_diagnostic.ST001.severity = warning
dotnet_diagnostic.ST002.severity = error
dotnet_diagnostic.ST003.severity = none
```

Supported severity values: error, warning, suggestion, silent, none, default. Default restores the descriptor's default severity. Error can fail a build; none disables reporting. Suggestion and silent primarily affect IDE presentation.

Configuration applies to matching source files and follows normal EditorConfig hierarchy. Use narrower sections for intentional exceptions. Avoid disabling rules globally without reviewing their implications.

## Acceptance criteria

In phase 3.7 verify default warning severity, explicit error, suppression with none, and independent configuration of each diagnostic using a real compiler/analyzer configuration. Verify IDE presentation separately during host compatibility testing. Documentation alone does not establish that these tests pass.

Reference: https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/configuration-options
