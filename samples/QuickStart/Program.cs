using StrictTime;
var zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Stockholm");
var start = LocalDateTime.Create(2026, 3, 28, 12, 0).InZone(zone);
if (start.AddDuration(TimeSpan.FromHours(24)).LocalDateTime.ToDateTime().Hour != 13 ||
    start.AddCalendarDays(1).LocalDateTime.ToDateTime().Hour != 12)
    throw new Exception("Unexpected temporal arithmetic");
Console.WriteLine("NuGet smoke test passed.");
