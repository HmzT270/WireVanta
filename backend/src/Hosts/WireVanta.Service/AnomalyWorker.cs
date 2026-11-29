using WireVanta.Abstractions;
using WireVanta.Modules.Analytics;

namespace WireVanta.Service;

internal sealed class AnomalyWorker(IAnomalyStore anomalies, IUsageStore usage, ITrafficReader traffic,
    ILogger<AnomalyWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var interval = new PeriodicTimer(TimeSpan.FromMinutes(1));
        while (await interval.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                var minute = DateTimeOffset.UtcNow.AddSeconds(-15).ToUnixTimeMilliseconds() / 60_000 * 60_000 - 60_000;
                var frame = traffic.Current;
                if (frame.AdapterStatus != "ready") continue;
                foreach (var row in frame.Adapters.Where(item => item.Interface.Up && item.Interface.Kind != "Loopback").Take(32))
                {
                    var adapter = row.Interface;
                    var window = await usage.QueryUsageAsync(new UsageQuery("adapter", adapter.Id,
                        minute - AnomalyDetection.BaselineMinutes * 60_000L, minute + 60_000, 1), stoppingToken);
                    if (AnomalyDetection.Evaluate(adapter.Id, adapter.Name, minute, window.Points) is { } anomaly)
                    {
                        await anomalies.RecordAnomalyAsync(anomaly, stoppingToken);
                    }
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning("Anomaly sampling failed ({Failure}).", ex.GetType().Name);
            }
        }
    }
}
