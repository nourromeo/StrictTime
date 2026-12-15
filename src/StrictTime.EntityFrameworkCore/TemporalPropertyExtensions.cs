using System.Text.Json;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using StrictTime.Serialization.SystemTextJson;

namespace StrictTime.EntityFrameworkCore;

public static class TemporalPropertyExtensions
{
    private static readonly JsonSerializerOptions Options = CreateOptions();

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions();
        StrictTimeJson.AddConverters(options);
        return options;
    }

    private static string Encode<T>(T value) => JsonSerializer.Serialize(value, Options);
    private static T Decode<T>(string value) =>
        JsonSerializer.Deserialize<T>(value, Options) is T result
            ? result : throw new JsonException("Stored temporal value cannot be null.");

    private static bool Same<T>(T left, T right) =>
        StringComparer.Ordinal.Equals(Encode(left), Encode(right));

    private static int Hash<T>(T value) => StringComparer.Ordinal.GetHashCode(Encode(value));

    private static PropertyBuilder<T> Configure<T>(PropertyBuilder<T> property)
    {
        ArgumentNullException.ThrowIfNull(property);
        property.HasConversion(
            new ValueConverter<T, string>(value => Encode(value), stored => Decode<T>(stored)),
            new ValueComparer<T>((left, right) => Same(left, right),
                value => Hash(value), value => value));
        property.HasAnnotation(TemporalModelValidation.Annotation, true);
        return property;
    }

    public static PropertyBuilder<UtcDateTime> HasStrictTimeStorage(this PropertyBuilder<UtcDateTime> property) => Configure(property);
    public static PropertyBuilder<LocalDateTime> HasStrictTimeStorage(this PropertyBuilder<LocalDateTime> property) => Configure(property);
    public static PropertyBuilder<OffsetDateTime> HasStrictTimeStorage(this PropertyBuilder<OffsetDateTime> property) => Configure(property);
    public static PropertyBuilder<ZonedDateTime> HasStrictTimeStorage(this PropertyBuilder<ZonedDateTime> property) => Configure(property);
    public static PropertyBuilder<UtcDateTime?> HasStrictTimeStorage(this PropertyBuilder<UtcDateTime?> property) => Configure(property);
    public static PropertyBuilder<LocalDateTime?> HasStrictTimeStorage(this PropertyBuilder<LocalDateTime?> property) => Configure(property);
    public static PropertyBuilder<OffsetDateTime?> HasStrictTimeStorage(this PropertyBuilder<OffsetDateTime?> property) => Configure(property);
}
