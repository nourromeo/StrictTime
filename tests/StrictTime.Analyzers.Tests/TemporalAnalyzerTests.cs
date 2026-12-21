using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using StrictTime.Analyzers;

namespace StrictTime.Analyzers.Tests;

public class TemporalAnalyzerTests
{
    private static readonly MetadataReference[] References =
        ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
        .Split(Path.PathSeparator)
        .Select(p => MetadataReference.CreateFromFile(p))
        .ToArray();

    [Theory]
    [InlineData("new DateTime(2026, 7, 1).ToUniversalTime()", "ST001")]
    [InlineData("default(DateTime).ToUniversalTime()", "ST001")]
    [InlineData("new DateTime().ToUniversalTime()", "ST001")]
    [InlineData("DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified).ToUniversalTime()", "ST001")]
    [InlineData("new DateTime(0L, DateTimeKind.Unspecified).ToUniversalTime()", "ST001")]
    [InlineData("global::System.DateTime.MinValue.ToUniversalTime()", "ST001")]
    [InlineData("DT.SpecifyKind(DT.Now, DateTimeKind.Unspecified).ToLocalTime()", "ST002")]
    [InlineData("new DateTime(2026, 7, 1).ToLocalTime()", "ST002")]
    [InlineData("default(DateTime).ToLocalTime()", "ST002")]
    [InlineData("DateTime.UtcNow.ToLocalTime()", null)]
    [InlineData("DateTime.Now.ToUniversalTime()", null)]
    [InlineData("new DateTime(0L, DateTimeKind.Utc).ToUniversalTime()", null)]
    [InlineData("new DateTime(0L, DateTimeKind.Local).ToLocalTime()", null)]
    [InlineData("unknown.ToUniversalTime()", null)]
    [InlineData("new DateTime(0L, kind).ToUniversalTime()", null)]
    [InlineData("new Fake().ToUniversalTime()", null)]
    [InlineData("DateTime.UtcNow == DateTime.Now", "ST003")]
    [InlineData("DateTime.Now != DateTime.UtcNow", "ST003")]
    [InlineData("DateTime.UtcNow < DateTime.Now", "ST003")]
    [InlineData("DateTime.UtcNow <= DateTime.Now", "ST003")]
    [InlineData("DateTime.UtcNow > DateTime.Now", "ST003")]
    [InlineData("DateTime.UtcNow >= DateTime.Now", "ST003")]
    [InlineData("new DateTime(0L, DateTimeKind.Utc) == new DateTime(0L, DateTimeKind.Local)", "ST003")]
    [InlineData("DateTime.UtcNow == DateTime.UtcNow", null)]
    [InlineData("DateTime.Now == unknown", null)]
    [InlineData("DateTime.UtcNow == default(DateTime)", null)]
    [InlineData("DateTime.UtcNow - DateTime.Now", null)]
    [InlineData("DateTime.MaxValue.ToLocalTime()", "ST002")]
    [InlineData("DateTime.UnixEpoch == DateTime.Today", "ST003")]
    [InlineData("DateTime.UtcNow.AddDays(1) == DateTime.Now.AddHours(2)", "ST003")]
    [InlineData("DateTime.UtcNow.Date == DateTime.Today", "ST003")]
    [InlineData("DateTime.Now.ToUniversalTime() == DateTime.UtcNow", null)]
    [InlineData("DateTime.UtcNow.ToLocalTime() == DateTime.UtcNow", "ST003")]
    [InlineData("default(DateTime).AddTicks(1).ToUniversalTime()", "ST001")]
    [InlineData("unknown.AddDays(1).ToUniversalTime()", null)]
    [InlineData("DateTime.UtcNow.Subtract(TimeSpan.Zero) == DateTime.Now", "ST003")]
    public async Task Expression_reports_expected_diagnostic(string expression, string? expected)
    {
        var diagnostics = await Analyze(expression);
        if (expected is null) Assert.Empty(diagnostics);
        else
        {
            var diagnostic = Assert.Single(diagnostics);
            Assert.Equal(expected, diagnostic.Id);
            Assert.Equal(DiagnosticSeverity.Warning, diagnostic.Severity);
            Assert.Equal(expression, diagnostic.Location.SourceTree!.GetText().ToString(diagnostic.Location.SourceSpan));
        }
    }

    [Fact]
    public async Task Generated_code_is_ignored() =>
        Assert.Empty(await Analyze("default(DateTime).ToUniversalTime()", generated: true));

    [Fact]
    public async Task Invalid_code_does_not_crash_analyzer() =>
        Assert.Empty(await Analyze("missing.ToUniversalTime()", allowErrors: true));

    [Theory]
    [InlineData(ReportDiagnostic.Error, DiagnosticSeverity.Error)]
    [InlineData(ReportDiagnostic.Warn, DiagnosticSeverity.Warning)]
    public async Task Compiler_severity_is_respected(ReportDiagnostic setting, DiagnosticSeverity expected)
    {
        var diagnostics = await Analyze("default(DateTime).ToUniversalTime()", setting: setting);
        Assert.Equal(expected, Assert.Single(diagnostics).Severity);
    }

