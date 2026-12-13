using StrictTime.Exceptions;

namespace StrictTime.Tests;

public sealed class DstResolutionTests
{
    private static readonly TimeZoneInfo Stockholm =
        TimeZoneInfo.FindSystemTimeZoneById("Europe/Stockholm");

    [Theory]
    [InlineData(AmbiguousTimeResolution.Earlier, 0, 2)]
    [InlineData(AmbiguousTimeResolution.Later, 1, 1)]
    public void AmbiguousTimeResolvesToExpectedInstant(
        AmbiguousTimeResolution resolution, int utcHour, int offsetHours)
    {
        var local = LocalDateTime.Create(2026, 10, 25, 2, 30);
        var zoned = local.InZone(Stockholm, resolution);
        Assert.Equal(new DateTime(2026, 10, 25, utcHour, 30, 0, DateTimeKind.Utc),
            zoned.ToUtc().ToDateTime());
        Assert.Equal(TimeSpan.FromHours(offsetHours), zoned.Offset);
        Assert.Equal(local, zoned.LocalDateTime);
    }

    [Fact]
    public void ExplicitRejectStillRejectsAmbiguousTime()
    {
        var local = LocalDateTime.Create(2026, 10, 25, 2, 30);
        Assert.Throws<AmbiguousLocalTimeException>(() =>
            local.InZone(Stockholm, AmbiguousTimeResolution.Reject));
    }

    [Theory]
    [InlineData(AmbiguousTimeResolution.Reject)]
    [InlineData(AmbiguousTimeResolution.Earlier)]
    [InlineData(AmbiguousTimeResolution.Later)]
    public void InvalidTimeIsRejectedUnderEveryPolicy(AmbiguousTimeResolution resolution)
    {
        var local = LocalDateTime.Create(2026, 3, 29, 2, 30);
        Assert.Throws<InvalidLocalTimeException>(() => local.InZone(Stockholm, resolution));
    }

    [Theory]
    [InlineData(AmbiguousTimeResolution.Reject)]
    [InlineData(AmbiguousTimeResolution.Earlier)]
    [InlineData(AmbiguousTimeResolution.Later)]
    public void UnambiguousTimeIsUnaffected(AmbiguousTimeResolution resolution)
    {
        var local = LocalDateTime.Create(2026, 7, 10, 12, 0);
        Assert.Equal(local.InZone(Stockholm).ToUtc(),
            local.InZone(Stockholm, resolution).ToUtc());
    }

    [Fact]
    public void UndefinedPolicyIsRejected()
    {
        var local = LocalDateTime.Create(2026, 7, 10, 12, 0);
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            local.InZone(Stockholm, (AmbiguousTimeResolution)99));
    }
}
