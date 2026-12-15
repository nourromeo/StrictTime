# Analyzer performance

Run the Release benchmark with dotnet run --project benchmarks/StrictTime.Analyzers.Benchmarks --configuration Release.

Synthetic workloads contain 100, 1,000 and 10,000 methods, each with three temporal expressions and two expected diagnostics. Each workload warms both analyzers and measures five alternating runs, reporting medians for elapsed analysis time and process-wide allocated bytes. The baseline registers empty operation callbacks; it is not a full build without analyzers. Compilation and reference setup are outside timed sections. Allocated bytes are not peak resident memory.

The workflow uploads JSON results. Diagnostic counts are correctness gates. No timing threshold is enforced until measurements establish a baseline; shared runner variability and warmed compilation reuse limit interpretation. Full build overhead and IDE responsiveness require separate validation. Review scaling and absolute measurements before closing this phase.
