using System.Text.Json;
using System.Text.Json.Nodes;
using StrictTime;
using StrictTime.Serialization.SystemTextJson;

var options = new JsonSerializerOptions();
StrictTimeJson.AddConverters(options);
int count = 0;
void Check(bool condition)
{
    if (!condition) throw new Exception("Contract assertion failed: " + count);
    count++;
}
T RoundTrip<T>(T value) => JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(value, options), options)!;
void Reject<T>(string json, JsonSerializerOptions? config = null)
{
    try { JsonSerializer.Deserialize<T>(json, config ?? options); }
    catch (JsonException) { count++; return; }
    throw new Exception("Unexpected acceptance: " + json);
}

foreach (var ticks in new[] { 0L, 638870400000000001L, DateTime.MaxValue.Ticks })
{
    var utc = UtcDateTime.FromDateTime(new DateTime(ticks, DateTimeKind.Utc));
    Check(RoundTrip(utc).ToDateTime().Ticks == ticks);
    var local = LocalDateTime.FromDateTime(new DateTime(ticks, DateTimeKind.Unspecified));
    Check(RoundTrip(local).ToDateTime().Ticks == ticks);
}
foreach (var hours in new[] { -5, 0, 2 })
{
    var original = new DateTimeOffset(2026, 7, 1, 14, 0, 0, TimeSpan.FromHours(hours)).AddTicks(1);
    var restored = RoundTrip(OffsetDateTime.FromDateTimeOffset(original)).ToDateTimeOffset();
    Check(restored.EqualsExact(original));
}
Reject<UtcDateTime>("\"2026-07-01T14:00:00.0000000+00:00\"");
Reject<LocalDateTime>("\"2026-07-01T14:00:00.0000000Z\"");
Reject<OffsetDateTime>("\"2026-07-01T14:00:00.0000000\"");
Reject<UtcDateTime>("\"2026-07-01T14:00:00.00000001Z\"");
Reject<UtcDateTime>("42");

var zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Stockholm");
var overlap = LocalDateTime.Create(2026, 10, 25, 2, 30);
foreach (var resolution in new[] { AmbiguousTimeResolution.Earlier, AmbiguousTimeResolution.Later })
{
    var original = overlap.InZone(zone, resolution);
    var restored = RoundTrip(original);
    Check(restored.TimeZoneId == original.TimeZoneId &&
          restored.Offset == original.Offset && restored.IsSameInstant(original));
}
var summer = LocalDateTime.Create(2026, 7, 1, 14, 0).InZone(zone);
var json = JsonSerializer.Serialize(summer, options);
var wrongOffset = JsonNode.Parse(json)!.AsObject();
wrongOffset["offset"] = "+01:00";
Reject<ZonedDateTime>(wrongOffset.ToJsonString());
// Keep the local/offset/instant tuple internally consistent to exercise zone validation.
wrongOffset["utcInstant"] = "2026-07-01T13:00:00.0000000Z";
Reject<ZonedDateTime>(wrongOffset.ToJsonString());
Reject<ZonedDateTime>(json.Replace("Europe/Stockholm", "Invalid/Zone"));
Reject<ZonedDateTime>(json.Replace("\"schemaVersion\":1", "\"schemaVersion\":2"));
Reject<ZonedDateTime>(json.Replace("\"schemaVersion\":1", "\"schemaVersion\":1,\"schemaVersion\":1"));
Reject<ZonedDateTime>("""{"schemaVersion":1,"localDateTime":"2026-03-29T02:30:00.0000000","zoneId":"Europe/Stockholm","offset":"+01:00","utcInstant":"2026-03-29T01:30:00.0000000Z"}""");

var a = TimeZoneInfo.CreateCustomTimeZone("Synthetic", TimeSpan.FromHours(2), "Synthetic", "Synthetic");
var b = TimeZoneInfo.CreateCustomTimeZone("Synthetic", TimeSpan.FromHours(3), "Synthetic", "Synthetic");
var driftOptions = new JsonSerializerOptions();
StrictTimeJson.AddConverters(driftOptions, _ => b);
var stored = JsonSerializer.Serialize(LocalDateTime.Create(2026, 7, 1, 14, 0).InZone(a), options);
Reject<ZonedDateTime>(stored, driftOptions);

// Boundary shape and environment invariance.
foreach (var field in new[] { "localDateTime", "zoneId", "offset", "utcInstant", "schemaVersion" })
{
    var missing = JsonNode.Parse(json)!.AsObject();
    missing.Remove(field);
    Reject<ZonedDateTime>(missing.ToJsonString());
}
var unexpected = JsonNode.Parse(json)!.AsObject();
unexpected["extra"] = true;
Reject<ZonedDateTime>(unexpected.ToJsonString());
Reject<UtcDateTime>("null");
Reject<LocalDateTime>("[]");
Reject<OffsetDateTime>("{}");
Reject<OffsetDateTime>("\"2026-07-01T14:00:00.0000000+15:00\"");
Check(JsonSerializer.Deserialize<UtcDateTime?>("null", options) is null);
var previousCulture = System.Globalization.CultureInfo.CurrentCulture;
try
{
    foreach (var culture in new[] { "sv-SE", "ar-SA", "th-TH" })
    {
        System.Globalization.CultureInfo.CurrentCulture = new(culture);
        Check(JsonSerializer.Serialize(summer, options) == json);
        Check(RoundTrip(summer).IsSameInstant(summer));
    }
}
finally { System.Globalization.CultureInfo.CurrentCulture = previousCulture; }
var sameRules = new JsonSerializerOptions();
StrictTimeJson.AddConverters(sameRules, _ => a);
Check(JsonSerializer.Deserialize<ZonedDateTime>(stored, sameRules)!.Offset == TimeSpan.FromHours(2));

Console.WriteLine($"Passed {count} contract assertions.");
