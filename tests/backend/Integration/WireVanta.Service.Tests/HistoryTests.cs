using Microsoft.Data.Sqlite;
using WireVanta.Abstractions;
using WireVanta.Modules.History;
using WireVanta.Persistence;
using Xunit;

namespace WireVanta.Service.Tests;

public sealed class HistoryTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "WireVanta history " + Guid.NewGuid().ToString("N"));

    [Theory]
    [InlineData(3, 8, 23)]
    [InlineData(11, 1, 25)]
    public void DailyPeriodUsesActualDayLengthAcrossDst(int month, int day, int hours)
    {
        var policy = Policy with { Schedule = "daily", TimeZone = "Eastern Standard Time" };
        var period = Assert.IsType<QuotaPeriod>(QuotaCalendar.Compute(policy, new DateTimeOffset(2026, month, day, 16, 0, 0, TimeSpan.Zero)));
        Assert.Equal(TimeSpan.FromHours(hours), TimeSpan.FromMilliseconds(period.EndUtcMs - period.StartUtcMs));
    }

    [Fact]
    public void MonthlyBillDayClampsToLastDayAndWeeklyStartsMonday()
    {
        var now = new DateTimeOffset(2026, 2, 28, 12, 0, 0, TimeSpan.Zero);
        var monthly = Assert.IsType<QuotaPeriod>(QuotaCalendar.Compute(Policy with { BillDay = 31 }, now));
        Assert.Equal(28, DateTimeOffset.FromUnixTimeMilliseconds(monthly.StartUtcMs).Day);
        Assert.Equal(31, DateTimeOffset.FromUnixTimeMilliseconds(monthly.EndUtcMs).Day);
        var weekly = Assert.IsType<QuotaPeriod>(QuotaCalendar.Compute(Policy with { Schedule = "weekly" }, now));
        Assert.Equal(DayOfWeek.Monday, DateTimeOffset.FromUnixTimeMilliseconds(weekly.StartUtcMs).DayOfWeek);
    }

    [Fact]
    public void ForecastRequiresSufficientRecordedCoverage()
    {
        var period = new QuotaPeriod(0, 86_400_000, 10000, "UTC");
        Assert.Null(QuotaCalendar.Project(period, 3_600_000, 20, 400));
        Assert.Equal(9600, QuotaCalendar.Project(period, 3_600_000, 55, 400));
    }

    [Fact]
    public async Task RollsAndDeletesAtomicallyWithoutRecountingOrTreatingMissingAsZero()
    {
        using var store = new SqliteStore(root);
        await store.InitializeAsync(CancellationToken.None);
        var now = new DateTimeOffset(2026, 11, 29, 20, 0, 0, TimeSpan.Zero);
        var old = now.AddDays(-32).ToUnixTimeMilliseconds();
        var recent = now.AddDays(-1).ToUnixTimeMilliseconds();
        var expired = now.AddDays(-405).ToUnixTimeMilliseconds();
        var usage = new UsageDelta("adapter", "nic", "Ethernet", 20, 3);
        await store.AddUsageAsync([(old, usage), (old + 60_000, usage), (recent, usage with { Download = 0, Upload = 0 }),
            (old, usage with { Category = "application" }), (expired, usage)], CancellationToken.None);
        await store.ApplyRetentionAsync(now.ToUnixTimeMilliseconds(), 30, CancellationToken.None);
        await store.ApplyRetentionAsync(now.ToUnixTimeMilliseconds(), 30, CancellationToken.None);

        var result = await store.QueryUsageAsync(new UsageQuery("adapter", "nic", old, old + 900_000, 15), CancellationToken.None);
        Assert.Equal(40, result.Download);
        Assert.Equal(6, result.Upload);
        Assert.Equal(2, Assert.Single(result.Points).RecordedMinutes);
        var idle = await store.QueryUsageAsync(new UsageQuery("adapter", "nic", recent, recent + 900_000, 15), CancellationToken.None);
        Assert.Equal(0, idle.Download);
        Assert.Equal(1, idle.RecordedMinutes);
        Assert.Empty((await store.QueryUsageAsync(new UsageQuery("adapter", "nic", old + 900_000, old + 1800_000, 15),
            CancellationToken.None)).Points);
        Assert.Empty((await store.QueryUsageAsync(new UsageQuery("adapter", "nic", expired, expired + 900_000, 15),
            CancellationToken.None)).Points);
        Assert.Equal("Ethernet", Assert.Single(await store.ListSeriesAsync("adapter", CancellationToken.None)).Label);

        await using var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = store.DatabasePath, Pooling = false }.ToString());
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            EXPLAIN QUERY PLAN
            SELECT Download FROM UsageBuckets WHERE Category = 'adapter' AND Key = 'nic' AND BucketStartUtcMs >= 1 AND BucketStartUtcMs < 10
            UNION ALL
            SELECT Download FROM UsageRollups WHERE Category = 'adapter' AND Key = 'nic' AND BucketStartUtcMs >= 1 AND BucketStartUtcMs < 10
            """;
        await using var reader = await command.ExecuteReaderAsync(CancellationToken.None);
        var indexed = 0;
        while (await reader.ReadAsync()) if (reader.GetString(3).Contains("USING INDEX", StringComparison.Ordinal)) indexed++;
        Assert.Equal(2, indexed);
    }

    [Fact]
    public async Task KeepsQuotaPerUserAndRecordsEachThresholdOnceForTheFrozenPeriod()
    {
        using var store = new SqliteStore(root);
        await store.InitializeAsync(CancellationToken.None);
        Assert.True(await store.SaveQuotaPolicyAsync("reader", Policy, CancellationToken.None));
        Assert.False(await store.SaveQuotaPolicyAsync("reader", Policy, CancellationToken.None));
        Assert.Null(await store.ReadQuotaPolicyAsync("other", CancellationToken.None));
        var saved = Assert.IsType<QuotaPolicy>(await store.ReadQuotaPolicyAsync("reader", CancellationToken.None));
        var period = new QuotaPeriod(10, 500, 100, "UTC");
        await store.EnsureQuotaPeriodAsync("reader", saved, period, 20, CancellationToken.None);
        var frozen = await store.EnsureQuotaPeriodAsync("reader", saved, period with { EndUtcMs = 600 }, 30, CancellationToken.None);
        Assert.Equal(period, frozen);
        Assert.Empty(await store.RecordThresholdsAsync("reader", saved, period, null, 40, CancellationToken.None));
        Assert.Equal([75, 90], await store.RecordThresholdsAsync("reader", saved, period, 97, 50, CancellationToken.None));
        Assert.Equal([75, 90, 100], await store.RecordThresholdsAsync("reader", saved, period, 100, 60, CancellationToken.None));
        Assert.Equal([75, 90, 100], await store.RecordThresholdsAsync("reader", saved, period, 100, 80, CancellationToken.None));
    }

    [Fact]
    public async Task PendingWritesStayBoundedAndFailedBatchDoesNotHideSuccessfulSqliteWrites()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var token = timeout.Token;
        using var store = new SqliteStore(root);
        await store.InitializeAsync(token);
        var writer = new TrafficUsageWriter();
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var commit = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var errors = new List<Exception>();
        const long minute = 60_000;
        var usage = new UsageDelta("adapter", "nic", "Ethernet", 20, 3);
        var run = writer.RunAsync(async (batch, cancellationToken) =>
        {
            started.TrySetResult();
            await commit.Task.WaitAsync(cancellationToken);
            if (batch[0].Minute == 2 * minute) throw new IOException("Fixture write failure.");
            await store.AddUsageAsync(batch, cancellationToken);
        }, errors.Add, token);

        try
        {
            Assert.True(writer.TryEnqueue([(minute, usage)]));
            await started.Task.WaitAsync(token);
            for (var index = 2; index <= 5; index++)
                Assert.True(writer.TryEnqueue([(index * minute, usage)]));
            Assert.False(writer.TryEnqueue([(6 * minute, usage)]));
            Assert.Equal(0, writer.LostBuckets);
        }
        finally
        {
            writer.Complete();
            commit.TrySetResult();
            await run.WaitAsync(token);
        }

        var window = await store.QueryUsageAsync(new UsageQuery("adapter", "nic", 0, 900_000, 15), token);
        Assert.Equal(4, window.RecordedMinutes);
        Assert.Equal(80, window.Download);
        Assert.Equal(1, writer.LostBuckets);
        Assert.IsType<IOException>(Assert.Single(errors));
    }

    [Fact]
    public async Task ApplicationIdentityKeyPersistsAcrossStoreOwners()
    {
        byte[] first;
        using (var store = new SqliteStore(root))
        {
            await store.InitializeAsync(CancellationToken.None);
            first = await store.ReadApplicationIdentityKeyAsync(CancellationToken.None);
            Assert.Equal(32, first.Length);
        }
        using var reopened = new SqliteStore(root);
        await reopened.InitializeAsync(CancellationToken.None);
        Assert.Equal(first, await reopened.ReadApplicationIdentityKeyAsync(CancellationToken.None));
    }

    private static QuotaPolicy Policy => new("nic", 100, "monthly", 1, "UTC", 0, 0, 0);

    public void Dispose()
    {
        if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
    }
}
