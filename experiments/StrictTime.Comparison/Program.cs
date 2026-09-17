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

Console.WriteLine(GetExperimentTitle(runStandard, runStrict));
Console.WriteLine(new string('=', 48));

if (runStandard)
{
    PrintSection(
        "Step 19: standard .NET scenarios",
        StandardDotNetScenarios.RunAll());
}

if (runStrict)
{
    PrintSection(
        "Step 20: StrictTime scenarios",
        StrictTimeScenarios.RunAll());
}

static string GetExperimentTitle(bool runStandard, bool runStrict)
{
    if (runStandard && runStrict)
    {
        return "StrictTime comparison experiment";
    }

    return runStandard
        ? "Standard .NET time experiment"
        : "StrictTime time experiment";
}

static void PrintSection(
    string title,
    IReadOnlyList<ScenarioObservation> observations)
{
    Console.WriteLine();
    Console.WriteLine(title);
    Console.WriteLine(new string('-', 48));

    foreach (ScenarioObservation observation in observations)
    {
        Console.WriteLine();
        Console.WriteLine($"{observation.Id}: {observation.Title}");
        Console.WriteLine($"Input: {observation.Input}");
        Console.WriteLine($"Operation: {observation.Operation}");
        Console.WriteLine($"Accepted: {observation.Accepted}");
        Console.WriteLine($"Detection: {observation.Detection}");
        Console.WriteLine($"Observed behavior: {observation.ObservedBehavior}");
    }
}
