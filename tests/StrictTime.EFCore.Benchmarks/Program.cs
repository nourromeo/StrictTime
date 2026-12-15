using System.Diagnostics;
using NodaTime;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using StrictTime;
using StrictTime.EntityFrameworkCore;

const int count = 1000;
var start = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
var provider = Environment.GetEnvironmentVariable("STRICTTIME_TEST_PROVIDER") ?? "sqlite";
if (provider is not ("sqlite" or "postgres" or "sqlserver"))
    throw new InvalidOperationException("Unknown benchmark provider.");
var step = provider == "postgres" ? 10L : 1L;
var threshold = start.AddTicks(500 * step);
var samples = new Dictionary<string, List<(double Insert, double Query)>>();
foreach (var mode in new[] { "native", "ticks", "canonical", "noda" }) samples[mode] = [];
for (var iteration = 0; iteration < 6; iteration++)
foreach (var mode in samples.Keys.ToArray().Skip(iteration % 4).Concat(samples.Keys.Take(iteration % 4)))
{
    using var connection = new SqliteConnection("Data Source=:memory:");
    connection.Open();
    var builder = new DbContextOptionsBuilder<BenchContext>();
    var server = Environment.GetEnvironmentVariable("STRICTTIME_TEST_CONNECTION");
    if (provider == "postgres") builder.UseNpgsql(server!);
    else if (provider == "sqlserver") builder.UseSqlServer(server!);
    else builder.UseSqlite(connection);
    var options = builder.Options;
    using var db = new BenchContext(options);
    if (provider != "sqlite")
    {
        var target = db.Database.GetDbConnection();
        if (!StringComparer.Ordinal.Equals(target.Database, "strict_benchmark") ||
            !(target.DataSource == "localhost" || target.DataSource.StartsWith("localhost,", StringComparison.Ordinal) ||
              target.DataSource.StartsWith("tcp://localhost:", StringComparison.Ordinal)))
            throw new InvalidOperationException("Destructive benchmark requires the local strict_benchmark database.");
    }
    db.Database.EnsureDeleted();
    db.Database.EnsureCreated();
    var watch = Stopwatch.StartNew();
    for (var i = 0; i < count; i++)
    {
        var time = start.AddTicks(i * step);
        if (mode == "native") db.Add(new NativeRow { Time = time });
        else if (mode == "ticks") db.Add(new TickRow { Time = UtcDateTime.FromDateTime(time) });
        else if (mode == "noda") db.Add(new NodaRow { Time = Instant.FromDateTimeUtc(time) });
        else db.Add(new TextRow { Time = UtcDateTime.FromDateTime(time) });
    }
    db.SaveChanges();
    var insert = watch.Elapsed.TotalMilliseconds;
    db.ChangeTracker.Clear();
    watch.Restart();
    // Query the actual indexed provider column; materialize through EF converters.
    var table = mode switch { "native" => "NativeRows", "ticks" => "TickRows", "noda" => "NodaRows", _ => "TextRows" };
    string Q(string name) => provider == "sqlserver" ? "[" + name + "]" : "\"" + name + "\"";
    var sql = $"SELECT * FROM {Q(table)} WHERE {Q("Time")} >= {{0}} ORDER BY {Q("Time")}";
    var actual = mode switch
    {
        "native" => db.Set<NativeRow>().FromSqlRaw(sql, threshold).AsNoTracking().ToList().Select(x => x.Time.Ticks).ToArray(),
        "ticks" => db.Set<TickRow>().FromSqlRaw(sql, threshold.Ticks).AsNoTracking().ToList().Select(x => x.Time.ToDateTime().Ticks).ToArray(),
        "noda" => db.Set<NodaRow>().FromSqlRaw(sql, threshold.Ticks - DateTime.UnixEpoch.Ticks).AsNoTracking().ToList().Select(x => x.Time.ToDateTimeUtc().Ticks).ToArray(),
        _ => db.Set<TextRow>().FromSqlRaw(sql, Encode(threshold)).AsNoTracking().ToList().Select(x => x.Time.ToDateTime().Ticks).ToArray()
    };
    var query = watch.Elapsed.TotalMilliseconds;
    if (!actual.SequenceEqual(Enumerable.Range(500, 500).Select(i => start.AddTicks(i * step).Ticks)))
        throw new Exception(mode + ": range or precision mismatch");
    if (iteration > 0) samples[mode].Add((insert, query));
    if (iteration == 5)
    {
        db.Database.OpenConnection();
        using var cmd = db.Database.GetDbConnection().CreateCommand();
        cmd.CommandText = provider switch
        {
            "postgres" => $"SELECT pg_total_relation_size('\"{table}\"')",
            "sqlserver" => $"SELECT SUM(reserved_page_count)*8192 FROM sys.dm_db_partition_stats WHERE object_id=OBJECT_ID('dbo.{table}')",
            _ => "SELECT page_count * page_size FROM pragma_page_count(), pragma_page_size()"
        };
        Console.WriteLine($"STORAGE provider={provider} mode={mode} scope={(provider == "sqlite" ? "whole_database_including_empty_tables" : "table_and_indexes")} bytes={cmd.ExecuteScalar()}");
        cmd.CommandText = provider switch
        {
            "postgres" => $"EXPLAIN SELECT * FROM {Q(table)} ORDER BY {Q("Time")} LIMIT 10",
            "sqlserver" => $"SET SHOWPLAN_TEXT ON",
            _ => $"EXPLAIN QUERY PLAN SELECT * FROM {Q(table)} ORDER BY {Q("Time")} LIMIT 10"
        };
        if (provider == "sqlserver")
        {
            cmd.ExecuteNonQuery();
            cmd.CommandText = $"SELECT TOP 10 * FROM {Q(table)} ORDER BY {Q("Time")}";
        }
        using (var reader = cmd.ExecuteReader())
        {
            do
            {
                while (reader.Read()) Console.WriteLine($"PLAN {provider} {mode}: {reader.GetValue(provider == "sqlite" ? 3 : 0)}");
            } while (reader.NextResult());
        }
        if (provider == "sqlserver") { cmd.CommandText = "SET SHOWPLAN_TEXT OFF"; cmd.ExecuteNonQuery(); }
        db.Database.CloseConnection();
    }
}
foreach (var (mode, values) in samples)
    Console.WriteLine($"{provider} {mode}: rows={count}, matched=500, precision mismatches=0, median insert ms={values.Select(x => x.Insert).Order().ElementAt(2):F3}, median query ms={values.Select(x => x.Query).Order().ElementAt(2):F3}");
