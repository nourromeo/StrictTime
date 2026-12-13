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
    public static UtcDateTime Now => GetNow(TimeProvider.System);

    /// <summary>Gets the current UTC instant from an explicit time provider.</summary>
    public static UtcDateTime GetNow(TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);
        return new UtcDateTime(timeProvider.GetUtcNow());
    }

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

    /// <summary>Adds elapsed time to this instant.</summary>
    public UtcDateTime AddDuration(TimeSpan duration) => new(_value.Add(duration));

    public TimeSpan DurationSince(UtcDateTime other) => _value - other._value;

    public int CompareInstant(UtcDateTime other) => _value.CompareTo(other._value);

    public bool IsSameInstant(UtcDateTime other) => CompareInstant(other) == 0;

    public override string ToString()
    {
        return _value.ToString("O");
    }
}
