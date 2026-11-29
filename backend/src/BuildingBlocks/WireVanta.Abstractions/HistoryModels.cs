namespace WireVanta.Abstractions;

public sealed record UsageSeries(string Key, string Label);
public sealed record UsagePoint(long StartUtcMs, long Download, long Upload, int RecordedMinutes);
public sealed record UsageQuery(string Category, string Key, long FromUtcMs, long ToUtcMs, int GrainMinutes);
public sealed record UsageWindow(IReadOnlyList<UsagePoint> Points, long Download, long Upload, int RecordedMinutes);
public sealed record QuotaPolicy(string AdapterId, long LimitBytes, string Schedule, int BillDay, string TimeZone,
    long CustomStartUtcMs, long CustomEndUtcMs, long Revision);
public sealed record QuotaPeriod(long StartUtcMs, long EndUtcMs, long LimitBytes, string TimeZone);
public sealed record QuotaMeasurement(QuotaPolicy Policy, QuotaPeriod? Period, long? UsedBytes,
    IReadOnlyList<int> Thresholds, long? ProjectedBytes = null);
public interface IQuotaService
{
    Task<QuotaMeasurement?> ReadAsync(string requesterSid, CancellationToken cancellationToken);
    Task<bool> SaveAsync(string requesterSid, QuotaPolicy policy, CancellationToken cancellationToken);
}

public interface IUsageStore
{
    Task<IReadOnlyList<UsageSeries>> ListSeriesAsync(string category, CancellationToken cancellationToken);
    Task<UsageWindow> QueryUsageAsync(UsageQuery query, CancellationToken cancellationToken);
    Task<QuotaPolicy?> ReadQuotaPolicyAsync(string requesterSid, CancellationToken cancellationToken);
    Task<bool> SaveQuotaPolicyAsync(string requesterSid, QuotaPolicy policy, CancellationToken cancellationToken);
    Task<QuotaPeriod> EnsureQuotaPeriodAsync(string requesterSid, QuotaPolicy settings, QuotaPeriod calculated,
        long observedUtcMs, CancellationToken cancellationToken);
    Task<IReadOnlyList<int>> RecordThresholdsAsync(string requesterSid, QuotaPolicy policy, QuotaPeriod period,
        long? usedBytes, long observedUtcMs, CancellationToken cancellationToken);
}
