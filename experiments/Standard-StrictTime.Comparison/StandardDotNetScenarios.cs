using System.Globalization;

namespace StrictTime.Comparison;

/// <summary>
/// Runs the agreed comparison inputs using only the standard .NET date and time APIs.
/// No StrictTime types are used in this step.
/// </summary>
internal static class StandardDotNetScenarios
{
    internal static IReadOnlyList<ScenarioObservation> RunAll()
    {
        TimeZoneInfo stockholm = FindStockholmTimeZone();

        return
        [
            RunUnspecifiedConversion(),
            RunMixedKindComparison(stockholm),
            RunExplicitTimeZoneConversion(stockholm),
            RunOffsetConversion(),
            RunInvalidDstTime(stockholm),
            RunAmbiguousDstTime(stockholm)
        ];
    }

    private static ScenarioObservation RunUnspecifiedConversion()
    {
        DateTime input = new(2026, 7, 10, 12, 0, 0);
        DateTime converted = input.ToUniversalTime();

        return new(
            "NET-01",
            "Unspecified DateTime converted as machine-local time",
            Describe(input),
            "DateTime.ToUniversalTime()",
            Accepted: true,
            Detection: "No warning or exception. The machine's local time zone is assumed.",
            ObservedBehavior:
                $"Local zone: {TimeZoneInfo.Local.Id}; result: {Describe(converted)}");
    }

    private static ScenarioObservation RunMixedKindComparison(TimeZoneInfo stockholm)
    {
        DateTime utc = new(2026, 7, 10, 12, 0, 0, DateTimeKind.Utc);
        DateTime local = new(2026, 7, 10, 12, 0, 0, DateTimeKind.Local);
        bool areEqual = utc == local;
        DateTime clockTime = DateTime.SpecifyKind(local, DateTimeKind.Unspecified);
        DateTime converted = TimeZoneInfo.ConvertTimeToUtc(clockTime, stockholm);
        bool normalizedEqual = utc == converted;

        return new(
            "NET-02",
            "UTC and Local DateTime values compared directly and after explicit conversion",
            $"UTC: {Describe(utc)}; Local: {Describe(local)}",
            "utc == local; SpecifyKind(Unspecified); ConvertTimeToUtc(clockTime, stockholm); utc == converted",
            Accepted: true,
            Detection: "No warning or exception for mixing DateTimeKind values.",
            ObservedBehavior:
                $"Comparison result: {areEqual}. DateTime compares the clock ticks without requiring a common time basis. Explicit source zone: {stockholm.Id}; converted: {Describe(converted)}; comparison after conversion: {normalizedEqual}.");
    }

    private static ScenarioObservation RunExplicitTimeZoneConversion(
        TimeZoneInfo stockholm)
    {
        DateTime input = new(
            2026,
            7,
            10,
            12,
            0,
            0,
            DateTimeKind.Unspecified);

        DateTime converted = TimeZoneInfo.ConvertTimeToUtc(input, stockholm);

        return new(
            "NET-03",
            "Local clock time converted with an explicit time zone",
            $"{Describe(input)}; zone: {stockholm.Id}",
            "TimeZoneInfo.ConvertTimeToUtc(input, stockholm)",
            Accepted: true,
            Detection: "The caller explicitly supplies the source time zone.",
            ObservedBehavior: $"Result: {Describe(converted)}");
    }

    private static ScenarioObservation RunOffsetConversion()
    {
        DateTimeOffset input = new(
            2026,
            7,
            10,
            12,
            0,
            0,
            TimeSpan.FromHours(2));

        DateTimeOffset converted = input.ToUniversalTime();

        return new(
            "NET-04",
            "DateTimeOffset converted to UTC",
            input.ToString("O", CultureInfo.InvariantCulture),
            "DateTimeOffset.ToUniversalTime()",
            Accepted: true,
            Detection:
                "The offset identifies an exact instant, but it does not identify a named time zone.",
            ObservedBehavior:
                $"Result: {converted.ToString("O", CultureInfo.InvariantCulture)}");
    }

    private static ScenarioObservation RunInvalidDstTime(
        TimeZoneInfo stockholm)
    {
        DateTime input = new(
            2026,
            3,
            29,
            2,
            30,
            0,
            DateTimeKind.Unspecified);

        bool isInvalid = stockholm.IsInvalidTime(input);

        try
        {
            DateTime converted = TimeZoneInfo.ConvertTimeToUtc(input, stockholm);

            return new(
                "NET-05",
                "Nonexistent local time during the DST spring transition",
                $"{Describe(input)}; zone: {stockholm.Id}",
                "TimeZoneInfo.IsInvalidTime() and ConvertTimeToUtc()",
                Accepted: true,
                Detection: $"IsInvalidTime returned {isInvalid}.",
                ObservedBehavior:
                    $"Conversion unexpectedly completed: {Describe(converted)}");
        }
        catch (ArgumentException exception)
        {
            return new(
                "NET-05",
                "Nonexistent local time during the DST spring transition",
                $"{Describe(input)}; zone: {stockholm.Id}",
                "TimeZoneInfo.IsInvalidTime() and ConvertTimeToUtc()",
                Accepted: false,
                Detection:
                    $"IsInvalidTime returned {isInvalid}; conversion threw {exception.GetType().Name}.",
                ObservedBehavior:
                    "DateTime construction succeeded, but conversion to UTC was rejected.");
        }
    }

    private static ScenarioObservation RunAmbiguousDstTime(
        TimeZoneInfo stockholm)
    {
        DateTime input = new(
            2026,
            10,
            25,
            2,
            30,
            0,
            DateTimeKind.Unspecified);

        bool isAmbiguous = stockholm.IsAmbiguousTime(input);
        TimeSpan[] offsets = isAmbiguous
            ? stockholm.GetAmbiguousTimeOffsets(input)
            : [];

        DateTime converted = TimeZoneInfo.ConvertTimeToUtc(input, stockholm);
        string possibleOffsets = offsets.Length == 0
            ? "none reported"
            : string.Join(
                ", ",
                offsets.Select(offset => offset.ToString(@"hh\:mm")));

        return new(
            "NET-06",
            "Ambiguous local time during the DST autumn transition",
            $"{Describe(input)}; zone: {stockholm.Id}",
            "TimeZoneInfo.IsAmbiguousTime() and ConvertTimeToUtc()",
            Accepted: true,
            Detection:
                $"IsAmbiguousTime returned {isAmbiguous}; possible offsets: {possibleOffsets}.",
            ObservedBehavior:
                $"Conversion still completed and returned {Describe(converted)}. Standard time is assumed.");
    }

    private static TimeZoneInfo FindStockholmTimeZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Europe/Stockholm");
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.FindSystemTimeZoneById(
                "W. Europe Standard Time");
        }
        catch (InvalidTimeZoneException)
        {
            return TimeZoneInfo.FindSystemTimeZoneById(
                "W. Europe Standard Time");
        }
    }

    private static string Describe(DateTime value)
    {
        return string.Create(
            CultureInfo.InvariantCulture,
            $"{value:yyyy-MM-dd HH:mm:ss} (Kind={value.Kind})");
    }
}
