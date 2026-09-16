using System.Globalization;
using StrictTime.Exceptions;

namespace StrictTime.Comparison;

/// <summary>
/// Runs the same six fixed inputs as the standard .NET experiment through
/// StrictTime's explicit types and validation rules.
/// </summary>
internal static class StrictTimeScenarios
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

        try
        {
            global::StrictTime.UtcDateTime.FromDateTime(input);

            return new(
                "ST-01",
                "Unspecified DateTime cannot silently become UTC",
                Describe(input),
                "UtcDateTime.FromDateTime(input)",
                Accepted: true,
                Detection: "No validation error was raised.",
                ObservedBehavior: "The value was unexpectedly accepted as UTC.");
        }
        catch (TimeKindException exception)
        {
            return new(
                "ST-01",
                "Unspecified DateTime cannot silently become UTC",
                Describe(input),
                "UtcDateTime.FromDateTime(input)",
                Accepted: false,
                Detection: $"Rejected immediately with {exception.GetType().Name}.",
                ObservedBehavior:
                    "No machine-local time zone was assumed; the caller must state the intended meaning.");
        }
    }

    private static ScenarioObservation RunMixedKindComparison(
        TimeZoneInfo stockholm)
    {
        DateTime utcInput = new(
            2026,
            7,
            10,
            12,
            0,
            0,
            DateTimeKind.Utc);

        DateTime localInput = new(
            2026,
            7,
            10,
            12,
            0,
            0,
            DateTimeKind.Local);

        global::StrictTime.UtcDateTime utc =
            global::StrictTime.UtcDateTime.FromDateTime(utcInput);

        try
        {
            global::StrictTime.LocalDateTime.FromDateTime(localInput);

            return new(
                "ST-02",
                "UTC and machine-local values cannot be mixed directly",
                $"UTC: {Describe(utcInput)}; Local: {Describe(localInput)}",
                "Create StrictTime values and compare their instants",
                Accepted: true,
                Detection: "The machine-local DateTime was unexpectedly accepted.",
                ObservedBehavior: "The comparison boundary was not enforced.");
        }
        catch (TimeKindException exception)
        {
            global::StrictTime.LocalDateTime localClock =
                global::StrictTime.LocalDateTime.Create(2026, 7, 10, 12, 0);

            global::StrictTime.UtcDateTime stockholmInstant =
                localClock.InZone(stockholm).ToUtc();

            bool sameInstant = utc == stockholmInstant;

            return new(
                "ST-02",
                "UTC and machine-local values cannot be mixed directly",
                $"UTC: {Describe(utcInput)}; Local: {Describe(localInput)}",
                "Create StrictTime values and compare their instants",
                Accepted: false,
                Detection:
                    $"DateTimeKind.Local was rejected with {exception.GetType().Name}; UTC and local clock values use different types.",
                ObservedBehavior:
                    $"After explicitly assigning {stockholm.Id}, the local clock maps to {stockholmInstant}; same instant as 12:00 UTC: {sameInstant}.");
        }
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

        global::StrictTime.LocalDateTime local =
            global::StrictTime.LocalDateTime.FromDateTime(input);

        global::StrictTime.UtcDateTime converted =
            local.InZone(stockholm).ToUtc();

        return new(
            "ST-03",
            "Local clock time converted with an explicit time zone",
            $"{Describe(input)}; zone: {stockholm.Id}",
            "LocalDateTime.InZone(stockholm).ToUtc()",
            Accepted: true,
            Detection: "The source time zone is required explicitly.",
            ObservedBehavior: $"Result: {converted}");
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

        global::StrictTime.UtcDateTime converted =
            global::StrictTime.OffsetDateTime
                .FromDateTimeOffset(input)
                .ToUtc();

        return new(
            "ST-04",
            "Offset value converted to UTC",
            input.ToString("O", CultureInfo.InvariantCulture),
            "OffsetDateTime.FromDateTimeOffset(input).ToUtc()",
            Accepted: true,
            Detection:
                "The offset is preserved in a dedicated type without claiming a named time zone.",
            ObservedBehavior: $"Result: {converted}");
    }

    private static ScenarioObservation RunInvalidDstTime(
        TimeZoneInfo stockholm)
    {
        global::StrictTime.LocalDateTime input =
            global::StrictTime.LocalDateTime.Create(2026, 3, 29, 2, 30);

        try
        {
            input.InZone(stockholm);

            return new(
                "ST-05",
                "Nonexistent local time during the DST spring transition",
                $"{input}; zone: {stockholm.Id}",
                "LocalDateTime.InZone(stockholm)",
                Accepted: true,
                Detection: "No validation error was raised.",
                ObservedBehavior: "The nonexistent local time was unexpectedly accepted.");
        }
        catch (InvalidLocalTimeException exception)
        {
            return new(
                "ST-05",
                "Nonexistent local time during the DST spring transition",
                $"{input}; zone: {stockholm.Id}",
                "LocalDateTime.InZone(stockholm)",
                Accepted: false,
                Detection: $"Rejected with {exception.GetType().Name}.",
                ObservedBehavior:
                    "The invalid clock time was stopped when it was bound to the time zone.");
        }
    }

    private static ScenarioObservation RunAmbiguousDstTime(
        TimeZoneInfo stockholm)
    {
        global::StrictTime.LocalDateTime input =
            global::StrictTime.LocalDateTime.Create(2026, 10, 25, 2, 30);

        try
        {
            input.InZone(stockholm);

            return new(
                "ST-06",
                "Ambiguous local time during the DST autumn transition",
                $"{input}; zone: {stockholm.Id}",
                "LocalDateTime.InZone(stockholm)",
                Accepted: true,
                Detection: "No validation error was raised.",
                ObservedBehavior: "One of the two possible instants was unexpectedly selected.");
        }
        catch (AmbiguousLocalTimeException exception)
        {
            return new(
                "ST-06",
                "Ambiguous local time during the DST autumn transition",
                $"{input}; zone: {stockholm.Id}",
                "LocalDateTime.InZone(stockholm)",
                Accepted: false,
                Detection: $"Rejected with {exception.GetType().Name}.",
                ObservedBehavior:
                    "No offset was selected silently; the ambiguity must be resolved outside this prototype.");
        }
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
