using Microsoft.EntityFrameworkCore;
using WireVanta.Abstractions;

namespace WireVanta.Persistence;

public sealed partial class SqliteStore
{
    public async Task RecordAnomalyAsync(UsageAnomaly item, CancellationToken cancellationToken)
    {
        EnsureOpen();
        await using var db = new StoreDbContext(options);
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO UsageAnomalies (Id, AdapterId, AdapterName, StartUtcMs, MeasuredBytes, AverageBytes,
                StandardDeviationBytes, BaselineMinutes, Score)
            VALUES ({item.Id}, {item.AdapterId}, {item.AdapterName}, {item.StartUtcMs}, {item.MeasuredBytes}, {item.AverageBytes},
                {item.StandardDeviationBytes}, {item.BaselineMinutes}, {item.Score})
            ON CONFLICT(Id) DO NOTHING
            """, cancellationToken);
    }

    public async Task<IReadOnlyList<UsageAnomaly>> ReadAnomaliesAsync(string sid, double minimumScore, CancellationToken cancellationToken)
    {
        EnsureOpen();
        await using var db = new StoreDbContext(options);
        var since = DateTimeOffset.UtcNow.AddDays(-30).ToUnixTimeMilliseconds();
        return await db.Anomalies.Where(row => row.StartUtcMs >= since && row.Score >= minimumScore)
            .OrderByDescending(row => row.StartUtcMs).ThenBy(row => row.Id).Take(100)
            .Select(row => new UsageAnomaly(row.Id, row.AdapterId, row.AdapterName, row.StartUtcMs, row.MeasuredBytes,
                row.AverageBytes, row.StandardDeviationBytes, row.BaselineMinutes, row.Score,
                db.AnomalyFeedback.Any(feedback => feedback.RequesterSid == sid && feedback.Id == row.Id)))
            .ToArrayAsync(cancellationToken);
    }

    public async Task<bool> SetFeedbackAsync(string sid, string id, bool dismissed, CancellationToken cancellationToken)
    {
        EnsureOpen();
        await using var db = new StoreDbContext(options);
        if (!await db.Anomalies.AnyAsync(row => row.Id == id, cancellationToken)) return false;
        if (dismissed)
        {
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT OR IGNORE INTO AnomalyFeedback (RequesterSid, Id, RecordedUtcMs) VALUES ({sid}, {id}, {now})
                """, cancellationToken);
        }
        else
        {
            await db.AnomalyFeedback.Where(row => row.RequesterSid == sid && row.Id == id).ExecuteDeleteAsync(cancellationToken);
        }
        return true;
    }
}
