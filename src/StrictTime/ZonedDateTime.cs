using StrictTime.Exceptions;

namespace StrictTime;

/// <summary>
/// Represents an exact UTC instant together with a specific time zone.
/// </summary>
public sealed record ZonedDateTime
{
    private ZonedDateTime(UtcDateTime utc, TimeZoneInfo timeZone)
    {
        Utc = utc;
        TimeZone = timeZone;
    }

    /// <summary>
    /// Gets the exact UTC instant.
    /// </summary>
    public UtcDateTime Utc { get; }

    /// <summary>
    /// Gets the associated time zone.
    /// </summary>
    public TimeZoneInfo TimeZone { get; }

    /// <summary>
    /// Gets the time-zone identifier.
    /// </summary>
    public string TimeZoneId => TimeZone.Id;

    /// <summary>
    /// Gets the local calendar date and clock time in the associated time zone.
    /// </summary>
    public LocalDateTime Local
    {
        get
        {
            DateTime converted = TimeZoneInfo.ConvertTimeFromUtc(
                Utc.ToDateTime(),
                TimeZone);

            DateTime unspecified = DateTime.SpecifyKind(
                converted,
                DateTimeKind.Unspecified);

            return LocalDateTime.FromDateTime(unspecified);
        }
    }

    /// <summary>
    /// Gets the UTC offset that applies at this instant in the associated time zone.
    /// </summary>
    public TimeSpan Offset => ToOffsetDateTime().Offset;

    /// <summary>
    /// Creates a zoned value from a local date and time.
    /// Invalid and ambiguous local times are rejected.
    /// </summary>
    public static ZonedDateTime FromLocal(
        LocalDateTime localDateTime,
        TimeZoneInfo timeZone)
    {
        ArgumentNullException.ThrowIfNull(timeZone);

        DateTime value = localDateTime.Value;

        if (timeZone.IsInvalidTime(value))
        {
            throw new InvalidLocalTimeException(value, timeZone.Id);
        }

        if (timeZone.IsAmbiguousTime(value))
        {
            throw new AmbiguousLocalTimeException(value, timeZone.Id);
        }

        DateTime utc = TimeZoneInfo.ConvertTimeToUtc(value, timeZone);

        return new ZonedDateTime(
            UtcDateTime.FromDateTime(utc),
            timeZone);
    }

    /// <summary>
    /// Creates a zoned value from a UTC instant.
    /// </summary>
    public static ZonedDateTime FromUtc(
        UtcDateTime utc,
        TimeZoneInfo timeZone)
    {
        ArgumentNullException.ThrowIfNull(timeZone);
        return new ZonedDateTime(utc, timeZone);
    }

    /// <summary>
    /// Returns the exact UTC instant.
    /// </summary>
    public UtcDateTime ToUtc()
    {
        return Utc;
    }

    /// <summary>
    /// Returns this instant with the offset used by the associated time zone.
    /// </summary>
    public OffsetDateTime ToOffsetDateTime()
    {
        DateTimeOffset converted = TimeZoneInfo.ConvertTime(
            Utc.ToDateTimeOffset(),
            TimeZone);

        return OffsetDateTime.FromDateTimeOffset(converted);
    }

    /// <summary>
    /// Represents the same instant in another time zone.
    /// </summary>
    public ZonedDateTime ToZone(TimeZoneInfo timeZone)
    {
        return FromUtc(Utc, timeZone);
    }

    public override string ToString()
    {
        return $"{ToOffsetDateTime()} [{TimeZone.Id}]";
    }
}
