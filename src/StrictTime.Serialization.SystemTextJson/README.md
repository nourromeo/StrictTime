# StrictTime.Serialization.SystemTextJson

Experimental integration for .NET 10. Not yet released.

```csharp
using System.Text.Json;
using StrictTime;
using StrictTime.Serialization.SystemTextJson;

var options = new JsonSerializerOptions();
StrictTimeJson.AddConverters(options);
var zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Stockholm");
var value = LocalDateTime.Create(2026, 7, 1, 14, 0).InZone(zone);
var json = JsonSerializer.Serialize(value, options);
var restored = JsonSerializer.Deserialize<ZonedDateTime>(json, options);
```

Register once before using the options. An optional explicit zone resolver supports custom zone rules. The resolver must return the exact requested identifier.

Canonical wire format uses seven fractional digits; UTC requires Z, local has no offset, offset values require a numeric offset. Zoned values carry schemaVersion, localDateTime, zoneId, offset and utcInstant. The converter rejects inconsistent tuples, unknown zones and unsupported schemas. JSON escaping of plus signs is equivalent to literal plus signs.

A rule mismatch is not proof of a historical rule change: corruption or differing configuration may also cause it. No portable zone-rule version is recorded. Null handling follows System.Text.Json conventions. This is not a general-purpose ISO parser. No claim of superiority over Noda Time is made before comparative tests.

Run the contract suite:
```sh
dotnet run --project tests/StrictTime.Json.ContractTests -c Release
```
