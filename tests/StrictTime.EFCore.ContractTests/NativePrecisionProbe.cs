using Microsoft.EntityFrameworkCore;
using StrictTime;
using StrictTime.EntityFrameworkCore;

internal static class NativePrecisionProbe
{
    public static void Run(DbContext db, string provider)
    {
        var start = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var expected = Enumerable.Range(0, 20).Select(i => start.AddTicks(i)).ToArray();
        db.Set<NativePrecisionRow>().AddRange(expected.Select(x => new NativePrecisionRow
        {
            Native = x, Exact = UtcDateTime.FromDateTime(x)
        }));
        db.SaveChanges();
        db.ChangeTracker.Clear();
        var rows = db.Set<NativePrecisionRow>().AsNoTracking().OrderBy(x => x.Id).ToArray();
        if (rows.Length != expected.Length) throw new Exception("Precision probe row count mismatch");
        var nativeLoss = 0;
        var exactLoss = 0;
        for (var i = 0; i < rows.Length; i++)
        {
            if (rows[i].Native.Ticks != expected[i].Ticks) nativeLoss++;
            if (rows[i].Exact.ToDateTime().Ticks != expected[i].Ticks) exactLoss++;
        }
        Console.WriteLine($"PRECISION provider={provider} samples={expected.Length} native_mismatches={nativeLoss} stricttime_mismatches={exactLoss}");
        if (exactLoss != 0) throw new Exception("StrictTime tick storage lost precision");
    }
}
internal sealed class NativePrecisionRow
{
    public int Id { get; set; }
    public DateTime Native { get; set; }
    public UtcDateTime Exact { get; set; }
}
