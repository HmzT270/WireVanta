using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using WireVanta.Abstractions;

namespace WireVanta.Persistence;

public sealed partial class SqliteStore
{
    public async Task<IReadOnlyList<DiagnosticRecord>> ReadDiagnosticsAsync(string sid, CancellationToken cancellationToken)
    {
        EnsureOpen();
        await using var db = new StoreDbContext(options);
        var cutoff = DateTimeOffset.UtcNow.AddDays(-30).ToUnixTimeMilliseconds();
        return await db.DiagnosticRuns.Where(row => row.RequesterSid == sid && row.ObservedUtcMs >= cutoff)
            .OrderByDescending(row => row.ObservedUtcMs).Take(20)
            .Select(row => new DiagnosticRecord(row.Id, row.ObservedUtcMs, row.Adapter, row.Gateway, row.Dns, row.RoundTripMs))
            .ToArrayAsync(cancellationToken);
    }

    public async Task SaveDiagnosticAsync(string sid, DiagnosticRecord result, CancellationToken cancellationToken)
    {
        EnsureOpen();
        await using var db = new StoreDbContext(options);
        db.DiagnosticRuns.Add(new DiagnosticRunRow
        {
            Id = result.Id,
            RequesterSid = sid,
            ObservedUtcMs = result.ObservedUtcMs,
            Adapter = result.Adapter,
            Gateway = result.Gateway,
            Dns = result.Dns,
            RoundTripMs = result.RoundTripMs
        });
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<NotificationRecord>> ReadNotificationsAsync(string sid, CancellationToken cancellationToken)
    {
        EnsureOpen();
        await using var db = new StoreDbContext(options);
        var cutoff = DateTimeOffset.UtcNow.AddDays(-30).ToUnixTimeMilliseconds();
        var thresholds = await db.QuotaThresholds.Where(row => row.RequesterSid == sid && row.ObservedUtcMs >= cutoff)
            .OrderByDescending(row => row.ObservedUtcMs).Take(50).ToArrayAsync(cancellationToken);
        var outages = await db.Outages.Where(row => row.OpenedUtcMs >= cutoff)
            .OrderByDescending(row => row.OpenedUtcMs).Take(50).ToArrayAsync(cancellationToken);
        var audit = await db.FirewallAudits.Where(row => row.RequesterSid == sid && row.CreatedUtcMs >= cutoff)
            .OrderByDescending(row => row.CreatedUtcMs).Take(50).ToArrayAsync(cancellationToken);
        var anomalies = await db.Anomalies.Where(row => row.StartUtcMs >= cutoff && row.Score >= 4 &&
                !db.AnomalyFeedback.Any(feedback => feedback.RequesterSid == sid && feedback.Id == row.Id))
            .OrderByDescending(row => row.StartUtcMs).Take(50).ToArrayAsync(cancellationToken);
        var latest = thresholds.Select(row => new NotificationRecord(Id($"quota:{row.Revision}:{row.PeriodStartUtcMs}:{row.Percent}"),
                "quota", row.Percent.ToString(System.Globalization.CultureInfo.InvariantCulture), row.ObservedUtcMs))
            .Concat(outages.Select(row => new NotificationRecord(Id($"outage:{row.AdapterId}:{row.OpenedUtcMs}"),
                "outage", "", row.OpenedUtcMs)))
            .Concat(audit.Select(row => new NotificationRecord(Id($"firewall:{row.OperationId}"), "firewall", row.Outcome, row.CreatedUtcMs)))
            .Concat(anomalies.Select(row => new NotificationRecord(Id($"anomaly:{row.Id}"), "anomaly", "", row.StartUtcMs + 60_000)))
            .OrderByDescending(row => row.ObservedUtcMs).ThenBy(row => row.Id, StringComparer.Ordinal).Take(50).ToArray();
        var ids = latest.Select(row => row.Id).ToArray();
        var read = (await db.NotificationReads.Where(row => row.RequesterSid == sid && ids.Contains(row.Id))
            .Select(row => row.Id).ToArrayAsync(cancellationToken)).ToHashSet(StringComparer.Ordinal);
        return latest.Select(row => row with { Read = read.Contains(row.Id) }).ToArray();
    }

    public async Task MarkReadAsync(string sid, string id, CancellationToken cancellationToken)
    {
        EnsureOpen();
        await using var db = new StoreDbContext(options);
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT OR IGNORE INTO NotificationReads (RequesterSid, Id, ReadUtcMs) VALUES ({sid}, {id}, {now})
            """, cancellationToken);
    }

    private static string Id(string source) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(source)));
}
