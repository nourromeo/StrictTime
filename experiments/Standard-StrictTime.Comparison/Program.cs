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
        StandardDotNetScenarios.RunAll());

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
        StrictTimeScenarios.RunAll());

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
    IReadOnlyList<ScenarioObservation> observations)
{
    StringBuilder builder = new();

    builder.AppendLine(experimentTitle);
    builder.AppendLine(new string('=', 48));
    builder.AppendLine();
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
