namespace StrictTime.Exceptions;

/// <summary>
/// Thrown when a local date and time does not exist in a time zone,
/// normally because the clock moves forward for daylight saving time.
/// </summary>
public sealed class InvalidLocalTimeException : StrictTimeException
{
    public InvalidLocalTimeException(
        DateTime localDateTime,
        string timeZoneId)
        : base(
            $"The local date and time '{localDateTime:O}' does not exist " +
            $"in time zone '{timeZoneId}'.")
    {
        LocalDateTime = localDateTime;
        TimeZoneId = timeZoneId;
    }

    public DateTime LocalDateTime { get; }

    public string TimeZoneId { get; }
}
