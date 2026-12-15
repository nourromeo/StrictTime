using System.Diagnostics;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using StrictTime;
using StrictTime.EntityFrameworkCore;

const int count = 1000;
var start = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
var threshold = start.AddTicks(500);
var samples = new Dictionary<string, List<(double Insert, double Query)>>();
foreach (var mode in new[] { "native", "ticks", "canonical" }) samples[mode] = [];
for (var iteration = 0; iteration < 6; iteration++)
foreach (var mode in samples.Keys.ToArray().Skip(iteration % 3).Concat(samples.Keys.Take(iteration % 3)))
{
    using var connection = new SqliteConnection("Data Source=:memory:");
    connection.Open();
    var options = new DbContextOptionsBuilder<BenchContext>().UseSqlite(connection).Options;
    using var db = new BenchContext(options);
    db.Database.EnsureCreated();
    var watch = Stopwatch.StartNew();
    for (var i = 0; i < count; i++)
    {
        var time = start.AddTicks(i);
        if (mode == "native") db.Add(new NativeRow { Time = time });
        else if (mode == "ticks") db.Add(new TickRow { Time = UtcDateTime.FromDateTime(time) });
        else db.Add(new TextRow { Time = UtcDateTime.FromDateTime(time) });
    }
    db.SaveChanges();
    var insert = watch.Elapsed.TotalMilliseconds;
    db.ChangeTracker.Clear();
    watch.Restart();
    // Query the actual indexed provider column; materialize through EF converters.
    var actual = mode switch
    {
        "native" => db.Set<NativeRow>().FromSqlInterpolated($"SELECT * FROM NativeRows WHERE Time >= {threshold} ORDER BY Time").AsNoTracking().ToList().Select(x => x.Time.Ticks).ToArray(),
        "ticks" => db.Set<TickRow>().FromSqlInterpolated($"SELECT * FROM TickRows WHERE Time >= {threshold.Ticks} ORDER BY Time").AsNoTracking().ToList().Select(x => x.Time.ToDateTime().Ticks).ToArray(),
        _ => db.Set<TextRow>().FromSqlInterpolated($"SELECT * FROM TextRows WHERE Time >= {Encode(threshold)} ORDER BY Time").AsNoTracking().ToList().Select(x => x.Time.ToDateTime().Ticks).ToArray()
    };
    var query = watch.Elapsed.TotalMilliseconds;
    if (!actual.SequenceEqual(Enumerable.Range(500, 500).Select(i => start.AddTicks(i).Ticks)))
        throw new Exception(mode + ": range or precision mismatch");
    if (iteration > 0) samples[mode].Add((insert, query));
}
foreach (var (mode, values) in samples)
    Console.WriteLine($"{mode}: rows={count}, matched=500, precision mismatches=0, median insert ms={values.Select(x => x.Insert).Order().ElementAt(2):F3}, median query ms={values.Select(x => x.Query).Order().ElementAt(2):F3}");
static string Encode(DateTime value)
{
    var options = new System.Text.Json.JsonSerializerOptions();
    StrictTime.Serialization.SystemTextJson.StrictTimeJson.AddConverters(options);
    return System.Text.Json.JsonSerializer.Serialize(UtcDateTime.FromDateTime(value), options);
}
sealed class NativeRow { public int Id { get; set; } public DateTime Time { get; set; } }
sealed class TickRow { public int Id { get; set; } public UtcDateTime Time { get; set; } }
sealed class TextRow { public int Id { get; set; } public UtcDateTime Time { get; set; } }
sealed class BenchContext(DbContextOptions<BenchContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<NativeRow>().ToTable("NativeRows").HasIndex(x => x.Time);
        model.Entity<TickRow>().ToTable("TickRows").HasIndex(x => x.Time);
        model.Entity<TextRow>().ToTable("TextRows").HasIndex(x => x.Time);
        model.Entity<TickRow>().Property(x => x.Time).HasStrictTimeUtcTicks();
        model.Entity<TextRow>().Property(x => x.Time).HasStrictTimeStorage();
    }
}
