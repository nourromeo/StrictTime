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
var options = builder.Options;
Console.WriteLine("Provider: " + provider);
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
    db.Database.EnsureCreated();
    db.Rows.Add(new TemporalRow { Utc = utc, Local = local, Offset = offset, Zoned = zoned });
    db.SaveChanges();
}
using (var db = new TemporalContext(options))
{
    var row = db.Rows.Single();
    Check(row.Utc.ToDateTime().Ticks == utc.ToDateTime().Ticks, "UTC ticks");
    Check(row.Local.ToDateTime().Ticks == local.ToDateTime().Ticks, "Local ticks");
    Check(row.Offset.ToDateTimeOffset().EqualsExact(offset.ToDateTimeOffset()), "Offset representation");
    Check(row.Zoned.IsSameInstant(zoned) && row.Zoned.TimeZoneId == zoned.TimeZoneId && row.Zoned.Offset == zoned.Offset, "Zoned representation");
    Check(row.OptionalUtc is null, "Nullable UTC");
    row.OptionalUtc = utc;
    row.Offset = OffsetDateTime.FromDateTimeOffset(offset.ToDateTimeOffset().ToOffset(TimeSpan.FromHours(1)));
    db.ChangeTracker.DetectChanges();
    Check(db.Entry(row).Property(x => x.Offset).IsModified, "Same instant different offset tracked");
    db.SaveChanges();
}
using (var db = new TemporalContext(options))
{
    var row = db.Rows.Single();
    Check(row.OptionalUtc?.ToDateTime() == utc.ToDateTime(), "Nullable UTC populated");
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
}
sealed class TemporalContext(DbContextOptions<TemporalContext> options) : DbContext(options)
{
    public DbSet<TemporalRow> Rows => Set<TemporalRow>();
    protected override void OnModelCreating(ModelBuilder model)
    {
        var row = model.Entity<TemporalRow>();
        row.Property(x => x.Utc).HasStrictTimeStorage();
        row.Property(x => x.Local).HasStrictTimeStorage();
        row.Property(x => x.Offset).HasStrictTimeStorage();
        row.Property(x => x.Zoned).HasStrictTimeStorage();
        row.Property(x => x.OptionalUtc).HasStrictTimeStorage();
    }
}
