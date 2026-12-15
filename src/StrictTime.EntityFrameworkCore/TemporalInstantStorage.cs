using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace StrictTime.EntityFrameworkCore;

/// <summary>Queryable UTC instant storage using signed 64-bit .NET ticks.</summary>
public static class TemporalInstantStorage
{
    public static PropertyBuilder<UtcDateTime> HasStrictTimeUtcTicks(this PropertyBuilder<UtcDateTime> property)
    {
        ArgumentNullException.ThrowIfNull(property);
        return property.HasConversion(new ValueConverter<UtcDateTime, long>(
            value => value.ToDateTime().Ticks,
            ticks => UtcDateTime.FromDateTime(new DateTime(ticks, DateTimeKind.Utc))));
    }

    public static PropertyBuilder<LocalDateTime> HasStrictTimeLocalTicks(this PropertyBuilder<LocalDateTime> property)
    {
        ArgumentNullException.ThrowIfNull(property);
        return property.HasConversion(new ValueConverter<LocalDateTime, long>(
            value => value.ToDateTime().Ticks,
            ticks => LocalDateTime.FromDateTime(new DateTime(ticks, DateTimeKind.Unspecified))));
    }
}
