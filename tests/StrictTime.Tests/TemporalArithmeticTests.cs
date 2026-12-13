using StrictTime.Exceptions;

namespace StrictTime.Tests;

public sealed class TemporalArithmeticTests
{
    private static readonly TimeZoneInfo Stockholm =
        TimeZoneInfo.FindSystemTimeZoneById("Europe/Stockholm");

    [Theory]
    [InlineData(24)]
    [InlineData(-24)]
    [InlineData(0)]
    public void UtcArithmeticPreservesElapsedDuration(int hours)
    {
        var start = UtcDateTime.FromDateTime(new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc));
        var end = start.AddDuration(TimeSpan.FromHours(hours));
        Assert.Equal(TimeSpan.FromHours(hours), end.DurationSince(start));
        Assert.Equal(Math.Sign(hours), Math.Sign(end.CompareInstant(start)));
        Assert.Equal(hours == 0, end.IsSameInstant(start));
    }

    [Fact]
    public void OffsetArithmeticPreservesOffset()
    {
        var start = OffsetDateTime.FromDateTimeOffset(new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.FromHours(2)));
        var end = start.AddDuration(TimeSpan.FromHours(3));
        Assert.Equal(start.Offset, end.Offset);
        Assert.Equal(TimeSpan.FromHours(3), end.DurationSince(start));
        Assert.True(end.CompareInstant(start) > 0);
    }

    [Fact]
    public void DifferentOffsetsCanRepresentSameInstant()
    {
        var first = OffsetDateTime.FromDateTimeOffset(new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.FromHours(2)));
        var second = OffsetDateTime.FromDateTimeOffset(new DateTimeOffset(2026, 1, 1, 10, 0, 0, TimeSpan.Zero));
        Assert.True(first.IsSameInstant(second));
        Assert.Equal(TimeSpan.Zero, first.DurationSince(second));
    }

    [Fact]
    public void LocalCalendarArithmeticClampsMonthEnd()
    {
        var start = LocalDateTime.Create(2024, 1, 31, 12, 0);
        var end = start.AddCalendarMonths(1);
        Assert.Equal(LocalDateTime.Create(2024, 2, 29, 12, 0), end);
        Assert.Equal(LocalDateTime.Create(2024, 3, 1, 12, 0), end.AddCalendarDays(1));
        Assert.True(end.CompareLocal(start) > 0);
    }

    [Theory]
    [InlineData(3, 28, 13, 23)]
    [InlineData(10, 24, 11, 25)]
    public void CalendarDayDiffersFromElapsedDayAcrossDst(int month, int day, int elapsedHour, int calendarHours)
    {
        var start = LocalDateTime.Create(2026, month, day, 12, 0).InZone(Stockholm);
        var elapsed = start.AddDuration(TimeSpan.FromHours(24));
        var calendar = start.AddCalendarDays(1);
        Assert.Equal(elapsedHour, elapsed.LocalDateTime.ToDateTime().Hour);
        Assert.Equal(12, calendar.LocalDateTime.ToDateTime().Hour);
        Assert.Equal(TimeSpan.FromHours(24), elapsed.DurationSince(start));
        Assert.Equal(TimeSpan.FromHours(calendarHours), calendar.DurationSince(start));
        Assert.Equal(start.TimeZoneId, elapsed.TimeZoneId);
    }

    [Fact]
    public void CalendarDayRejectsInvalidTarget()
    {
        var start = LocalDateTime.Create(2026, 3, 28, 2, 30).InZone(Stockholm);
        Assert.Throws<InvalidLocalTimeException>(() => start.AddCalendarDays(1));
    }

    [Fact]
    public void CalendarDayRequiresExplicitAmbiguityResolution()
    {
        var start = LocalDateTime.Create(2026, 10, 24, 2, 30).InZone(Stockholm);
        Assert.Throws<AmbiguousLocalTimeException>(() => start.AddCalendarDays(1));
        var earlier = start.AddCalendarDays(1, AmbiguousTimeResolution.Earlier);
        var later = start.AddCalendarDays(1, AmbiguousTimeResolution.Later);
        Assert.Equal(TimeSpan.FromHours(1), later.DurationSince(earlier));
        Assert.True(earlier.CompareInstant(later) < 0);
    }

    [Fact]
    public void CalendarMonthRejectsInvalidTarget()
    {
        var start = LocalDateTime.Create(2026, 1, 29, 2, 30).InZone(Stockholm);
        Assert.Throws<InvalidLocalTimeException>(() => start.AddCalendarMonths(2));
    }

    [Fact]
    public void DifferentZonesCanRepresentSameInstant()
    {
        var start = LocalDateTime.Create(2026, 7, 10, 12, 0).InZone(Stockholm);
        var other = start.ToZone(TimeZoneInfo.Utc);
        Assert.True(start.IsSameInstant(other));
        Assert.Equal(0, start.CompareInstant(other));
    }
}
