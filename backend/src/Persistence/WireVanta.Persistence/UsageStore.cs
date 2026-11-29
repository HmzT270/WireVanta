using Microsoft.EntityFrameworkCore;
using WireVanta.Abstractions;

namespace WireVanta.Persistence;

public sealed partial class SqliteStore
{
    public async Task<IReadOnlyList<UsageSeries>> ListSeriesAsync(string category, CancellationToken cancellationToken)
    {
        EnsureOpen();
        await using var db = new StoreDbContext(options);
        return await db.Database.SqlQuery<UsageSeries>($"""
            SELECT Key, max(Label) AS Label
            FROM (
              SELECT Key, Label FROM UsageBuckets WHERE Category = {category}
              UNION ALL
              SELECT Key, Label FROM UsageRollups WHERE Category = {category}
            )
            GROUP BY Key ORDER BY Label, Key LIMIT 200
            """).ToArrayAsync(cancellationToken);
    }

    public async Task<UsageWindow> QueryUsageAsync(UsageQuery query, CancellationToken cancellationToken)
    {
        EnsureOpen();
        var grain = query.GrainMinutes * 60_000L;
        await using var db = new StoreDbContext(options);
        var rows = await db.Database.SqlQuery<UsagePoint>($"""
            SELECT CASE WHEN {grain} = 0 THEN 0 ELSE Start / {grain} * {grain} END AS StartUtcMs,
              sum(Download) AS Download, sum(Upload) AS Upload, sum(RecordedMinutes) AS RecordedMinutes
            FROM (
              SELECT BucketStartUtcMs AS Start, Download, Upload, 1 AS RecordedMinutes FROM UsageBuckets
              WHERE Category = {query.Category} AND Key = {query.Key}
                AND BucketStartUtcMs >= {query.FromUtcMs} AND BucketStartUtcMs < {query.ToUtcMs}
              UNION ALL
              SELECT BucketStartUtcMs AS Start, Download, Upload, RecordedMinutes FROM UsageRollups
              WHERE Category = {query.Category} AND Key = {query.Key}
                AND BucketStartUtcMs >= {query.FromUtcMs} AND BucketStartUtcMs < {query.ToUtcMs}
            )
            GROUP BY StartUtcMs ORDER BY StartUtcMs
            LIMIT 200
            """).ToArrayAsync(cancellationToken);
        return new UsageWindow(rows, rows.Sum(row => row.Download), rows.Sum(row => row.Upload), rows.Sum(row => row.RecordedMinutes));
    }

