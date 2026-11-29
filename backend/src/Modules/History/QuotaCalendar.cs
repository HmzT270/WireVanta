using WireVanta.Abstractions;

namespace WireVanta.Modules.History;

public static class QuotaCalendar
{
    public static QuotaPeriod? Compute(QuotaPolicy policy, DateTimeOffset now)
    {
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(policy.TimeZone);
        if (policy.Schedule == "custom")
        {
            var utcMs = now.ToUnixTimeMilliseconds();
            return utcMs >= policy.CustomStartUtcMs && utcMs < policy.CustomEndUtcMs
                ? new QuotaPeriod(policy.CustomStartUtcMs, policy.CustomEndUtcMs, policy.LimitBytes, policy.TimeZone)
                : null;
        }

        var date = TimeZoneInfo.ConvertTime(now, timeZone).Date;
        var (start, end) = policy.Schedule switch
        {
            "daily" => (date, date.AddDays(1)),
            "weekly" => Week(date),
            "monthly" => Month(date, policy.BillDay),
            _ => throw new ArgumentException("Unsupported quota schedule.", nameof(policy))
        };
        return new QuotaPeriod(BoundaryUtc(start, timeZone).ToUnixTimeMilliseconds(),
            BoundaryUtc(end, timeZone).ToUnixTimeMilliseconds(), policy.LimitBytes, policy.TimeZone);
    }

    public static long? Project(QuotaPeriod period, long now, int recordedMinutes, long? usedBytes)
    {
        if (usedBytes is null || recordedMinutes < 10 || now <= period.StartUtcMs || now >= period.EndUtcMs)
            return null;
        var elapsedMinutes = (now - period.StartUtcMs) / 60000m;
        if (recordedMinutes / elapsedMinutes < 0.8m) return null;
        var estimate = usedBytes.Value * ((period.EndUtcMs - period.StartUtcMs) / 60000m) / elapsedMinutes;
        return estimate <= long.MaxValue ? (long)decimal.Round(estimate) : null;
    }

    private static (DateTime, DateTime) Week(DateTime date)
    {
        var monday = date.AddDays(-(((int)date.DayOfWeek + 6) % 7));
        return (monday, monday.AddDays(7));
    }

    private static (DateTime, DateTime) Month(DateTime date, int billDay)
    {
        var month = new DateTime(date.Year, date.Month, 1);
        if (date.Day < Math.Min(billDay, DateTime.DaysInMonth(month.Year, month.Month))) month = month.AddMonths(-1);
        var next = month.AddMonths(1);
        return (month.AddDays(Math.Min(billDay, DateTime.DaysInMonth(month.Year, month.Month)) - 1),
            next.AddDays(Math.Min(billDay, DateTime.DaysInMonth(next.Year, next.Month)) - 1));
    }

    private static DateTimeOffset BoundaryUtc(DateTime time, TimeZoneInfo zone)
    {
        var local = DateTime.SpecifyKind(time, DateTimeKind.Unspecified);
        while (zone.IsInvalidTime(local)) local = local.AddMinutes(1);
        if (zone.IsAmbiguousTime(local))
        {
            return new DateTimeOffset(local, zone.GetAmbiguousTimeOffsets(local).Max()).ToUniversalTime();
        }
        return new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(local, zone));
    }
}
