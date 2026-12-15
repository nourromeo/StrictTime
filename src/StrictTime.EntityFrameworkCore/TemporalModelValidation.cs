using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace StrictTime.EntityFrameworkCore;

public static class TemporalModelValidation
{
    internal const string Annotation = "StrictTime:CanonicalText";

    public static void ValidateStrictTimeStorage(this IModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        foreach (var entity in model.GetEntityTypes())
        foreach (var property in entity.GetProperties())
        {
            if (property.FindAnnotation(Annotation)?.Value is not true) continue;
            var type = Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType;
            var converter = property.GetTypeMapping().Converter;
            var minimum = type == typeof(UtcDateTime) ? 30 :
                type == typeof(LocalDateTime) ? 29 :
                // JSON quotes and the default encoder's escaped positive offset sign (\\u002B).
                type == typeof(OffsetDateTime) ? 40 : 0;
            var length = property.GetMaxLength();
            var name = entity.Name + "." + property.Name;
            if (converter?.ProviderClrType != typeof(string))
                throw new InvalidOperationException(name + ": StrictTime requires a string provider mapping.");
            if (length.HasValue && (minimum == 0 || length.Value < minimum))
                throw new InvalidOperationException(name + ": configured maximum length cannot guarantee lossless temporal storage.");
            if (property.GetPrecision().HasValue || property.GetScale().HasValue)
                throw new InvalidOperationException(name + ": numeric precision/scale is incompatible with canonical temporal text.");
            if (property.IsUnicode() == false && type == typeof(ZonedDateTime))
                throw new InvalidOperationException(name + ": zoned storage requires Unicode-capable text.");
        }
    }
}
