namespace StrictTime.Tests;

public sealed class TemporalEdgeCaseTests
{
    [Fact]
    public void UtcMaximumCannotBeAdvanced()
    {
        var value = UtcDateTime.FromDateTime(DateTime.SpecifyKind(DateTime.MaxValue, DateTimeKind.Utc));
        Assert.Throws<ArgumentOutOfRangeException>(() => value.AddDuration(TimeSpan.FromTicks(1)));
    }

    [Fact]
    public void UtcMinimumCannotBeReduced()
    {
        var value = UtcDateTime.FromDateTime(DateTime.SpecifyKind(DateTime.MinValue, DateTimeKind.Utc));
        Assert.Throws<ArgumentOutOfRangeException>(() => value.AddDuration(TimeSpan.FromTicks(-1)));
    }

    [Fact]
    public void LocalMaximumCannotBeAdvanced()
    {
        var value = LocalDateTime.FromDateTime(DateTime.MaxValue);
        Assert.Throws<ArgumentOutOfRangeException>(() => value.AddCalendarDays(1));
    }

    [Fact]
    public void LocalMinimumCannotBeReduced()
    {
        var value = LocalDateTime.FromDateTime(DateTime.MinValue);
        Assert.Throws<ArgumentOutOfRangeException>(() => value.AddCalendarMonths(-1));
    }

    [Theory]
    [InlineData(-840)]
    [InlineData(840)]
    [InlineData(345)]
    [InlineData(-210)]
    public void OffsetConversionPreservesInstantAtUnusualOffsets(int minutes)
    {
        var input = new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.FromMinutes(minutes));
        var value = OffsetDateTime.FromDateTimeOffset(input);
        Assert.Equal(input.Offset, value.Offset);
        Assert.Equal(input.UtcDateTime, value.ToUtc().ToDateTime());
    }

    [Fact]
    public void UtcArithmeticPreservesSubMillisecondPrecision()
    {
        var start = UtcDateTime.FromDateTime(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        var end = start.AddDuration(TimeSpan.FromTicks(1));
        Assert.Equal(TimeSpan.FromTicks(1), end.DurationSince(start));
    }

    [Fact]
    public void CalendarMonthHandlesNonLeapYear()
    {
        Assert.Equal(LocalDateTime.Create(2025, 2, 28, 12, 0),
            LocalDateTime.Create(2025, 1, 31, 12, 0).AddCalendarMonths(1));
    }

    [Fact]
    public void HalfHourDstAmbiguityResolvesThirtyMinutesApart()
    {
        var zone = CreateHalfHourZone();
        var local = LocalDateTime.Create(2026, 10, 25, 1, 45);
        var earlier = local.InZone(zone, AmbiguousTimeResolution.Earlier);
        var later = local.InZone(zone, AmbiguousTimeResolution.Later);
        Assert.Equal(TimeSpan.FromMinutes(30), later.DurationSince(earlier));
        Assert.Equal(local, earlier.LocalDateTime);
        Assert.Equal(local, later.LocalDateTime);
    }

    [Fact]
    public void HalfHourDstGapIsRejected()
    {
        var zone = CreateHalfHourZone();
        var local = LocalDateTime.Create(2026, 3, 29, 2, 15);
        Assert.Throws<global::StrictTime.Exceptions.InvalidLocalTimeException>(() => local.InZone(zone));
    }

    private static TimeZoneInfo CreateHalfHourZone()
    {
        var transitionTime = new DateTime(1, 1, 1, 2, 0, 0);
        var start = TimeZoneInfo.TransitionTime.CreateFixedDateRule(transitionTime, 3, 29);
        var end = TimeZoneInfo.TransitionTime.CreateFixedDateRule(transitionTime, 10, 25);
        var rule = TimeZoneInfo.AdjustmentRule.CreateAdjustmentRule(
            new DateTime(2026, 1, 1), new DateTime(2026, 12, 31),
            TimeSpan.FromMinutes(30), start, end);
        return TimeZoneInfo.CreateCustomTimeZone("TestHalfHourDst", TimeSpan.FromHours(2),
            "Test half-hour DST", "Test standard", "Test daylight", new[] { rule });
    }
}
