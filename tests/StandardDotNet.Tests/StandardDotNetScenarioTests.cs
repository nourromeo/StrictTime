namespace StandardDotNet.Tests;

public sealed class StandardDotNetScenarioTests
{
    private static readonly TimeZoneInfo Stockholm = FindStockholmTimeZone();

    private readonly StandardTestRunSummaryFixture _summary;

    public StandardDotNetScenarioTests(StandardTestRunSummaryFixture summary)
    {
        _summary = summary;
    }

    [Fact]
    public void NET01_UnspecifiedDateTime_UsesMachineLocalZone()
    {
        RunScenario("NET-01", () =>
        {
            DateTime input = new(2026, 7, 10, 12, 0, 0);

            DateTime result = input.ToUniversalTime();
            DateTime expected =
                TimeZoneInfo.ConvertTimeToUtc(input, TimeZoneInfo.Local);

            Assert.Equal(DateTimeKind.Unspecified, input.Kind);
            Assert.Equal(DateTimeKind.Utc, result.Kind);
            Assert.Equal(expected, result);
        });
    }

    [Fact]
    public void NET02_DifferentKinds_CompareDirectlyAndAfterExplicitConversion()
    {
        RunScenario("NET-02", () =>
        {
            DateTime utc = new(
                2026, 7, 10, 12, 0, 0, DateTimeKind.Utc);
            DateTime local = new(
                2026, 7, 10, 12, 0, 0, DateTimeKind.Local);

            Assert.Equal(utc.Ticks, local.Ticks);
            Assert.True(utc == local);

            DateTime clockTime =
                DateTime.SpecifyKind(local, DateTimeKind.Unspecified);
            DateTime converted =
                TimeZoneInfo.ConvertTimeToUtc(clockTime, Stockholm);

            Assert.Equal(DateTimeKind.Utc, converted.Kind);
            Assert.Equal(
                new DateTime(2026, 7, 10, 10, 0, 0, DateTimeKind.Utc),
                converted);
            Assert.False(utc == converted);
        });
    }

    [Fact]
    public void NET03_ExplicitStockholmZone_ConvertsLocalNoonToTenUtc()
    {
        RunScenario("NET-03", () =>
        {
            DateTime input = new(
                2026,
                7,
                10,
                12,
                0,
                0,
                DateTimeKind.Unspecified);

            DateTime result =
                TimeZoneInfo.ConvertTimeToUtc(input, Stockholm);

            Assert.Equal(
                new DateTime(2026, 7, 10, 10, 0, 0, DateTimeKind.Utc),
                result);
        });
    }

    [Fact]
    public void NET04_OffsetPlusTwo_ConvertsToTenUtc()
    {
        RunScenario("NET-04", () =>
        {
            DateTimeOffset input = new(
                2026,
                7,
                10,
                12,
                0,
                0,
                TimeSpan.FromHours(2));

            DateTimeOffset result = input.ToUniversalTime();

            Assert.Equal(
                new DateTimeOffset(
                    2026, 7, 10, 10, 0, 0, TimeSpan.Zero),
                result);
        });
    }

    [Fact]
    public void NET05_InvalidDstTime_IsDetectedAndRejected()
    {
        RunScenario("NET-05", () =>
        {
            DateTime input = new(
                2026,
                3,
                29,
                2,
                30,
                0,
                DateTimeKind.Unspecified);

            Assert.True(Stockholm.IsInvalidTime(input));
            Assert.Throws<ArgumentException>(
                () => TimeZoneInfo.ConvertTimeToUtc(input, Stockholm));
        });
    }

    [Fact]
    public void NET06_AmbiguousDstTime_IsDetectedButConversionChoosesStandardTime()
    {
        RunScenario("NET-06", () =>
        {
            DateTime input = new(
                2026,
                10,
                25,
                2,
                30,
                0,
                DateTimeKind.Unspecified);

            Assert.True(Stockholm.IsAmbiguousTime(input));

            TimeSpan[] offsets = Stockholm
                .GetAmbiguousTimeOffsets(input)
                .Order()
                .ToArray();

            Assert.Equal(
                [TimeSpan.FromHours(1), TimeSpan.FromHours(2)],
                offsets);

            DateTime result =
                TimeZoneInfo.ConvertTimeToUtc(input, Stockholm);

            Assert.Equal(
                new DateTime(2026, 10, 25, 1, 30, 0, DateTimeKind.Utc),
                result);
        });
    }

    private void RunScenario(string testId, Action scenario)
    {
        try
        {
            scenario();
            _summary.RecordPassed(testId);
        }
        catch
        {
            _summary.RecordFailed(testId);
            throw;
        }
    }

    private static TimeZoneInfo FindStockholmTimeZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Europe/Stockholm");
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.FindSystemTimeZoneById(
                "W. Europe Standard Time");
        }
        catch (InvalidTimeZoneException)
        {
            return TimeZoneInfo.FindSystemTimeZoneById(
                "W. Europe Standard Time");
        }
    }
}
