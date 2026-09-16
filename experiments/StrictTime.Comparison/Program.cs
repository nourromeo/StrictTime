using System.Text;
using StrictTime.Comparison;

Console.OutputEncoding = Encoding.UTF8;

Console.WriteLine("StrictTime comparison experiment");
Console.WriteLine("Step 19: standard .NET scenarios");
Console.WriteLine(new string('=', 48));

foreach (ScenarioObservation observation in StandardDotNetScenarios.RunAll())
{
    Console.WriteLine();
    Console.WriteLine($"{observation.Id}: {observation.Title}");
    Console.WriteLine($"Input: {observation.Input}");
    Console.WriteLine($"Operation: {observation.Operation}");
    Console.WriteLine($"Accepted: {observation.Accepted}");
    Console.WriteLine($"Detection: {observation.Detection}");
    Console.WriteLine($"Observed behavior: {observation.ObservedBehavior}");
}
