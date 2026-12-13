using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using Xunit;

[assembly: AssemblyFixture(
    typeof(StandardDotNet.Tests.StandardTestRunSummaryFixture))]

namespace StandardDotNet.Tests;

public sealed class StandardTestRunSummaryFixture : IDisposable
{
    private const int ExpectedTestCount = 6;

    private readonly ConcurrentDictionary<string, bool> _results =
        new(StringComparer.Ordinal);

    private readonly Stopwatch _stopwatch = Stopwatch.StartNew();

    public void RecordPassed(string testId)
    {
        _results[testId] = true;
    }

    public void RecordFailed(string testId)
    {
        _results[testId] = false;
    }

    public void Dispose()
    {
        _stopwatch.Stop();

        int succeeded = _results.Count(result => result.Value);
        int failed = _results.Count(result => !result.Value);
        int notRun = Math.Max(
            0,
            ExpectedTestCount - succeeded - failed);

        string overallResult = failed > 0
            ? "Failed!"
            : notRun > 0
                ? "Incomplete"
                : "Passed!";

        StringBuilder report = new();

        report.AppendLine("Standard .NET test run summary");
        report.AppendLine(new string('=', 48));
        report.AppendLine(
            $"Generated (UTC): {DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture)}");
        report.AppendLine(
            $"Duration: {_stopwatch.Elapsed.TotalSeconds.ToString("F3", CultureInfo.InvariantCulture)} seconds");
        report.AppendLine(
            $"OS: {System.Runtime.InteropServices.RuntimeInformation.OSDescription}");
        report.AppendLine(
            $".NET runtime: {System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription}");
        report.AppendLine(
            $"Local time zone: {TimeZoneInfo.Local.Id}");
        report.AppendLine();

        for (int number = 1; number <= ExpectedTestCount; number++)
        {
            string testId = $"NET-{number:00}";
            string status = _results.TryGetValue(
                testId,
                out bool passed)
                    ? passed ? "Passed" : "Failed"
                    : "Not run";

            report.AppendLine($"{testId}: {status}");
        }

        report.AppendLine();
        report.AppendLine($"Test run summary: {overallResult}");
        report.AppendLine($"  total: {ExpectedTestCount}");
        report.AppendLine($"  failed: {failed}");
        report.AppendLine($"  succeeded: {succeeded}");
        report.AppendLine($"  not run: {notRun}");

        string outputPath = GetOutputPath();
        Directory.CreateDirectory(
            Path.GetDirectoryName(outputPath)!);
        File.WriteAllText(
            outputPath,
            report.ToString(),
            new UTF8Encoding(
                encoderShouldEmitUTF8Identifier: false));
    }

    private static string GetOutputPath()
    {
        DirectoryInfo? repositoryRoot =
            FindRepositoryRoot(
                new DirectoryInfo(AppContext.BaseDirectory))
            ?? FindRepositoryRoot(
                new DirectoryInfo(Environment.CurrentDirectory));

        if (repositoryRoot is null)
        {
            throw new DirectoryNotFoundException(
                "Could not locate StrictTime.sln and therefore could not write the standard .NET test summary.");
        }

        return Path.Combine(
            repositoryRoot.FullName,
            "artifacts",
            "test-results",
            "standard",
            "standard-dotnet-test-output.txt");
    }

    private static DirectoryInfo? FindRepositoryRoot(
        DirectoryInfo? directory)
    {
        while (directory is not null)
        {
            if (File.Exists(
                Path.Combine(
                    directory.FullName,
                    "StrictTime.sln")))
            {
                return directory;
            }

            directory = directory.Parent;
        }

        return null;
    }
}
