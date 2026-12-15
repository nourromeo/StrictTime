using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using StrictTime.Analyzers;
using Xunit;

namespace StrictTime.Analyzers.Tests;

public class PrecisionCorpusTests
{
    // Labels describe the documented rule scope, not every possible temporal defect.
    private static readonly (string Code, string? Expected)[] Corpus =
    {
        ("new DateTime(2025, 1, 1, 8, 0, 0).ToUniversalTime()", "ST001"),
        ("new DateTime(2025, 1, 1, 8, 0, 0).ToLocalTime()", "ST002"),
        ("DateTime.SpecifyKind(input, DateTimeKind.Unspecified).ToUniversalTime()", "ST001"),
        ("new DateTime(123L, DateTimeKind.Unspecified).ToLocalTime()", "ST002"),
        ("DateTime.Now <= DateTime.UtcNow", "ST003"),
        ("DateTime.SpecifyKind(input, DateTimeKind.Utc) > DateTime.Now", "ST003"),
        ("DateTime.UtcNow.ToUniversalTime()", null),
        ("DateTime.Now.ToLocalTime()", null),
        ("DateTime.Now.ToUniversalTime()", null),
        ("DateTime.UtcNow.ToLocalTime()", null),
        ("new DateTime(123L, DateTimeKind.Utc).ToLocalTime()", null),
        ("new DateTime(123L, DateTimeKind.Local).ToUniversalTime()", null),
        ("TimeZoneInfo.ConvertTimeToUtc(new DateTime(2025, 1, 1), TimeZoneInfo.Utc)", null),
        ("DateTimeOffset.Now.ToUniversalTime()", null),
        ("DateTimeOffset.Now.ToLocalTime()", null),
        ("DateTime.UtcNow < DateTime.UtcNow", null),
        ("DateTime.Now >= DateTime.Now", null),
        ("DateTime.UtcNow == DateTime.Now.ToUniversalTime()", null),
        ("new DateTime(2025, 1, 1) == new DateTime(2025, 1, 2)", null),
        ("new Other().ToLocalTime()", null),
        ("input.ToUniversalTime()", null),
        ("input.ToLocalTime()", null),
        ("input == DateTime.UtcNow", null),
        ("new DateTime(123L, kind).ToUniversalTime()", null)
    };

    [Fact]
    public async Task Labeled_corpus_has_no_unexpected_diagnostics()
    {
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator).Select(p => MetadataReference.CreateFromFile(p)).ToArray();
        var source = "using System; class Other { public int ToLocalTime() => 0; } class Sample { void M(DateTime input, DateTimeKind kind) {\n" +
            string.Join("\n", Corpus.Select((c, i) => $"var v{i} = {c.Code};")) + "\n} }";
        var tree = CSharpSyntaxTree.ParseText(source);
        var compilation = CSharpCompilation.Create("PrecisionCorpus", new[] { tree }, references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        Assert.Empty(compilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error));
        var diagnostics = await compilation.WithAnalyzers(
            ImmutableArray.Create<DiagnosticAnalyzer>(new TemporalAnalyzer())).GetAnalyzerDiagnosticsAsync();
        Assert.All(diagnostics, d => Assert.Contains(d.Id, new[] { "ST001", "ST002", "ST003" }));
        int tp = 0, fp = 0, tn = 0, fn = 0;
        for (int i = 0; i < Corpus.Length; i++)
        {
            var expected = Corpus[i].Expected;
            var actual = diagnostics.Where(d => d.Location.GetLineSpan().StartLinePosition.Line == i + 1).ToArray();
            if (expected is null && actual.Length == 0) tn++;
            else if (expected is null) fp++;
            else if (actual.Length == 1 && actual[0].Id == expected) tp++;
            else { fn++; if (actual.Length > 0) fp++; }
        }
        Assert.Equal(0, fp);
        Assert.Equal(0, fn);
        Assert.Equal(6, tp);
        Assert.Equal(18, tn);
        Assert.Equal(tp, diagnostics.Length);
    }
}
