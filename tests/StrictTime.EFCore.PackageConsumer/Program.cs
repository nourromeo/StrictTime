using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using StrictTime;
using StrictTime.EntityFrameworkCore;

using var connection = new SqliteConnection("Data Source=:memory:");
connection.Open();
var options = new DbContextOptionsBuilder<ConsumerContext>().UseSqlite(connection).Options;
var utc = UtcDateTime.FromDateTime(new DateTime(2026, 10, 25, 0, 30, 0, DateTimeKind.Utc).AddTicks(1));
var zoned = utc.InZone(TimeZoneInfo.FindSystemTimeZoneById("Europe/Stockholm"));
var offset = OffsetDateTime.FromDateTimeOffset(utc.ToDateTimeOffset().ToOffset(TimeSpan.FromHours(2)));
using (var db = new ConsumerContext(options))
{
    db.Model.ValidateStrictTimeStorage();
    db.Database.EnsureCreated();
    db.Rows.Add(new Row { Utc = utc, Local = zoned.LocalDateTime, Offset = offset, Zoned = zoned, Ticks = utc });
    db.SaveChanges();
}
using (var db = new ConsumerContext(options))
{
    var row = db.Rows.Single();
    if (row.Utc.ToDateTime() != utc.ToDateTime() ||
        row.Ticks.ToDateTime() != utc.ToDateTime() ||
        row.Local.ToDateTime() != zoned.LocalDateTime.ToDateTime() ||
        !row.Offset.ToDateTimeOffset().EqualsExact(offset.ToDateTimeOffset()) ||
        !row.Zoned.IsSameInstant(zoned) || row.Zoned.TimeZoneId != zoned.TimeZoneId || row.Zoned.Offset != zoned.Offset)
        throw new Exception("Packaged EF mapping round trip failed");
}
Console.WriteLine("PASS: independent NuGet EF consumer round trip");
sealed class Row
{
    public int Id { get; set; }
    public UtcDateTime Utc { get; set; }
    public UtcDateTime Ticks { get; set; }
    public LocalDateTime Local { get; set; }
    public OffsetDateTime Offset { get; set; }
    public ZonedDateTime Zoned { get; set; } = null!;
}
sealed class ConsumerContext(DbContextOptions<ConsumerContext> options) : DbContext(options)
{
    public DbSet<Row> Rows => Set<Row>();
    protected override void OnModelCreating(ModelBuilder model)
    {
        var row = model.Entity<Row>();
        row.Property(x => x.Utc).HasStrictTimeStorage().HasMaxLength(30);
        row.Property(x => x.Local).HasStrictTimeStorage().HasMaxLength(29);
        row.Property(x => x.Offset).HasStrictTimeStorage().HasMaxLength(40);
        row.Property(x => x.Zoned).HasStrictTimeStorage();
        row.Property(x => x.Ticks).HasStrictTimeUtcTicks();
    }
}
