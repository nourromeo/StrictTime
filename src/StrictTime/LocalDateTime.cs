using StrictTime.Exceptions;

namespace StrictTime;

/// <summary>
/// Represents a calendar date and clock time without a time zone.
/// </summary>
public readonly record struct LocalDateTime
{
    private readonly DateTime _value;

    private LocalDateTime(DateTime value)
    {
        _value = DateTime.SpecifyKind(value, DateTimeKind.Unspecified);
    }

    /// <summary>
    /// Creates a local date and time without assigning a time zone.
    /// </summary>
    public static LocalDateTime Create(
        int year,
        int month,
        int day,
        int hour,
        int minute,
        int second = 0,
        int millisecond = 0)
    {
        var value = new DateTime(
            year,
            month,
            day,
            hour,
            minute,
            second,
            millisecond,
            DateTimeKind.Unspecified);

        return new LocalDateTime(value);
    }

    /// <summary>
    /// Creates a local date and time from a DateTime whose Kind is Unspecified.
    /// </summary>
    public static LocalDateTime FromDateTime(DateTime value)
    {
        if (value.Kind != DateTimeKind.Unspecified)
        {
            throw new TimeKindException(DateTimeKind.Unspecified, value.Kind);
        }

        return new LocalDateTime(value);
    }

    /// <summary>
    /// Returns the value as a DateTime whose Kind is Unspecified.
    /// </summary>
    public DateTime ToDateTime()
    {
        return _value;
    }

    /// <summary>
    /// Binds this local date and time to a specific time zone.
    /// </summary>
    public ZonedDateTime InZone(TimeZoneInfo timeZone)
    {
        return ZonedDateTime.FromLocal(this, timeZone);
    }

    /// <summary>Binds this local time using an explicit ambiguity resolution policy.</summary>
    public ZonedDateTime InZone(TimeZoneInfo timeZone, AmbiguousTimeResolution resolution)
    {
        return ZonedDateTime.FromLocal(this, timeZone, resolution);
    }

    public override string ToString()
    {
        return _value.ToString("O");
    }
}
