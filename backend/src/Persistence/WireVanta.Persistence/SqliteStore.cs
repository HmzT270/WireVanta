using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using WireVanta.Abstractions;

namespace WireVanta.Persistence;

public sealed partial class SqliteStore : IMachineSettingsStore, IFirewallAuditStore, IUsageStore, IUserOperationsStore, IAnomalyStore, IDisposable
{
    private readonly string root;
    private readonly string connectionString;
    private readonly DbContextOptions<StoreDbContext> options;
    private readonly SemaphoreSlim maintenance = new(1);
    private FileStream? owner;
    private bool disposed;

    public SqliteStore(string root)
    {
        this.root = Path.GetFullPath(root);
        DatabasePath = Path.Combine(this.root, "Data", "wirevanta.sqlite");
        connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = DatabasePath,
            ForeignKeys = true,
            DefaultTimeout = 5,
            Pooling = false
        }.ToString();
        options = new DbContextOptionsBuilder<StoreDbContext>()
            .UseSqlite(connectionString)
            .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking)
            .Options;
    }

    public string DatabasePath { get; }

    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        await maintenance.WaitAsync(cancellationToken);
        try
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            if (owner is not null)
            {
                return;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(DatabasePath)!);
            var priorDatabase = File.Exists(DatabasePath);
            var lease = new FileStream(Path.Combine(root, "Data", "writer.lock"),
                FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            try
            {
                await using var connection = new SqliteConnection(connectionString);
                await connection.OpenAsync(cancellationToken);
                if (!string.Equals(await ScalarAsync(connection, "PRAGMA journal_mode=WAL", cancellationToken) as string,
                    "wal", StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException("SQLite WAL is unavailable.");
                }

                var staleLockTable = await ScalarAsync(connection,
                    "SELECT 1 FROM sqlite_schema WHERE type = 'table' AND name = '__EFMigrationsLock'", cancellationToken);
                if (staleLockTable is not null &&
                    await ScalarAsync(connection, "SELECT 1 FROM __EFMigrationsLock LIMIT 1", cancellationToken) is not null)
                {
                    throw new InvalidOperationException("An incomplete database migration requires recovery.");
                }

                await VerifyAsync(connection, cancellationToken);
                await using var db = new StoreDbContext(options);
                if ((await db.Database.GetPendingMigrationsAsync(cancellationToken)).Any())
                {
                    if (priorDatabase)
                    {
                        await CreateBackupAsync(connection, cancellationToken);
                    }
                    await db.Database.MigrateAsync(cancellationToken);
                }
                await VerifyAsync(connection, cancellationToken);
                owner = lease;
            }
            catch
            {
                await lease.DisposeAsync();
                throw;
            }
        }
        finally
        {
            maintenance.Release();
        }
    }

    public async Task<MachineSettings> ReadAsync(CancellationToken cancellationToken)
    {
        EnsureOpen();
        await using var db = new StoreDbContext(options);
        return await db.MachineSettings.Select(row => new MachineSettings(row.CaptureEnabled, row.RetentionDays, row.Revision))
            .SingleAsync(cancellationToken);
    }

    public async Task<bool> TryUpdateAsync(MachineSettings settings, CancellationToken cancellationToken)
    {
        EnsureOpen();
        settings.EnsureValid();
        var revision = checked(settings.Revision + 1);
        await using var db = new StoreDbContext(options);
        var changed = await db.MachineSettings.Where(row => row.Id == 1 && row.Revision == settings.Revision)
            .ExecuteUpdateAsync(update => update
                .SetProperty(row => row.CaptureEnabled, settings.CaptureEnabled)
                .SetProperty(row => row.RetentionDays, settings.RetentionDays)
                .SetProperty(row => row.Revision, revision), cancellationToken);
        return changed == 1;
    }

    public async Task<string> BackupAsync(CancellationToken cancellationToken)
    {
        await maintenance.WaitAsync(cancellationToken);
        try
        {
            EnsureOpen();
            await using var source = new SqliteConnection(connectionString);
            await source.OpenAsync(cancellationToken);
            var backup = await CreateBackupAsync(source, cancellationToken);
            var backupUtcMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            await using var db = new StoreDbContext(options);
            await db.MaintenanceState.ExecuteUpdateAsync(update => update
                .SetProperty(row => row.LastBackupUtcMs, backupUtcMs), cancellationToken);
            return backup;
        }
        finally
        {
            maintenance.Release();
        }
    }

    private async Task<string> CreateBackupAsync(SqliteConnection source, CancellationToken cancellationToken)
    {
        var folder = Path.Combine(root, "Backups");
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, FormattableString.Invariant($"wirevanta-{DateTimeOffset.UtcNow:yyyyMMddTHHmmssfffffff}-{Guid.NewGuid():N}.sqlite"));
        var pending = path + ".pending";
        try
        {
            var destinationString = new SqliteConnectionStringBuilder { DataSource = pending, Pooling = false }.ToString();
            await using (var destination = new SqliteConnection(destinationString))
            {
                await destination.OpenAsync(cancellationToken);
                source.BackupDatabase(destination);
                await VerifyAsync(destination, cancellationToken);
            }
            File.Move(pending, path);
        }
        finally
        {
            File.Delete(pending);
        }

        foreach (var prior in Directory.EnumerateFiles(folder, "wirevanta-*.sqlite").OrderDescending(StringComparer.Ordinal).Skip(3))
        {
            File.Delete(prior);
        }
        return path;
    }

    public async Task AddUsageAsync(IReadOnlyList<(long Minute, UsageDelta Delta)> batch, CancellationToken cancellationToken)
    {
        EnsureOpen();
        await using var db = new StoreDbContext(options);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        foreach (var (minute, delta) in batch)
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO UsageBuckets (Category, Key, BucketStartUtcMs, Label, Download, Upload)
                VALUES ({delta.Category}, {delta.Key}, {minute}, {delta.Label}, {delta.Download}, {delta.Upload})
                ON CONFLICT(Category, Key, BucketStartUtcMs) DO UPDATE SET
                Label = excluded.Label, Download = UsageBuckets.Download + excluded.Download,
                Upload = UsageBuckets.Upload + excluded.Upload
                """, cancellationToken);
        }
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<NeighborObservation>> RecordSightingsAsync(
        IReadOnlyList<NeighborObservation> observations, long now, CancellationToken cancellationToken)
    {
        EnsureOpen();
        if (observations.Count == 0)
        {
            return observations;
        }
        await using var db = new StoreDbContext(options);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var ids = observations.Select(row => row.Id).Distinct().ToArray();
        foreach (var id in ids)
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO DeviceSightings (Id, FirstSeenUtcMs, LastSeenUtcMs) VALUES ({id}, {now}, {now})
                ON CONFLICT(Id) DO UPDATE SET LastSeenUtcMs = max(DeviceSightings.LastSeenUtcMs, excluded.LastSeenUtcMs)
                """, cancellationToken);
        }
        var seen = await db.DeviceSightings.AsNoTracking().Where(row => ids.Contains(row.Id))
            .ToDictionaryAsync(row => row.Id, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return observations.Select(row => row with
        {
            FirstSeenUtcMs = seen[row.Id].FirstSeenUtcMs,
            LastSeenUtcMs = seen[row.Id].LastSeenUtcMs
        }).ToArray();
    }

    public async Task StoreQualityAsync(QualityState initial, QualityState next, long now, CancellationToken cancellationToken)
    {
        EnsureOpen();
        await using var db = new StoreDbContext(options);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        if (next.Status == "ready")
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT OR IGNORE INTO QualitySamples (ObservedUtcMs, AdapterId, RoundTripMs)
                VALUES ({now}, {next.AdapterId}, {next.RoundTripMs})
                """, cancellationToken);
        }
        if (initial.OutageSinceUtcMs is { } ended && initial.OutageSinceUtcMs != next.OutageSinceUtcMs)
        {
            var reason = next.RecoveryConfirmed ? "recovered" : "interrupted";
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                UPDATE Outages SET ClosedUtcMs = {now}, CloseReason = {reason}
                WHERE OpenedUtcMs = {ended} AND AdapterId = {initial.AdapterId} AND ClosedUtcMs IS NULL
                """, cancellationToken);
        }
        if (next.OutageSinceUtcMs is { } opened && initial.OutageSinceUtcMs != next.OutageSinceUtcMs)
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT OR IGNORE INTO Outages (OpenedUtcMs, AdapterId) VALUES ({opened}, {next.AdapterId})
                """, cancellationToken);
        }
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task CloseInterruptedOutagesAsync(long now, CancellationToken cancellationToken)
    {
        EnsureOpen();
        await using var db = new StoreDbContext(options);
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE Outages SET ClosedUtcMs = max({now}, OpenedUtcMs), CloseReason = 'interrupted'
            WHERE ClosedUtcMs IS NULL
            """, cancellationToken);
    }

    public async Task RecordClaimAsync(FirewallAuditRecord record, CancellationToken cancellationToken)
    {
        EnsureOpen();
        await using var db = new StoreDbContext(options);
        db.FirewallAudits.Add(new FirewallAuditRow
        {
            OperationId = record.OperationId,
            RequesterSid = record.RequesterSid,
            ApproverSid = record.ApproverSid,
            SessionId = record.SessionId,
            Target = record.Target,
            RequestedEnabled = record.RequestedEnabled,
            OriginalEnabled = record.OriginalEnabled,
            OriginalExists = record.OriginalExists,
            CreatedUtcMs = record.CreatedUtcMs,
            Outcome = record.Outcome
        });
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<FirewallAuditRecord?> FindAsync(string operationId, CancellationToken cancellationToken)
    {
        EnsureOpen();
        await using var db = new StoreDbContext(options);
        return await db.FirewallAudits.Where(row => row.OperationId == operationId)
            .Select(row => new FirewallAuditRecord(row.OperationId, row.RequesterSid, row.ApproverSid, row.SessionId,
                row.Target, row.RequestedEnabled, row.OriginalEnabled, row.OriginalExists, row.CreatedUtcMs, row.Outcome))
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<bool> KnowsTargetAsync(Guid ruleId, CancellationToken cancellationToken)
    {
        EnsureOpen();
        await using var db = new StoreDbContext(options);
        return await db.FirewallAudits.AnyAsync(row => row.Target == ruleId &&
            row.RequestedEnabled && row.Outcome == "verified", cancellationToken);
    }

    public async Task<bool> CompleteAsync(string operationId, string result, CancellationToken cancellationToken)
    {
        EnsureOpen();
        await using var db = new StoreDbContext(options);
        var affected = await db.FirewallAudits.Where(row => row.OperationId == operationId &&
                row.Outcome == "needs-reconciliation")
            .ExecuteUpdateAsync(update => update.SetProperty(row => row.Outcome, result), cancellationToken);
        return affected == 1;
    }

    public async Task<IReadOnlyList<SecurityObservation>> ReadObservationsAsync(string sid, long since, CancellationToken cancellationToken)
    {
        EnsureOpen();
        await using var db = new StoreDbContext(options);
        var apps = await db.Database.SqlQuery<SecurityObservation>($"""
            SELECT 'application' AS Kind, min(Label) AS Label, min(BucketStartUtcMs) AS ObservedUtcMs
            FROM (
              SELECT Key, Label, BucketStartUtcMs FROM UsageBuckets WHERE Category = 'application' AND Key NOT IN ('Unknown', 'image:unverified')
              UNION ALL
              SELECT Key, Label, BucketStartUtcMs FROM UsageRollups WHERE Category = 'application' AND Key NOT IN ('Unknown', 'image:unverified')
            )
            GROUP BY Key HAVING min(BucketStartUtcMs) >= {since}
            ORDER BY ObservedUtcMs DESC LIMIT 25
            """).ToArrayAsync(cancellationToken);
        var devices = await db.DeviceSightings.Where(row => row.FirstSeenUtcMs >= since)
            .OrderByDescending(row => row.FirstSeenUtcMs).Take(25).Select(row => row.FirstSeenUtcMs).ToArrayAsync(cancellationToken);
        var operations = await db.FirewallAudits.Where(row => row.CreatedUtcMs >= since && row.RequesterSid == sid)
            .OrderByDescending(row => row.CreatedUtcMs).Take(25).Select(row => new { row.Outcome, row.CreatedUtcMs })
            .ToArrayAsync(cancellationToken);
        var anomalies = await db.Anomalies.Where(row => row.StartUtcMs >= since && row.Score >= 4 &&
                !db.AnomalyFeedback.Any(feedback => feedback.RequesterSid == sid && feedback.Id == row.Id))
            .OrderByDescending(row => row.StartUtcMs).Take(25)
            .Select(row => new SecurityObservation("anomaly", row.AdapterName, row.StartUtcMs))
            .ToArrayAsync(cancellationToken);
        return apps.Concat(devices.Select(time => new SecurityObservation("device", "", time)))
            .Concat(operations.Select(row => new SecurityObservation("firewall", row.Outcome, row.CreatedUtcMs)))
            .Concat(anomalies)
            .OrderByDescending(row => row.ObservedUtcMs).Take(50).ToArray();
    }

    private static async Task VerifyAsync(SqliteConnection connection, CancellationToken cancellationToken)
    {
        if (!string.Equals(await ScalarAsync(connection, "PRAGMA quick_check", cancellationToken) as string,
            "ok", StringComparison.Ordinal))
        {
            throw new InvalidOperationException("SQLite failed its integrity check.");
        }
    }

    private static async Task<object?> ScalarAsync(SqliteConnection connection, string sql, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        return await command.ExecuteScalarAsync(cancellationToken);
    }

    private void EnsureOpen()
    {
        if (owner is null)
        {
            throw new InvalidOperationException("SQLite store has not started.");
        }
    }

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        owner?.Dispose();
        owner = null;
        maintenance.Dispose();
    }
}