    [Fact]
    public async Task Suppressed_rule_does_not_report() =>
        Assert.Empty(await Analyze("default(DateTime).ToUniversalTime()", setting: ReportDiagnostic.Suppress));

    [Fact]
    public async Task Suppression_does_not_disable_other_rules() =>
        Assert.Equal("ST002", Assert.Single(await Analyze("default(DateTime).ToLocalTime()", setting: ReportDiagnostic.Suppress)).Id);

    [Theory]
    [InlineData("var local = DateTime.Now; var result = local == DateTime.UtcNow;", "ST003")]
    [InlineData("var local = default(DateTime); var result = local.ToUniversalTime();", "ST001")]
    [InlineData("var local = DateTime.Now; local = DateTime.UtcNow; var result = local == DateTime.UtcNow;", null)]
    [InlineData("DateTime local; if (flag) local = DateTime.Now; else local = DateTime.Today; var result = local == DateTime.UtcNow;", "ST003")]
    [InlineData("DateTime local; if (flag) local = DateTime.Now; else local = DateTime.UtcNow; var result = local == DateTime.UtcNow;", null)]
    [InlineData("var local = DateTime.Now; while (flag) { local = DateTime.UtcNow; flag = false; } var result = local == DateTime.UtcNow;", null)]
    [InlineData("var local = DateTime.Now; while (flag) { local = DateTime.Today; flag = false; } var result = local == DateTime.UtcNow;", "ST003")]
    [InlineData("var local = DateTime.Now; Mutate(ref local); var result = local == DateTime.UtcNow;", null)]
    public async Task Control_flow_reports_only_proven_diagnostics(string body, string? expected)
    {
        var source = "using System; class C { static void Mutate(ref DateTime value) { value = DateTime.UtcNow; } void M(bool flag) { " + body + " } }";
        var compilation = CSharpCompilation.Create("Flow", new[] { CSharpSyntaxTree.ParseText(source) },
            References, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        Assert.Empty(compilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error));
        var diagnostics = await compilation.WithAnalyzers(ImmutableArray.Create<DiagnosticAnalyzer>(new TemporalAnalyzer()))
            .GetAnalyzerDiagnosticsAsync();
        if (expected is null) Assert.Empty(diagnostics);
        else Assert.Equal(expected, Assert.Single(diagnostics).Id);
    }

    [Theory]
    [InlineData("static DateTime Value() => DateTime.Now;", "var r = Value() == DateTime.UtcNow;", "ST003")]
    [InlineData("static DateTime Value() => default;", "var r = Value().ToUniversalTime();", "ST001")]
    [InlineData("static DateTime Value() { return DateTime.Now; }", "var v = Value(); var r = v == DateTime.UtcNow;", "ST003")]
    [InlineData("static DateTime Value() => DateTime.UtcNow;", "var r = Value() == DateTime.UtcNow;", null)]
    [InlineData("static DateTime Value() => Value();", "var r = Value() == DateTime.UtcNow;", null)]
    [InlineData("DateTime Value() => DateTime.Now;", "var r = Value() == DateTime.UtcNow;", null)]
    [InlineData("static DateTime Value(DateTime d) => d;", "var r = Value(DateTime.Now) == DateTime.UtcNow;", null)]
    public async Task Source_method_summaries_are_bounded(string method, string body, string? expected)
    {
        var source = "using System; class C { " + method + " void M() { " + body + " } }";
        var compilation = CSharpCompilation.Create("Summary", new[] { CSharpSyntaxTree.ParseText(source) },
            References, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        Assert.Empty(compilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error));
        var diagnostics = await compilation.WithAnalyzers(ImmutableArray.Create<DiagnosticAnalyzer>(new TemporalAnalyzer()))
            .GetAnalyzerDiagnosticsAsync();
        if (expected is null) Assert.Empty(diagnostics);
        else Assert.Equal(expected, Assert.Single(diagnostics).Id);
    }

    private static async Task<ImmutableArray<Diagnostic>> Analyze(string expression,
        bool generated = false, bool allowErrors = false, ReportDiagnostic setting = ReportDiagnostic.Default)
    {
        var source = (generated ? "// <auto-generated/>\n" : "") +
            "using System; using DT = System.DateTime; class Fake { public int ToUniversalTime() => 0; } " +
            "class C { void M(DateTime unknown, DateTimeKind kind) { var result = " + expression + "; } }";
        var tree = CSharpSyntaxTree.ParseText(source, path: generated ? "Sample.g.cs" : "Sample.cs");
        var options = new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)
            .WithSpecificDiagnosticOptions(ImmutableDictionary<string, ReportDiagnostic>.Empty.Add("ST001", setting));
        var compilation = CSharpCompilation.Create("Sample", new[] { tree }, References, options);
        if (!allowErrors) Assert.Empty(compilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error));
        return await compilation.WithAnalyzers(ImmutableArray.Create<DiagnosticAnalyzer>(new TemporalAnalyzer()))
            .GetAnalyzerDiagnosticsAsync();
    }
}
