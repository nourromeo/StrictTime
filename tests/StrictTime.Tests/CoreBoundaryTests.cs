using StrictTime.Exceptions;

namespace StrictTime.Tests;

public sealed class CoreBoundaryTests
{
    [Theory]
    [InlineData(DateTimeKind.Local)]
    [InlineData(DateTimeKind.Unspecified)]
    public void UtcImportRejectsNonUtcKind(DateTimeKind kind)
    {
        Assert.Throws<TimeKindException>(() =>
            UtcDateTime.FromDateTime(new DateTime(2026, 1, 1, 0, 0, 0, kind)));
    }

    [Theory]
    [InlineData(DateTimeKind.Utc)]
    [InlineData(DateTimeKind.Local)]
    public void LocalImportRejectsAssignedKind(DateTimeKind kind)
    {
        Assert.Throws<TimeKindException>(() =>
            LocalDateTime.FromDateTime(new DateTime(2026, 1, 1, 0, 0, 0, kind)));
    }

    [Theory]
    [InlineData(-5)]
    [InlineData(2)]
    public void UtcImportRejectsNonzeroOffset(int hours)
    {
        var input = new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.FromHours(hours));
        Assert.Throws<ArgumentException>(() => UtcDateTime.FromDateTimeOffset(input));
    }

    [Fact]
    public void UtcRoundTripPreservesTicksAndKind()
    {
        var input = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc).AddTicks(123);
        var value = UtcDateTime.FromDateTime(input);
        Assert.Equal(input.Ticks, value.ToDateTime().Ticks);
        Assert.Equal(DateTimeKind.Utc, value.ToDateTime().Kind);
        Assert.Equal(TimeSpan.Zero, value.ToDateTimeOffset().Offset);
        Assert.Equal(value, UtcDateTime.FromDateTimeOffset(value.ToDateTimeOffset()));
    }

    [Fact]
    public void LocalRoundTripPreservesClockAndKind()
    {
        var input = new DateTime(2024, 2, 29, 12, 0, 0).AddTicks(123);
        var output = LocalDateTime.FromDateTime(input).ToDateTime();
        Assert.Equal(input.Ticks, output.Ticks);
        Assert.Equal(DateTimeKind.Unspecified, output.Kind);
    }

    [Theory]
    [InlineData(-5)]
    [InlineData(0)]
    [InlineData(2)]
    public void OffsetRoundTripPreservesClockAndOffset(int hours)
    {
        var input = new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.FromHours(hours)).AddTicks(123);
        var value = OffsetDateTime.FromDateTimeOffset(input);
        Assert.Equal(input.Ticks, value.ToDateTimeOffset().Ticks);
        Assert.Equal(input.Offset, value.Offset);
        Assert.Equal(input.UtcDateTime, value.ToUtc().ToDateTime());
    }

    [Fact]
    public void ZoneConversionPreservesInstant()
    {
        var utc = UtcDateTime.FromDateTime(new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc));
        var zone = TimeZoneInfo.CreateCustomTimeZone("TestPlusTwo", TimeSpan.FromHours(2), "Test +2", "Test +2");
        var zoned = utc.InZone(zone);
        Assert.Equal(utc, zoned.ToUtc());
        Assert.Equal(zone.Id, zoned.TimeZoneId);
        Assert.Equal(14, zoned.LocalDateTime.ToDateTime().Hour);
        Assert.Equal(TimeSpan.FromHours(2), zoned.Offset);
        Assert.Equal(utc, zoned.ToOffsetDateTime().ToUtc());
        Assert.Equal(utc, zoned.ToZone(TimeZoneInfo.Utc).ToUtc());
        Assert.Equal(utc, zoned.LocalDateTime.InZone(zone).ToUtc());
    }

    [Fact]
    public void NullZoneIsRejected()
    {
        Assert.Throws<ArgumentNullException>(() => UtcDateTime.Now.InZone(null!));
        Assert.Throws<ArgumentNullException>(() => LocalDateTime.Create(2026, 1, 1, 12, 0).InZone(null!));
    }
}
