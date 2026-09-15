namespace StrictTime;

/// <summary>
/// Represents a date and time together with its offset from UTC.
/// </summary>
public readonly record struct OffsetDateTime
{
    private readonly DateTimeOffset _value;

    private OffsetDateTime(DateTimeOffset value)
    {
        _value = value;
    }

    /// <summary>
    /// Gets the underlying DateTimeOffset value.
    /// </summary>
    public DateTimeOffset Value => _value;

    /// <summary>
    /// Gets the value's offset from UTC.
    /// </summary>
    public TimeSpan Offset => _value.Offset;

    /// <summary>
    /// Creates an offset date and time from a DateTimeOffset value.
    /// </summary>
    public static OffsetDateTime FromDateTimeOffset(DateTimeOffset value)
    {
        return new OffsetDateTime(value);
    }

    /// <summary>
    /// Converts this value to UTC.
    /// </summary>
    public UtcDateTime ToUtc()
    {
        return UtcDateTime.FromInstant(_value);
    }

    /// <summary>
    /// Represents this instant in the supplied time zone.
    /// </summary>
    public ZonedDateTime InZone(TimeZoneInfo timeZone)
    {
        return ZonedDateTime.FromUtc(ToUtc(), timeZone);
    }

    public DateTimeOffset ToDateTimeOffset()
    {
        return _value;
    }

    public override string ToString()
    {
        return _value.ToString("O");
    }
}
