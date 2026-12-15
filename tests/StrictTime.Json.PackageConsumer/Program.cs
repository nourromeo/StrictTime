using System.Text.Json;
using StrictTime;
using StrictTime.Serialization.SystemTextJson;

var options = new JsonSerializerOptions();
StrictTimeJson.AddConverters(options);
T RoundTrip<T>(T value) => JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(value, options), options)!;
var utc = UtcDateTime.FromDateTime(new DateTime(2026, 7, 1, 12, 0, 0, DateTimeKind.Utc).AddTicks(1));
var local = LocalDateTime.Create(2026, 7, 1, 14, 0);
var offset = OffsetDateTime.FromDateTimeOffset(new DateTimeOffset(2026, 7, 1, 14, 0, 0, TimeSpan.FromHours(2)).AddTicks(1));
var zoned = utc.InZone(TimeZoneInfo.FindSystemTimeZoneById("Europe/Stockholm"));
var restored = RoundTrip(zoned);
if (RoundTrip(utc).ToDateTime() != utc.ToDateTime() ||
    RoundTrip(local).ToDateTime() != local.ToDateTime() ||
    !RoundTrip(offset).ToDateTimeOffset().EqualsExact(offset.ToDateTimeOffset()) ||
    !restored.IsSameInstant(zoned) || restored.Offset != zoned.Offset || restored.TimeZoneId != zoned.TimeZoneId)
    throw new Exception("Packed consumer round trip failed.");
try
{
    JsonSerializer.Deserialize<UtcDateTime>("\"2026-07-01T12:00:00.0000000\"", options);
    throw new Exception("Packed consumer accepted missing UTC designator.");
}
catch (JsonException) { }
Console.WriteLine("NuGet-only consumer passed all four temporal round trips and rejection check.");