static string Encode(DateTime value)
{
    var options = new System.Text.Json.JsonSerializerOptions();
    StrictTime.Serialization.SystemTextJson.StrictTimeJson.AddConverters(options);
    return System.Text.Json.JsonSerializer.Serialize(UtcDateTime.FromDateTime(value), options);
}
sealed class NodaRow { public int Id { get; set; } public Instant Time { get; set; } }
sealed class NativeRow { public int Id { get; set; } public DateTime Time { get; set; } }
sealed class TickRow { public int Id { get; set; } public UtcDateTime Time { get; set; } }
sealed class TextRow { public int Id { get; set; } public UtcDateTime Time { get; set; } }
sealed class BenchContext(DbContextOptions<BenchContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<NodaRow>().ToTable("NodaRows").HasIndex(x => x.Time);
        model.Entity<NodaRow>().Property(x => x.Time).HasConversion(new ValueConverter<Instant, long>(x => x.ToUnixTimeTicks(), x => Instant.FromUnixTimeTicks(x)));
        model.Entity<NativeRow>().ToTable("NativeRows").HasIndex(x => x.Time);
        model.Entity<TickRow>().ToTable("TickRows").HasIndex(x => x.Time);
        model.Entity<TextRow>().ToTable("TextRows").HasIndex(x => x.Time);
        model.Entity<TickRow>().Property(x => x.Time).HasStrictTimeUtcTicks();
        model.Entity<TextRow>().Property(x => x.Time).HasStrictTimeStorage();
    }
}
