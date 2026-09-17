using AmbiguousTimeError = global::StrictTime.Exceptions.AmbiguousLocalTimeException;
using InvalidTimeError = global::StrictTime.Exceptions.InvalidLocalTimeException;
using KindError = global::StrictTime.Exceptions.TimeKindException;
using LocalValue = global::StrictTime.LocalDateTime;
using OffsetValue = global::StrictTime.OffsetDateTime;
using UtcValue = global::StrictTime.UtcDateTime;

namespace StrictTime.Tests;

public sealed class StrictTimeScenarioTests
{
    private static readonly TimeZoneInfo Stockholm = FindStockholmTimeZone();

    private readonly TestRunSummaryFixture _summary;

    public StrictTimeScenarioTests(TestRunSummaryFixture summary)
    {
        _summary = summary;
    }

    [Fact]
    public void ST01_UnspecifiedDateTime_CannotBecomeUtcImplicitly()
    {
        RunScenario("ST-01", () =>
        {
            DateTime input = new(2026, 7, 10, 12, 0, 0);

            Assert.Throws<KindError>(() => UtcValue.FromDateTime(input));
        });
    }

    [Fact]
    public void ST02_UtcAndLocalClock_MustBeNormalizedBeforeComparison()
    {
        RunScenario("ST-02", () =>
        {
            DateTime utcInput = new(
                2026,
                7,
                10,
                12,
                0,
                0,
                DateTimeKind.Utc);

            DateTime machineLocalInput = new(
                2026,
                7,
                10,
                12,
                0,
                0,
                DateTimeKind.Local);

            UtcValue utc = UtcValue.FromDateTime(utcInput);

            Assert.Throws<KindError>(
                () => LocalValue.FromDateTime(machineLocalInput));

            UtcValue stockholmInstant =
                LocalValue.Create(2026, 7, 10, 12, 0)
                    .InZone(Stockholm)
                    .ToUtc();

            Assert.NotEqual(utc, stockholmInstant);
            Assert.Equal(
                new DateTime(2026, 7, 10, 10, 0, 0, DateTimeKind.Utc),
                stockholmInstant.ToDateTime());
        });
    }

    [Fact]
    public void ST03_ExplicitStockholmZone_ConvertsLocalNoonToTenUtc()
    {
        RunScenario("ST-03", () =>
        {
            DateTime dateTimeInput = new(
                2026,
                7,
                10,
                12,
                0,
                0,
                DateTimeKind.Unspecified);

            LocalValue input =
                LocalValue.FromDateTime(dateTimeInput);

            UtcValue result =
                input.InZone(Stockholm).ToUtc();

            Assert.Equal(
                new DateTime(2026, 7, 10, 10, 0, 0, DateTimeKind.Utc),
                result.ToDateTime());
        });
    }

    [Fact]
    public void ST04_OffsetPlusTwo_ConvertsToTenUtc()
    {
        RunScenario("ST-04", () =>
        {
            DateTimeOffset input = new(
                2026,
                7,
                10,
                12,
                0,
                0,
                TimeSpan.FromHours(2));

            UtcValue result = OffsetValue.FromDateTimeOffset(input).ToUtc();

            Assert.Equal(
                new DateTimeOffset(2026, 7, 10, 10, 0, 0, TimeSpan.Zero),
                result.ToDateTimeOffset());
        });
    }

    [Fact]
    public void ST05_InvalidDstTime_IsRejected()
    {
        RunScenario("ST-05", () =>
        {
            LocalValue input = LocalValue.Create(2026, 3, 29, 2, 30);

            Assert.Throws<InvalidTimeError>(() => input.InZone(Stockholm));
        });
    }

    [Fact]
    public void ST06_AmbiguousDstTime_IsRejected()
    {
        RunScenario("ST-06", () =>
        {
            LocalValue input = LocalValue.Create(2026, 10, 25, 2, 30);

            Assert.Throws<AmbiguousTimeError>(() => input.InZone(Stockholm));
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