    public async Task ApplyRetentionAsync(long now, int detailDays, CancellationToken cancellationToken)
    {
        EnsureOpen();
        const long day = 86_400_000;
        const long block = 900_000;
        var detailCutoff = (now - detailDays * day) / block * block;
        var archiveCutoff = (now - 400 * day) / block * block;
        await using var db = new StoreDbContext(options);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO UsageRollups (Category, Key, BucketStartUtcMs, Label, Download, Upload, RecordedMinutes)
            SELECT Category, Key, BucketStartUtcMs / {block} * {block}, max(Label), sum(Download), sum(Upload), count(*)
            FROM UsageBuckets WHERE BucketStartUtcMs >= {archiveCutoff} AND BucketStartUtcMs < {detailCutoff}
            GROUP BY Category, Key, BucketStartUtcMs / {block}
            ON CONFLICT(Category, Key, BucketStartUtcMs) DO UPDATE SET Label = excluded.Label,
              Download = UsageRollups.Download + excluded.Download, Upload = UsageRollups.Upload + excluded.Upload,
              RecordedMinutes = min(15, UsageRollups.RecordedMinutes + excluded.RecordedMinutes)
            """, cancellationToken);
        await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM UsageBuckets WHERE BucketStartUtcMs < {detailCutoff}", cancellationToken);
        await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM UsageRollups WHERE BucketStartUtcMs < {archiveCutoff}", cancellationToken);
        await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM QualitySamples WHERE ObservedUtcMs < {now - 7 * day}", cancellationToken);
        await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM DeviceSightings WHERE LastSeenUtcMs < {now - 30 * day}", cancellationToken);
        await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM DiagnosticRuns WHERE ObservedUtcMs < {now - 30 * day}", cancellationToken);
        await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM NotificationReads WHERE ReadUtcMs < {now - 30 * day}", cancellationToken);
        await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM Outages WHERE ClosedUtcMs < {now - 30 * day}", cancellationToken);
        await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM UsageAnomalies WHERE StartUtcMs < {now - 30 * day}", cancellationToken);
        await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM QuotaPeriods WHERE EndUtcMs < {archiveCutoff}", cancellationToken);
        await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM QuotaThresholds WHERE ObservedUtcMs < {archiveCutoff}", cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<QuotaPolicy?> ReadQuotaPolicyAsync(string requesterSid, CancellationToken cancellationToken)
    {
        EnsureOpen();
        await using var db = new StoreDbContext(options);
        return await db.QuotaPolicies.Where(row => row.RequesterSid == requesterSid)
            .Select(row => new QuotaPolicy(row.AdapterId, row.LimitBytes, row.Schedule, row.BillDay, row.TimeZone,
                row.CustomStartUtcMs, row.CustomEndUtcMs, row.Revision)).SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<string>> ReadQuotaRequestersAsync(CancellationToken cancellationToken)
    {
        EnsureOpen();
        await using var db = new StoreDbContext(options);
        return await db.QuotaPolicies.Select(row => row.RequesterSid).OrderBy(sid => sid).Take(512).ToArrayAsync(cancellationToken);
    }

    public async Task<bool> SaveQuotaPolicyAsync(string requesterSid, QuotaPolicy policy, CancellationToken cancellationToken)
    {
        EnsureOpen();
        await using var db = new StoreDbContext(options);
        if (policy.Revision == 0)
        {
            return await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO QuotaPolicies (RequesterSid, AdapterId, LimitBytes, Schedule, BillDay, TimeZone,
                    CustomStartUtcMs, CustomEndUtcMs, Revision)
                VALUES ({requesterSid}, {policy.AdapterId}, {policy.LimitBytes}, {policy.Schedule}, {policy.BillDay},
                    {policy.TimeZone}, {policy.CustomStartUtcMs}, {policy.CustomEndUtcMs}, 1)
                ON CONFLICT(RequesterSid) DO NOTHING
                """, cancellationToken) == 1;
        }
        return await db.QuotaPolicies.Where(row => row.RequesterSid == requesterSid && row.Revision == policy.Revision)
            .ExecuteUpdateAsync(update => update.SetProperty(row => row.AdapterId, policy.AdapterId)
                .SetProperty(row => row.LimitBytes, policy.LimitBytes).SetProperty(row => row.Schedule, policy.Schedule)
                .SetProperty(row => row.BillDay, policy.BillDay).SetProperty(row => row.TimeZone, policy.TimeZone)
                .SetProperty(row => row.CustomStartUtcMs, policy.CustomStartUtcMs).SetProperty(row => row.CustomEndUtcMs, policy.CustomEndUtcMs)
                .SetProperty(row => row.Revision, row => row.Revision + 1), cancellationToken) == 1;
    }

    public async Task<QuotaPeriod> EnsureQuotaPeriodAsync(string sid, QuotaPolicy settings, QuotaPeriod calculated,
        long observedUtcMs, CancellationToken cancellationToken)
    {
        EnsureOpen();
        await using var db = new StoreDbContext(options);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var existing = await db.QuotaPeriods.Where(row => row.RequesterSid == sid && row.Revision == settings.Revision &&
                row.StartUtcMs <= observedUtcMs && observedUtcMs < row.EndUtcMs)
            .Select(row => new QuotaPeriod(row.StartUtcMs, row.EndUtcMs, row.LimitBytes, row.TimeZone))
            .SingleOrDefaultAsync(cancellationToken);
        if (existing is not null) return existing;
        db.QuotaPeriods.Add(new QuotaPeriodRow
        {
            RequesterSid = sid,
            Revision = settings.Revision,
            StartUtcMs = calculated.StartUtcMs,
            EndUtcMs = calculated.EndUtcMs,
            LimitBytes = calculated.LimitBytes,
            TimeZone = calculated.TimeZone
        });
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return calculated;
    }

    public async Task<IReadOnlyList<int>> RecordThresholdsAsync(string sid, QuotaPolicy policy, QuotaPeriod period,
        long? usedBytes, long now, CancellationToken cancellationToken)
    {
        EnsureOpen();
        await using var db = new StoreDbContext(options);
        foreach (var percent in new[] { 75, 90, 100 })
        {
            if (usedBytes is { } used && used * 100m >= period.LimitBytes * (decimal)percent)
            {
                await db.Database.ExecuteSqlInterpolatedAsync($"""
                    INSERT OR IGNORE INTO QuotaThresholds
                    (RequesterSid, Revision, PeriodStartUtcMs, AdapterId, Percent, ObservedUtcMs)
                    VALUES ({sid}, {policy.Revision}, {period.StartUtcMs}, {policy.AdapterId}, {percent}, {now})
                    """, cancellationToken);
            }
        }
        return await db.QuotaThresholds.Where(row => row.RequesterSid == sid && row.Revision == policy.Revision &&
                row.PeriodStartUtcMs == period.StartUtcMs)
            .OrderBy(row => row.Percent).Select(row => row.Percent).ToArrayAsync(cancellationToken);
    }
}
