namespace WireVanta.Abstractions;

public sealed record UsageAnomaly(string Id, string AdapterId, string AdapterName, long StartUtcMs, long MeasuredBytes,
    double AverageBytes, double StandardDeviationBytes, int BaselineMinutes, double Score, bool Dismissed = false);

public interface IAnomalyStore
{
    Task RecordAnomalyAsync(UsageAnomaly anomaly, CancellationToken cancellationToken);
    Task<IReadOnlyList<UsageAnomaly>> ReadAnomaliesAsync(string sid, double minimumScore, CancellationToken cancellationToken);
    Task<bool> SetFeedbackAsync(string sid, string id, bool dismissed, CancellationToken cancellationToken);
}
