namespace StrictTime.EntityFrameworkCore;

/// <summary>Structured persistence representation; validate with ToValue at the materialization boundary.</summary>
public sealed record TemporalZonedColumns(long UtcTicks, long LocalTicks, string ZoneId, int OffsetMinutes)
{
    public static TemporalZonedColumns FromValue(ZonedDateTime value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return new(value.ToUtc().ToDateTime().Ticks, value.LocalDateTime.ToDateTime().Ticks,
            value.TimeZoneId, checked((int)value.Offset.TotalMinutes));
    }

    public ZonedDateTime ToValue(Func<string, TimeZoneInfo>? resolveZone = null)
    {
        var zone = (resolveZone ?? TimeZoneInfo.FindSystemTimeZoneById)(ZoneId);
        if (!StringComparer.Ordinal.Equals(zone.Id, ZoneId))
            throw new InvalidOperationException("Zone identity mismatch.");
        var value = UtcDateTime.FromDateTime(new DateTime(UtcTicks, DateTimeKind.Utc)).InZone(zone);
        if (value.LocalDateTime.ToDateTime().Ticks != LocalTicks ||
            value.Offset != TimeSpan.FromMinutes(OffsetMinutes))
            throw new InvalidOperationException("Inconsistent zoned temporal columns.");
        return value;
    }
}

public sealed record TemporalOffsetColumns(long UtcTicks, int OffsetMinutes)
{
    public static TemporalOffsetColumns FromValue(OffsetDateTime value)
    {
        var dto = value.ToDateTimeOffset();
        return new(dto.UtcTicks, checked((int)dto.Offset.TotalMinutes));
    }

    public OffsetDateTime ToValue() => OffsetDateTime.FromDateTimeOffset(
        new DateTimeOffset(UtcTicks, TimeSpan.Zero).ToOffset(TimeSpan.FromMinutes(OffsetMinutes)));
}
