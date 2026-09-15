using StrictTime.Exceptions;

namespace StrictTime;

/// <summary>
/// Represents a date and time that is confirmed to be UTC.
/// </summary>
public readonly record struct UtcDateTime
{
    private readonly DateTimeOffset _value;

    private UtcDateTime(DateTimeOffset value)
    {
        _value = value.ToUniversalTime();
    }

    /// <summary>
    /// Gets the current UTC date and time.
    /// </summary>
    public static UtcDateTime Now => new(DateTimeOffset.UtcNow);

    /// <summary>
    /// Gets the underlying value with a zero UTC offset.
    /// </summary>
    public DateTimeOffset Value => _value;

    /// <summary>
    /// Creates a UTC value from a DateTime whose Kind is Utc.
    /// </summary>
    public static UtcDateTime FromDateTime(DateTime value)
    {
        if (value.Kind != DateTimeKind.Utc)
        {
            throw new TimeKindException(DateTimeKind.Utc, value.Kind);
        }

        return new UtcDateTime(new DateTimeOffset(value));
    }

    /// <summary>
    /// Creates a UTC value from a DateTimeOffset whose offset is zero.
    /// </summary>
    public static UtcDateTime FromDateTimeOffset(DateTimeOffset value)
    {
        if (value.Offset != TimeSpan.Zero)
        {
            throw new ArgumentException(
                "A UtcDateTime requires a DateTimeOffset with a zero offset.",
                nameof(value));
        }

        return new UtcDateTime(value);
    }

    internal static UtcDateTime FromInstant(DateTimeOffset value)
    {
        return new UtcDateTime(value);
    }

    /// <summary>
    /// Returns the value as a DateTime whose Kind is Utc.
    /// </summary>
    public DateTime ToDateTime()
    {
        return _value.UtcDateTime;
    }

    /// <summary>
    /// Returns the value as a DateTimeOffset with a zero offset.
    /// </summary>
    public DateTimeOffset ToDateTimeOffset()
    {
        return _value;
    }

    /// <summary>
    /// Represents this instant in the supplied time zone.
    /// </summary>
    public ZonedDateTime InZone(TimeZoneInfo timeZone)
    {
        return ZonedDateTime.FromUtc(this, timeZone);
    }

    public override string ToString()
    {
        return _value.ToString("O");
    }
}
