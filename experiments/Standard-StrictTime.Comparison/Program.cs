using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using StrictTime.Comparison;

Console.OutputEncoding = Encoding.UTF8;

string[] supportedOptions = ["--standard", "--strict"];
string[] unknownOptions = args
    .Where(argument => !supportedOptions.Contains(
        argument,
        StringComparer.OrdinalIgnoreCase))
    .ToArray();

if (unknownOptions.Length > 0)
{
    Console.Error.WriteLine(
        $"Unknown option: {string.Join(", ", unknownOptions)}");
    Console.Error.WriteLine("Use --standard or --strict.");
    Environment.ExitCode = 1;
    return;
}

bool runBoth = args.Length == 0;
bool runStandard = runBoth || args.Contains(
    "--standard",
    StringComparer.OrdinalIgnoreCase);
bool runStrict = runBoth || args.Contains(
    "--strict",
    StringComparer.OrdinalIgnoreCase);

string repositoryRoot = FindRepositoryRoot();
bool hasPrintedOutput = false;

if (runStandard)
{
    string output = FormatExperiment(
        "Standard .NET time experiment",
        "Step 19: standard .NET scenarios",
        StandardDotNetScenarios.RunAll(),
        repositoryRoot);

    Console.Write(output);
    SaveOutput(
        repositoryRoot,
        Path.Combine(
            "docs",
            "experiments",
            "standard",
            "standard-dotnet-output.txt"),
        output);

    hasPrintedOutput = true;
}

if (runStrict)
{
    if (hasPrintedOutput)
    {
        Console.WriteLine();
    }

    string output = FormatExperiment(
        "StrictTime time experiment",
        "Step 20: StrictTime scenarios",
        StrictTimeScenarios.RunAll(),
        repositoryRoot);

    Console.Write(output);
    SaveOutput(
        repositoryRoot,
        Path.Combine(
            "docs",
            "experiments",
            "strict-time",
            "strict-time-output.txt"),
        output);
}

static string FormatExperiment(
    string experimentTitle,
    string sectionTitle,
    IReadOnlyList<ScenarioObservation> observations,
    string repositoryRoot)
{
    StringBuilder builder = new();

    builder.AppendLine(experimentTitle);
    builder.AppendLine(new string('=', 48));
    builder.AppendLine();
    AppendEnvironment(builder, repositoryRoot);
    builder.AppendLine(sectionTitle);
    builder.AppendLine(new string('-', 48));

    foreach (ScenarioObservation observation in observations)
    {
        builder.AppendLine();
        builder.AppendLine($"{observation.Id}: {observation.Title}");
        builder.AppendLine($"Input: {observation.Input}");
        builder.AppendLine($"Operation: {observation.Operation}");
        builder.AppendLine($"Accepted: {observation.Accepted}");
        builder.AppendLine($"Detection: {observation.Detection}");
        builder.AppendLine(
            $"Observed behavior: {observation.ObservedBehavior}");
    }

    return builder.ToString();
}

static void AppendEnvironment(
    StringBuilder builder,
    string repositoryRoot)
{
    builder.AppendLine("Execution environment");
    builder.AppendLine(new string('-', 48));
    builder.AppendLine(
        $"Generated (UTC): {DateTimeOffset.UtcNow:O}");
    builder.AppendLine($"OS: {RuntimeInformation.OSDescription}");
    builder.AppendLine(
        $".NET runtime: {RuntimeInformation.FrameworkDescription}");
    builder.AppendLine(
        $".NET SDK: {TryReadCommand(repositoryRoot, "dotnet", "--version")}");
    builder.AppendLine(
        $"Process architecture: {RuntimeInformation.ProcessArchitecture}");
    builder.AppendLine($"Local time zone: {TimeZoneInfo.Local.Id}");
    builder.AppendLine(
        $"Git commit: {TryReadCommand(repositoryRoot, "git", "rev-parse", "HEAD")}");
    builder.AppendLine();
}

static string TryReadCommand(
    string workingDirectory,
    string fileName,
    params string[] arguments)
{
    try
    {
        ProcessStartInfo startInfo = new(fileName)
        {
            WorkingDirectory = workingDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        foreach (string argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        using Process? process = Process.Start(startInfo);

        if (process is null)
        {
            return "Unavailable";
        }

        string output = process.StandardOutput.ReadToEnd().Trim();

        if (!process.WaitForExit(5000))
        {
            process.Kill(entireProcessTree: true);
            return "Unavailable (command timed out)";
        }

        return process.ExitCode == 0 && output.Length > 0
            ? output
            : "Unavailable";
    }
    catch
    {
        return "Unavailable";
    }
}

static void SaveOutput(
    string repositoryRoot,
    string relativePath,
    string content)
{
    string fullPath = Path.Combine(repositoryRoot, relativePath);
    string? directory = Path.GetDirectoryName(fullPath);

    if (directory is not null)
    {
        Directory.CreateDirectory(directory);
    }

    File.WriteAllText(
        fullPath,
        content,
        new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));

    Console.WriteLine(
        $"Saved: {Path.GetRelativePath(repositoryRoot, fullPath)}");
}

static string FindRepositoryRoot()
{
    string[] startingDirectories =
    [
        Directory.GetCurrentDirectory(),
        AppContext.BaseDirectory
    ];

    foreach (string startingDirectory in startingDirectories)
    {
        DirectoryInfo? directory = new(startingDirectory);

        while (directory is not null)
        {
            if (File.Exists(
                Path.Combine(directory.FullName, "StrictTime.sln")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }
    }

    throw new DirectoryNotFoundException(
        "Could not locate the repository root containing StrictTime.sln.");
}
