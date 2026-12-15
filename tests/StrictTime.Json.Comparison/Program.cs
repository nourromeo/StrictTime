using System.Text.Json;
using System.Text.Json.Nodes;
using NodaTime;
using NodaTime.Serialization.SystemTextJson;
using StrictTime.Serialization.SystemTextJson;
using S = StrictTime;

var strict = new JsonSerializerOptions();
StrictTimeJson.AddConverters(strict);
var noda = new JsonSerializerOptions();
noda.ConfigureForNodaTime(DateTimeZoneProviders.Tzdb);
var sz = TimeZoneInfo.FindSystemTimeZoneById("Europe/Stockholm");
var nz = DateTimeZoneProviders.Tzdb["Europe/Stockholm"];
var local = new NodaTime.LocalDateTime(2026, 10, 25, 2, 30);
var mapping = nz.MapLocal(local);
var pairs = new[] {
    (S.AmbiguousTimeResolution.Earlier, mapping.First()),
    (S.AmbiguousTimeResolution.Later, mapping.Last())
};
foreach (var (resolution, nv) in pairs)
{
    var sv = S.LocalDateTime.Create(2026, 10, 25, 2, 30).InZone(sz, resolution);
    var sj = JsonSerializer.Serialize(sv, strict);
    var nj = JsonSerializer.Serialize(nv, noda);
    var sr = JsonSerializer.Deserialize<S.ZonedDateTime>(sj, strict)!;
    var nr = JsonSerializer.Deserialize<NodaTime.ZonedDateTime>(nj, noda);
    if (!sr.IsSameInstant(sv) || sr.Offset != sv.Offset || sr.TimeZoneId != sv.TimeZoneId ||
        nr.ToInstant() != nv.ToInstant() || nr.Offset != nv.Offset || nr.Zone.Id != nv.Zone.Id)
        throw new Exception("Overlap round trip failed.");
    Console.WriteLine($"Overlap {resolution}: both preserve instant, offset and zone.");
    Console.WriteLine($"StrictTime: {sj}");
    Console.WriteLine($"Noda Time: {nj}");
}

void Observe<T>(string label, string json, JsonSerializerOptions options)
{
    try { JsonSerializer.Deserialize<T>(json, options); Console.WriteLine(label + ": accepted"); }
    catch (JsonException) { Console.WriteLine(label + ": rejected"); }
}
var summer = S.LocalDateTime.Create(2026, 7, 1, 14, 0).InZone(sz);
var strictJson = JsonSerializer.Serialize(summer, strict);
var wrong = JsonNode.Parse(strictJson)!.AsObject();
wrong["offset"] = "+01:00";
wrong["utcInstant"] = "2026-07-01T13:00:00.0000000Z";
Observe<S.ZonedDateTime>("StrictTime wrong zone offset", wrong.ToJsonString(), strict);
var nodaSummer = nz.AtStrictly(new NodaTime.LocalDateTime(2026, 7, 1, 14, 0));
var nodaJson = JsonSerializer.Serialize(nodaSummer, noda);
var text = JsonSerializer.Deserialize<string>(nodaJson)!;
if (!text.Contains("+02", StringComparison.Ordinal))
    throw new Exception("Unexpected Noda Time wire format; inspect fixture.");
Observe<NodaTime.ZonedDateTime>("Noda Time wrong zone offset",
    JsonSerializer.Serialize(text.Replace("+02", "+01", StringComparison.Ordinal)), noda);
wrong = JsonNode.Parse(strictJson)!.AsObject();
wrong["utcInstant"] = "2026-07-01T13:00:00.0000000Z";
Observe<S.ZonedDateTime>("StrictTime inconsistent redundant instant", wrong.ToJsonString(), strict);
Console.WriteLine("Noda Time redundant instant: not applicable to its native wire format.");
Console.WriteLine("TZDB: " + DateTimeZoneProviders.Tzdb.VersionId);
