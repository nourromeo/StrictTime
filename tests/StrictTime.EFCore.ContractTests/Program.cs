using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using StrictTime;
using StrictTime.EntityFrameworkCore;

using var connection = new SqliteConnection("Data Source=:memory:");
connection.Open();
var provider = Environment.GetEnvironmentVariable("STRICTTIME_TEST_PROVIDER") ?? "sqlite";
var builder = new DbContextOptionsBuilder<TemporalContext>();
var serverConnection = Environment.GetEnvironmentVariable("STRICTTIME_TEST_CONNECTION");
switch (provider)
{
    case "sqlite": builder.UseSqlite(connection); break;
    case "postgres": builder.UseNpgsql(serverConnection ?? throw new Exception("Missing test connection")); break;
    case "sqlserver": builder.UseSqlServer(serverConnection ?? throw new Exception("Missing test connection")); break;
    default: throw new Exception("Unknown test provider");
}
builder.ReplaceService<Microsoft.EntityFrameworkCore.Infrastructure.IModelCacheKeyFactory, TemporalModelCacheKeyFactory>();
var options = builder.Options;
Console.WriteLine("Provider: " + provider);
foreach (var mode in new[] { "short", "short-offset", "precision", "bounded-zone", "nonunicode-zone" })
{
    using var invalid = new InvalidTemporalContext(mode);
    try { invalid.Model.ValidateStrictTimeStorage(); }
    catch (InvalidOperationException ex) when (ex.Message.Contains("StrictTime") || ex.Message.Contains("temporal") || ex.Message.Contains("zoned storage"))
    {
        Console.WriteLine("PASS: Invalid model rejected: " + mode);
        continue;
    }
    throw new Exception("Invalid model accepted: " + mode);
}
var zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Stockholm");
var utc = UtcDateTime.FromDateTime(new DateTime(2026, 10, 25, 0, 30, 0, DateTimeKind.Utc).AddTicks(1));
var local = LocalDateTime.FromDateTime(new DateTime(2026, 10, 25, 2, 30, 0).AddTicks(1));
var offset = OffsetDateTime.FromDateTimeOffset(new DateTimeOffset(2026, 10, 25, 2, 30, 0, TimeSpan.FromHours(2)).AddTicks(1));
var zoned = utc.InZone(zone);
void Check(bool condition, string label)
{
    if (!condition) throw new Exception(label);
    Console.WriteLine("PASS: " + label);
}
using (var db = new TemporalContext(options))
{
    db.Model.ValidateStrictTimeStorage();
    db.Database.EnsureCreated();
    NativePrecisionProbe.Run(db, provider);
    if (provider == "postgres") NodaNativeProbe.Run(serverConnection!);
    db.Set<StructuredRow>().AddRange(
        new StructuredRow { UtcTicks = utc.ToDateTime().Ticks, Zoned = TemporalZonedColumns.FromValue(zoned), Offset = TemporalOffsetColumns.FromValue(offset) },
        new StructuredRow { UtcTicks = utc.ToDateTime().Ticks + 1, Zoned = TemporalZonedColumns.FromValue(UtcDateTime.FromDateTime(utc.ToDateTime().AddTicks(1)).InZone(zone)), Offset = TemporalOffsetColumns.FromValue(OffsetDateTime.FromDateTimeOffset(offset.ToDateTimeOffset().AddTicks(1))) });
    db.Rows.Add(new TemporalRow { Utc = utc, Local = local, Offset = offset, Zoned = zoned, LocalTicks = local });
    db.SaveChanges();
}
using (var db = new TemporalContext(options))
{
    var threshold = utc.ToDateTime().Ticks;
    var query = db.Set<StructuredRow>().Where(x => x.Zoned.UtcTicks >= threshold).OrderBy(x => x.Zoned.UtcTicks);
    Console.WriteLine(query.ToQueryString());
    var structured = query.ToList();
    Check(structured.Count == 2 && structured[1].Zoned.UtcTicks == threshold + 1, "Structured server range and ordering");
    Check(structured[0].Zoned.ToValue().IsSameInstant(zoned), "Structured zoned round trip");
    Check(structured[0].Offset.ToValue().ToDateTimeOffset().EqualsExact(offset.ToDateTimeOffset()), "Structured offset round trip");
    try
    {
        _ = (structured[0].Zoned with { OffsetMinutes = 0 }).ToValue();
        throw new Exception("Inconsistent structured zone accepted");
    }
    catch (InvalidOperationException) { Console.WriteLine("PASS: Inconsistent structured zone rejected"); }
    var row = db.Rows.Single();
    Check(row.Utc.ToDateTime().Ticks == utc.ToDateTime().Ticks, "UTC ticks");
    Check(row.Local.ToDateTime().Ticks == local.ToDateTime().Ticks, "Local ticks");
    Check(row.Offset.ToDateTimeOffset().EqualsExact(offset.ToDateTimeOffset()), "Offset representation");
    Check(row.Zoned.IsSameInstant(zoned) && row.Zoned.TimeZoneId == zoned.TimeZoneId && row.Zoned.Offset == zoned.Offset, "Zoned representation");
    Check(row.OptionalUtc is null, "Nullable UTC");
    Check(row.OptionalLocal is null && row.OptionalOffset is null, "Nullable local and offset");
    Check(row.LocalTicks.ToDateTime() == local.ToDateTime(), "Local ticks mapping");
    row.OptionalUtc = utc;
    row.OptionalLocal = LocalDateTime.FromDateTime(DateTime.MaxValue);
    row.OptionalOffset = OffsetDateTime.FromDateTimeOffset(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.FromMinutes(345)).AddTicks(1));
    row.Offset = OffsetDateTime.FromDateTimeOffset(offset.ToDateTimeOffset().ToOffset(TimeSpan.FromHours(1)));
    db.ChangeTracker.DetectChanges();
    Check(db.Entry(row).Property(x => x.Offset).IsModified, "Same instant different offset tracked");
    db.SaveChanges();
}
using (var db = new TemporalContext(options))
{
    var row = db.Rows.Single();
    Check(row.OptionalUtc?.ToDateTime() == utc.ToDateTime(), "Nullable UTC populated");
    Check(row.OptionalLocal?.ToDateTime() == DateTime.MaxValue, "Nullable local maximum");
    Check(row.OptionalOffset?.ToDateTimeOffset().EqualsExact(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.FromMinutes(345)).AddTicks(1)) == true, "Nullable non-hour offset");
    Check(row.Offset.ToDateTimeOffset().Offset == TimeSpan.FromHours(1), "Changed offset persisted");
    var sql = provider == "postgres" ? "UPDATE \"Rows\" SET \"Zoned\" = {0}" : "UPDATE Rows SET Zoned = {0}";
    db.Database.ExecuteSqlRaw(sql, "{}");
}
using (var db = new TemporalContext(options))
{
    try { _ = db.Rows.AsNoTracking().Single(); }
    catch (Exception ex) when (ContainsJsonException(ex))
    {
        Console.WriteLine("PASS: Corrupted stored zoned value rejected");
        return;
    }
    throw new Exception("Corrupted stored zoned value accepted");
}
static bool ContainsJsonException(Exception ex) =>
    ex is System.Text.Json.JsonException || (ex.InnerException is not null && ContainsJsonException(ex.InnerException));

