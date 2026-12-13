namespace StrictTime.Tests;

public sealed class TimeProviderTests
{
    [Fact]
    public void GetNowUsesProvidedClock()
    {
        var instant = new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
        var clock = new TestClock(instant);
        Assert.Equal(instant, UtcDateTime.GetNow(clock).ToDateTimeOffset());
    }

    [Fact]
    public void GetNowObservesClockChanges()
    {
        var clock = new TestClock(new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero));
        var start = UtcDateTime.GetNow(clock);
        clock.Advance(TimeSpan.FromMinutes(90));
        var end = UtcDateTime.GetNow(clock);
        Assert.Equal(TimeSpan.FromMinutes(90), end.DurationSince(start));
    }

    [Fact]
    public void GetNowRejectsNullProvider()
    {
        Assert.Throws<ArgumentNullException>(() => UtcDateTime.GetNow(null!));
    }

    [Fact]
    public void ProvidedInstantCanBeConvertedToExplicitZone()
    {
        var clock = new TestClock(new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero));
        var zone = TimeZoneInfo.CreateCustomTimeZone("TestPlusTwo", TimeSpan.FromHours(2), "Test +2", "Test +2");
        var zoned = UtcDateTime.GetNow(clock).InZone(zone);
        Assert.Equal(14, zoned.LocalDateTime.ToDateTime().Hour);
        Assert.Equal(clock.GetUtcNow(), zoned.ToUtc().ToDateTimeOffset());
    }

    private sealed class TestClock(DateTimeOffset instant) : TimeProvider
    {
        private DateTimeOffset _instant = instant;

        public override DateTimeOffset GetUtcNow() => _instant;

        public void Advance(TimeSpan duration) => _instant = _instant.Add(duration);
    }
}
