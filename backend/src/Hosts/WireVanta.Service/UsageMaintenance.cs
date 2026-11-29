using WireVanta.Abstractions;
using WireVanta.Modules.History;
using WireVanta.Persistence;

namespace WireVanta.Service;

internal sealed class QuotaService(IUsageStore store, INetworkReader network) : IQuotaService
{
    public async Task<QuotaMeasurement?> ReadAsync(string sid, CancellationToken cancellationToken)
    {
        var policy = await store.ReadQuotaPolicyAsync(sid, cancellationToken);
        if (policy is null) return null;
        var now = DateTimeOffset.UtcNow;
        var observed = now.ToUnixTimeMilliseconds();
        var calculated = QuotaCalendar.Compute(policy, now);
        if (calculated is null) return new QuotaMeasurement(policy, null, null, []);
        var period = await store.EnsureQuotaPeriodAsync(sid, policy, calculated, observed, cancellationToken);
        var usage = await store.QueryUsageAsync(new UsageQuery("adapter", policy.AdapterId, period.StartUtcMs,
            Math.Min(period.EndUtcMs, observed + 1), 0), cancellationToken);
        long? used = usage.RecordedMinutes > 0 ? checked(usage.Download + usage.Upload) : null;
        var thresholds = await store.RecordThresholdsAsync(sid, policy, period, used, observed, cancellationToken);
        return new QuotaMeasurement(policy, period, used, thresholds,
            QuotaCalendar.Project(period, observed, usage.RecordedMinutes, used));
    }

    public async Task<bool> SaveAsync(string sid, QuotaPolicy policy, CancellationToken cancellationToken)
    {
        const long day = 86_400_000;
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        if (policy.Schedule is not ("daily" or "weekly" or "monthly" or "custom") ||
            policy.Revision < 0 || policy.LimitBytes is < 1 or > 10_000_000_000_000_000 ||
            policy.BillDay is < 1 or > 31 || policy.TimeZone.Length is < 1 or > 80 ||
            policy.AdapterId.Length is < 1 or > 128 ||
            (policy.Schedule == "custom" &&
                (policy.CustomStartUtcMs < now - 400 * day || policy.CustomEndUtcMs > now + 400 * day ||
                 policy.CustomEndUtcMs <= policy.CustomStartUtcMs ||
                 policy.CustomEndUtcMs - policy.CustomStartUtcMs > 400 * day ||
                 policy.CustomStartUtcMs % 900_000 != 0 || policy.CustomEndUtcMs % 900_000 != 0)) ||
            !network.ReadAdapters().Any(item => item.Id == policy.AdapterId && item.Kind != "Loopback"))
        {
            throw new ArgumentException("Invalid quota policy.");
        }
        if (!TimeZoneInfo.TryFindSystemTimeZoneById(policy.TimeZone, out _))
        {
            throw new ArgumentException("Unknown time zone.");
        }
        if (policy.Schedule != "custom")
        {
            policy = policy with { CustomStartUtcMs = 0, CustomEndUtcMs = 0 };
        }
        return await store.SaveQuotaPolicyAsync(sid, policy, cancellationToken);
    }
}

internal sealed class UsageMaintenance(SqliteStore store, IQuotaService quotas, IMachineSettingsStore settings,
    ILogger<UsageMaintenance> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var retentionDue = DateTimeOffset.MinValue;
        using var minutes = new PeriodicTimer(TimeSpan.FromMinutes(1));
        do
        {
            try
            {
                var now = DateTimeOffset.UtcNow;
                if (now >= retentionDue)
                {
                    var config = await settings.ReadAsync(stoppingToken);
                    await store.ApplyRetentionAsync(now.ToUnixTimeMilliseconds(), config.RetentionDays, stoppingToken);
                    retentionDue = now.AddHours(6);
                }
                var requesters = await store.ReadQuotaRequestersAsync(stoppingToken);
                foreach (var sid in requesters)
                {
                    await quotas.ReadAsync(sid, stoppingToken);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning("Usage maintenance failed ({Failure}).", ex.GetType().Name);
            }
        } while (await minutes.WaitForNextTickAsync(stoppingToken));
    }
}
