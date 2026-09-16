using System.Text;
using StrictTime.Comparison;

Console.OutputEncoding = Encoding.UTF8;

Console.WriteLine("StrictTime comparison experiment");
Console.WriteLine(new string('=', 48));

PrintSection(
    "Step 19: standard .NET scenarios",
    StandardDotNetScenarios.RunAll());

PrintSection(
    "Step 20: StrictTime scenarios",
    StrictTimeScenarios.RunAll());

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
