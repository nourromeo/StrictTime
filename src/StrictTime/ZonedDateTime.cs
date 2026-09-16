using StrictTime.Exceptions;

namespace StrictTime;

/// <summary>
/// Represents an exact UTC instant together with a specific time zone.
/// </summary>
public sealed record ZonedDateTime
{
    private ZonedDateTime(
        UtcDateTime utcDateTime,
        TimeZoneInfo timeZone)
    {
        UtcDateTime = utcDateTime;
        TimeZone = timeZone;
    }

    /// <summary>
    /// Gets the exact UTC date and time.
    /// </summary>
    public UtcDateTime UtcDateTime { get; }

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
    public LocalDateTime LocalDateTime
    {
        get
        {
            DateTime converted = TimeZoneInfo.ConvertTimeFromUtc(
                UtcDateTime.ToDateTime(),
                TimeZone);

            DateTime unspecified = DateTime.SpecifyKind(
                converted,
                DateTimeKind.Unspecified);

            return global::StrictTime.LocalDateTime.FromDateTime(unspecified);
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

        DateTime value = localDateTime.ToDateTime();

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
            global::StrictTime.UtcDateTime.FromDateTime(utc),
            timeZone);
    }

    /// <summary>
    /// Creates a zoned value from a UTC date and time.
    /// </summary>
    public static ZonedDateTime FromUtc(
        UtcDateTime utcDateTime,
        TimeZoneInfo timeZone)
    {
        ArgumentNullException.ThrowIfNull(timeZone);
        return new ZonedDateTime(utcDateTime, timeZone);
    }

    /// <summary>
    /// Returns the exact UTC date and time.
    /// </summary>
    public UtcDateTime ToUtc()
    {
        return UtcDateTime;
    }

    /// <summary>
    /// Returns this instant with the offset used by the associated time zone.
    /// </summary>
    public OffsetDateTime ToOffsetDateTime()
    {
        DateTimeOffset converted = TimeZoneInfo.ConvertTime(
            UtcDateTime.ToDateTimeOffset(),
            TimeZone);

        return OffsetDateTime.FromDateTimeOffset(converted);
    }

    /// <summary>
    /// Represents the same instant in another time zone.
    /// </summary>
    public ZonedDateTime ToZone(TimeZoneInfo timeZone)
    {
        return FromUtc(UtcDateTime, timeZone);
    }

    public override string ToString()
    {
        return $"{ToOffsetDateTime()} [{TimeZone.Id}]";
    }
}
