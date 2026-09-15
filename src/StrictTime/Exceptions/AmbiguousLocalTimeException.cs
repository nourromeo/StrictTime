namespace StrictTime.Exceptions;

/// <summary>
/// Thrown when a local date and time maps to more than one UTC instant,
/// normally because the clock moves backward after daylight saving time.
/// </summary>
public sealed class AmbiguousLocalTimeException : StrictTimeException
{
    public AmbiguousLocalTimeException(
        DateTime localDateTime,
        string timeZoneId)
        : base(
            $"The local date and time '{localDateTime:O}' is ambiguous " +
            $"in time zone '{timeZoneId}'.")
    {
        LocalDateTime = localDateTime;
        TimeZoneId = timeZoneId;
    }

    public DateTime LocalDateTime { get; }

    public string TimeZoneId { get; }
}
