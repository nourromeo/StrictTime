using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace StrictTime.Serialization.SystemTextJson;

public static class StrictTimeJson
{
    private const string LocalFormat = "yyyy-MM-dd'T'HH:mm:ss.fffffff";
    private const string UtcFormat = LocalFormat + "'Z'";
    private const string OffsetFormat = LocalFormat + "zzz";
    private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

    public static void AddConverters(JsonSerializerOptions options,
        Func<string, TimeZoneInfo>? resolveZone = null)
    {
        ArgumentNullException.ThrowIfNull(options);
        options.Converters.Add(new Scalar<UtcDateTime>(
            ParseUtc, v => v.ToDateTime().ToString(UtcFormat, Culture)));
        options.Converters.Add(new Scalar<LocalDateTime>(
            ParseLocal, v => v.ToDateTime().ToString(LocalFormat, Culture)));
        options.Converters.Add(new Scalar<OffsetDateTime>(
            s => OffsetDateTime.FromDateTimeOffset(ParseOffset(s)),
            v => v.ToDateTimeOffset().ToString(OffsetFormat, Culture)));
        options.Converters.Add(new Zoned(resolveZone ?? TimeZoneInfo.FindSystemTimeZoneById));
    }

    private static UtcDateTime ParseUtc(string s)
    {
        if (!DateTime.TryParseExact(s, UtcFormat, Culture,
            DateTimeStyles.None, out var value))
            throw new JsonException("Expected canonical UTC timestamp.");
        return UtcDateTime.FromDateTime(DateTime.SpecifyKind(value, DateTimeKind.Utc));
    }

    private static LocalDateTime ParseLocal(string s)
    {
        if (!DateTime.TryParseExact(s, LocalFormat, Culture,
            DateTimeStyles.None, out var value))
            throw new JsonException("Expected canonical local timestamp without offset.");
        return LocalDateTime.FromDateTime(value);
    }

    private static DateTimeOffset ParseOffset(string s)
    {
        if (!DateTimeOffset.TryParseExact(s, OffsetFormat, Culture,
            DateTimeStyles.None, out var value) ||
            value.ToString(OffsetFormat, Culture) != s)
            throw new JsonException("Expected canonical timestamp with numeric offset.");
        return value;
    }

    private sealed class Scalar<T>(Func<string, T> parse, Func<T, string> format)
        : JsonConverter<T>
    {
        public override T Read(ref Utf8JsonReader reader, Type typeToConvert,
            JsonSerializerOptions options)
        {
            if (reader.TokenType != JsonTokenType.String)
                throw new JsonException("Expected temporal string.");
            return parse(reader.GetString()!);
        }

        public override void Write(Utf8JsonWriter writer, T value,
            JsonSerializerOptions options) => writer.WriteStringValue(format(value));
    }

    private sealed class Zoned(Func<string, TimeZoneInfo> resolveZone)
        : JsonConverter<ZonedDateTime>
    {
        public override ZonedDateTime Read(ref Utf8JsonReader reader, Type typeToConvert,
            JsonSerializerOptions options)
        {
            using var document = JsonDocument.ParseValue(ref reader);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
                throw new JsonException("Expected zoned temporal object.");
            var fields = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
            foreach (var field in root.EnumerateObject())
                if (!fields.TryAdd(field.Name, field.Value))
                    throw new JsonException("Duplicate temporal field.");
            if (fields.Count != 5 || !fields.TryGetValue("schemaVersion", out var version)
                || version.ValueKind != JsonValueKind.Number
                || !version.TryGetInt32(out var v) || v != 1)
                throw new JsonException("Unsupported temporal schema.");

            string Required(string name) =>
                fields.TryGetValue(name, out var field) && field.ValueKind == JsonValueKind.String
                    ? field.GetString()! : throw new JsonException("Missing or invalid " + name);

            var localText = Required("localDateTime");
            var local = ParseLocal(localText);
            var zoneId = Required("zoneId");
            var offsetText = Required("offset");
            var instant = ParseUtc(Required("utcInstant"));
            var supplied = ParseOffset(localText + offsetText);
            if (supplied.UtcDateTime != instant.ToDateTime())
                throw new JsonException("Temporal tuple has inconsistent instant.");
            try
            {
                var zone = resolveZone(zoneId);
                if (zone is null || zone.Id != zoneId)
                    throw new JsonException("Zone identifier was not preserved.");
                var result = instant.InZone(zone);
                if (zone.IsInvalidTime(local.ToDateTime()) ||
                    result.LocalDateTime.ToDateTime() != local.ToDateTime() ||
                    result.Offset != supplied.Offset ||
                    result.ToOffsetDateTime().ToDateTimeOffset().UtcDateTime != instant.ToDateTime())
                    throw new JsonException("Temporal tuple conflicts with selected zone rules.");
                return result;
            }
            catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException or ArgumentException)
            {
                throw new JsonException("Invalid temporal zone or range.", ex);
            }
        }

        public override void Write(Utf8JsonWriter writer, ZonedDateTime value,
            JsonSerializerOptions options)
        {
            var offset = value.ToOffsetDateTime().ToDateTimeOffset();
            if (offset.UtcDateTime != value.ToUtc().ToDateTime() ||
                offset.DateTime != value.LocalDateTime.ToDateTime())
                throw new JsonException("Zoned value cannot be represented losslessly.");
            writer.WriteStartObject();
            writer.WriteNumber("schemaVersion", 1);
            writer.WriteString("localDateTime", value.LocalDateTime.ToDateTime().ToString(LocalFormat, Culture));
            writer.WriteString("zoneId", value.TimeZoneId);
            writer.WriteString("offset", offset.ToString("zzz", Culture));
            writer.WriteString("utcInstant", value.ToUtc().ToDateTime().ToString(UtcFormat, Culture));
            writer.WriteEndObject();
        }
    }
}
