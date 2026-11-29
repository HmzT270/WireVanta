using WireVanta.Abstractions;
using WireVanta.Modules.Analytics;
using WireVanta.Persistence;
using Xunit;

namespace WireVanta.Service.Tests;

public sealed class AnomalyTests : IDisposable
{
    private const long Minute = 60_000;
    private const long At = 10_000 * Minute;
    private readonly string root = Path.Combine(Path.GetTempPath(), "WireVanta anomaly " + Guid.NewGuid().ToString("N"));

    [Fact]
    public void RequiresMeasuredBaselineAndCurrentMinute()
    {
        Assert.Null(AnomalyDetection.Evaluate("nic", "Ethernet", At, Fixture(29, 400_000)));
        var missing = Fixture(50, 400_000).Where(row => row.StartUtcMs != At).ToArray();
        Assert.Null(AnomalyDetection.Evaluate("nic", "Ethernet", At, missing));
        Assert.Null(AnomalyDetection.Evaluate("nic", "Ethernet", At, Fixture(50, 65_000)));
    }

    [Fact]
    public void ExplainsAnOutlierAndIgnoresHistoryOutsideTheWindow()
    {
        var data = Fixture(60, 400_000).Append(new UsagePoint(At - 61 * Minute, 20_000_000, 0, 1)).ToArray();
        var alert = Assert.IsType<UsageAnomaly>(AnomalyDetection.Evaluate("nic", "Ethernet", At, data));
        Assert.Equal(60, alert.BaselineMinutes);
        Assert.Equal(60_000, alert.AverageBytes);
        Assert.Equal(0, alert.StandardDeviationBytes);
        Assert.Equal(400_000, alert.MeasuredBytes);
        Assert.True(alert.Score >= 6);
        Assert.Equal(alert.Id, AnomalyDetection.Evaluate("nic", "Ethernet", At, data)?.Id);
    }

    [Fact]
    public async Task DeduplicatesAndKeepsFalsePositivesPrivateToTheCaller()
    {
        using var store = new SqliteStore(root);
        await store.InitializeAsync(CancellationToken.None);
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var item = new UsageAnomaly(new string('A', 64), "nic", "Ethernet", now, 400_000, 60_000, 0, 60, 5);
        await store.RecordAnomalyAsync(item, CancellationToken.None);
        await store.RecordAnomalyAsync(item, CancellationToken.None);
        Assert.Empty(await store.ReadAnomaliesAsync("reader", 6, CancellationToken.None));
        Assert.Equal(item, Assert.Single(await store.ReadAnomaliesAsync("reader", 4, CancellationToken.None)));
        Assert.Equal("anomaly", Assert.Single(await store.ReadNotificationsAsync("reader", CancellationToken.None)).Kind);
        Assert.True(await store.SetFeedbackAsync("reader", item.Id, true, CancellationToken.None));
        Assert.True(Assert.Single(await store.ReadAnomaliesAsync("reader", 4, CancellationToken.None)).Dismissed);
        Assert.False(Assert.Single(await store.ReadAnomaliesAsync("other", 4, CancellationToken.None)).Dismissed);
        Assert.Empty(await store.ReadNotificationsAsync("reader", CancellationToken.None));
        Assert.Single(await store.ReadNotificationsAsync("other", CancellationToken.None));
        Assert.True(await store.SetFeedbackAsync("reader", item.Id, false, CancellationToken.None));
        Assert.Single(await store.ReadNotificationsAsync("reader", CancellationToken.None));
    }

    private static UsagePoint[] Fixture(int baseline, long measured) =>
        Enumerable.Range(1, baseline).Select(offset => new UsagePoint(At - offset * Minute, 48_000, 12_000, 1))
            .Append(new UsagePoint(At, measured, 0, 1)).ToArray();

    public void Dispose()
    {
        if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
    }
}