sealed class TemporalRow
{
    public int Id { get; set; }
    public UtcDateTime Utc { get; set; }
    public LocalDateTime Local { get; set; }
    public OffsetDateTime Offset { get; set; }
    public ZonedDateTime Zoned { get; set; } = null!;
    public UtcDateTime? OptionalUtc { get; set; }
    public LocalDateTime? OptionalLocal { get; set; }
    public OffsetDateTime? OptionalOffset { get; set; }
    public LocalDateTime LocalTicks { get; set; }
}
sealed class TemporalContext(DbContextOptions<TemporalContext> options) : DbContext(options)
{
    public DbSet<TemporalRow> Rows => Set<TemporalRow>();
    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<NativePrecisionRow>().Property(x => x.Exact).HasStrictTimeUtcTicks();
        var structured = model.Entity<StructuredRow>();
        structured.ComplexProperty(x => x.Zoned);
        structured.ComplexProperty(x => x.Offset);
        structured.HasIndex(x => x.UtcTicks);
        var row = model.Entity<TemporalRow>();
        row.Property(x => x.Utc).HasStrictTimeStorage();
        row.Property(x => x.Local).HasStrictTimeStorage();
        row.Property(x => x.Offset).HasStrictTimeStorage();
        row.Property(x => x.Zoned).HasStrictTimeStorage();
        row.Property(x => x.OptionalUtc).HasStrictTimeStorage();
        row.Property(x => x.OptionalLocal).HasStrictTimeStorage();
        row.Property(x => x.OptionalOffset).HasStrictTimeStorage();
        row.Property(x => x.LocalTicks).HasStrictTimeLocalTicks();
    }
}

sealed class InvalidTemporalContext(string mode) : DbContext(new DbContextOptionsBuilder().UseSqlite("Data Source=:memory:").ReplaceService<Microsoft.EntityFrameworkCore.Infrastructure.IModelCacheKeyFactory, TemporalModelCacheKeyFactory>().Options)
{
    public string Mode => mode;
    protected override void OnModelCreating(ModelBuilder model)
    {
        var row = model.Entity<TemporalRow>();
        row.Ignore(x => x.Local);
        if (mode != "short-offset") row.Ignore(x => x.Offset);
        row.Ignore(x => x.OptionalUtc);
        row.Ignore(x => x.OptionalLocal);
        row.Ignore(x => x.OptionalOffset);
        row.Ignore(x => x.LocalTicks);
        var utc = row.Property(x => x.Utc).HasStrictTimeStorage();
        var zoned = row.Property(x => x.Zoned).HasStrictTimeStorage();
        switch (mode)
        {
            case "short": utc.HasMaxLength(10); break;
            case "short-offset": row.Property(x => x.Offset).HasStrictTimeStorage().HasMaxLength(35); break;
            case "precision": utc.HasPrecision(3); break;
            case "bounded-zone": zoned.HasMaxLength(100); break;
            case "nonunicode-zone": zoned.IsUnicode(false); break;
        }
    }
}
sealed class TemporalModelCacheKeyFactory : Microsoft.EntityFrameworkCore.Infrastructure.IModelCacheKeyFactory
{
    public object Create(DbContext context, bool designTime) =>
        (context.GetType(), context is InvalidTemporalContext invalid ? invalid.Mode : "", designTime);
}

sealed class StructuredRow
{
    public int Id { get; set; }
    public long UtcTicks { get; set; }
    public TemporalZonedColumns Zoned { get; set; } = null!;
    public TemporalOffsetColumns Offset { get; set; } = null!;
}
