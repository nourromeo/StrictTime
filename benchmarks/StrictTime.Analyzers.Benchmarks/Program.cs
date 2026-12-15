using System.Collections.Immutable;
using System.Diagnostics;
using System.Text.Json;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using StrictTime.Analyzers;

var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
    .Split(Path.PathSeparator).Select(p => MetadataReference.CreateFromFile(p)).ToArray();
var results = new List<object>();
foreach (var count in new[] { 100, 1000, 10000 })
{
    var source = "using System; class Sample {\n" + string.Join("\n",
        Enumerable.Range(0, count).Select(i => $"void M{i}() {{ var a = default(DateTime).ToUniversalTime(); var b = DateTime.UtcNow == DateTime.Now; var c = DateTime.Now.ToUniversalTime(); }}")) + "\n}";
    var tree = CSharpSyntaxTree.ParseText(source);
    var compilation = CSharpCompilation.Create("Benchmark", new[] { tree }, references,
        new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
    if (compilation.GetDiagnostics().Any(d => d.Severity == DiagnosticSeverity.Error))
        throw new InvalidOperationException("Invalid benchmark source.");
    async Task<(double Ms, long Bytes)> Measure(DiagnosticAnalyzer analyzer, int expected)
    {
        var before = GC.GetTotalAllocatedBytes(true);
        var timer = Stopwatch.StartNew();
        var diagnostics = await compilation.WithAnalyzers(ImmutableArray.Create(analyzer)).GetAnalyzerDiagnosticsAsync();
        timer.Stop();
        var bytes = GC.GetTotalAllocatedBytes(true) - before;
        if (diagnostics.Length != expected || diagnostics.Any(d => d.Id == "AD0001"))
            throw new InvalidOperationException("Unexpected diagnostic count or analyzer failure.");
        return (timer.Elapsed.TotalMilliseconds, bytes);
    }
    await Measure(new BaselineAnalyzer(), 0);
    await Measure(new TemporalAnalyzer(), count * 2);
    var baseline = new List<(double Ms, long Bytes)>();
    var strict = new List<(double Ms, long Bytes)>();
    for (int i = 0; i < 5; i++)
    {
        if (i % 2 == 0) { baseline.Add(await Measure(new BaselineAnalyzer(), 0)); strict.Add(await Measure(new TemporalAnalyzer(), count * 2)); }
        else { strict.Add(await Measure(new TemporalAnalyzer(), count * 2)); baseline.Add(await Measure(new BaselineAnalyzer(), 0)); }
    }
    results.Add(new { methods = count, expressions = count * 3, diagnostics = count * 2,
        baselineMedianMs = baseline.Select(x => x.Ms).OrderBy(x => x).ElementAt(2),
        strictMedianMs = strict.Select(x => x.Ms).OrderBy(x => x).ElementAt(2),
        baselineMedianAllocatedBytes = baseline.Select(x => x.Bytes).OrderBy(x => x).ElementAt(2),
        strictMedianAllocatedBytes = strict.Select(x => x.Bytes).OrderBy(x => x).ElementAt(2) });
}
var json = JsonSerializer.Serialize(new { runtime = Environment.Version.ToString(), os = Environment.OSVersion.ToString(), processors = Environment.ProcessorCount, results }, new JsonSerializerOptions { WriteIndented = true });
Console.WriteLine(json);
if (args.Length > 0) File.WriteAllText(args[0], json);

sealed class BaselineAnalyzer : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor Rule = new("BASE001", "Baseline", "Baseline", "Benchmark", DiagnosticSeverity.Warning, true);
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterOperationAction(_ => { }, OperationKind.Invocation, OperationKind.BinaryOperator);
    }
}
