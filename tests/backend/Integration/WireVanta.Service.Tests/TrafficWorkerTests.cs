using System.Buffers.Binary;
using System.ComponentModel;
using Microsoft.Extensions.Logging.Abstractions;
using WireVanta.Abstractions;
using WireVanta.Modules.Traffic;
using WireVanta.Persistence;
using WireVanta.Platform.Windows;
using Xunit;

namespace WireVanta.Service.Tests;

public sealed class TrafficWorkerTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "WireVanta-Test-" + Guid.NewGuid().ToString("N"));
    [Fact]
    public async Task PublishesIndependentSourceHealthAndRestartsCaptureWithANewBaseline()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var token = timeout.Token;
        using var store = new SqliteStore(root);
        await store.InitializeAsync(token);
        var state = new TrafficState();
        using var worker = new TrafficWorker(store, state, store, NullLogger<TrafficWorker>.Instance, new FixtureMetadata());
        await store.AddUsageAsync([(0, new UsageDelta("application", "fixture", "fixture", 7, 8))], token);
        var clock = new SampleClock();
        using var firstTrace = new ApplicationMeterTests.TraceSession { EventsLost = 3 };
        using var secondTrace = new ApplicationMeterTests.TraceSession();
        var started = 0;
        var frames = new List<TrafficFrame>();
        var sources = new TrafficSources(
            () =>
            {
                var trace = ++started == 1 ? firstTrace : secondTrace;
                var meter = new ApplicationMeter(_ => trace);
                meter.Start();
                var now = clock.GetUtcNow().UtcDateTime;
                const int pid = int.MaxValue - 1;
                ApplicationMeterTests.WriteProcess(meter, pid, now.AddSeconds(-1), now, "fixture");
                Observe(meter, pid, 32, now.AddMilliseconds(1));
                if (started == 1)
                {
                    for (var count = 0; count < 15_360; count++)
                        Observe(meter, 0, 1, now.AddMilliseconds(2));
                }
                return meter;
            },
            () => clock.Tick == 4
                ? throw new IOException("Fixture adapter read failed.")
                : [new("nic", "Ethernet", "Ethernet", true, clock.Tick * 100, clock.Tick * 200, 1_000_000)],
            () => clock.Tick == 3
                ? throw new Win32Exception(5)
                : ([new(9, "TCP", "127.0.0.1", 42, null, null, "Listen")], [9]),
            store.AddUsageAsync);
        await worker.SampleAsync(sources, clock, async cancellationToken =>
        {
            if (clock.Tick != 0) frames.Add(state.Current);
            if (clock.Tick == 11) return false;
            clock.Advance();
            if (clock.Tick is 5 or 10)
            {
                var settings = await store.ReadAsync(cancellationToken);
                Assert.True(await store.TryUpdateAsync(settings with { CaptureEnabled = clock.Tick == 10 }, cancellationToken));
            }
            return true;
        }, token);

        Assert.Equal("degraded", frames[0].AttributionStatus);
        Assert.Equal(3, frames[0].EtwLost);
        Assert.Equal(2, frames[0].QueueLost);
        Assert.Equal(0, frames[0].PersistenceLostBuckets);
        Assert.Equal(new AppTraffic(0, "Unknown", 0, 15390), Assert.Single(frames[0].Applications));
        Assert.Contains("unknownSent=15390", frames[0].Etw?.Counters);
        Assert.Equal("unavailable", frames[2].ConnectionStatus);
        Assert.Empty(frames[2].Connections);
        Assert.Equal("ready", frames[2].AdapterStatus);
        Assert.Equal("unavailable", frames[3].AdapterStatus);
        Assert.Empty(frames[3].Adapters);
        Assert.Equal(3, frames[3].EtwLost);
        Assert.All(frames[4..9], frame =>
        {
            Assert.Equal("disabled", frame.AttributionStatus);
            Assert.Empty(frame.Applications);
            Assert.Equal(2, frame.QueueLost);
        });
        Assert.True(firstTrace.Stopped);
        Assert.Equal(2, started);
        Assert.Equal("ready", frames[9].AttributionStatus);
        Assert.Equal(new AppTraffic(int.MaxValue - 1, "fixture", 0, 32), Assert.Single(frames[9].Applications));
        Assert.Null(Assert.Single(frames[9].Adapters).ReceiveBytesPerSecond);
        Assert.Equal(100, Assert.Single(frames[10].Adapters).ReceiveBytesPerSecond);
        Assert.Equal(new[] { 9 }, frames[10].ConnectionOwners);
        Assert.True(secondTrace.Stopped);
        var history = await store.QueryUsageAsync(new UsageQuery("application", "fixture", 0, 600_000, 10), token);
        Assert.Equal(8, history.Upload);
        var identified = await store.QueryUsageAsync(new UsageQuery("application", "image:fixture-image", 0, 600_000, 10), token);
        Assert.Equal(32, identified.Upload);
        var unknown = await store.QueryUsageAsync(new UsageQuery("application", "image:unverified", 0, 600_000, 10), token);
        Assert.Equal(15390, unknown.Upload);
        var security = await store.ReadObservationsAsync("reader", 0, token);
        Assert.Equal(2, security.Count);
        Assert.All(security, item => Assert.Equal("fixture", item.Label));
    }

    private sealed class FixtureMetadata : IApplicationMetadata
    {
        public ApplicationMetadata? FindOrSchedule(AppProcessTraffic process) =>
            process.ProcessId == int.MaxValue - 1 ? new("fixture-image", "fixture") : null;
    }

    [Theory]
    [InlineData(250)]
    [InlineData(2000)]
    [InlineData(5000)]
    public async Task PublishesWhileTheSqliteWriterIsDelayed(int milliseconds)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        using var store = new SqliteStore(root);
        await store.InitializeAsync(timeout.Token);
        var state = new TrafficState();
        using var worker = new TrafficWorker(store, state, store, NullLogger<TrafficWorker>.Instance);
        var clock = new SampleClock();
        var writerStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var snapshotObserved = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var writerCompleted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var sources = new TrafficSources(
            () => null,
            () => [new("nic", "Fixture", "Ethernet", true, clock.Tick * 10, clock.Tick * 4, 1000)],
            () => ([], []),
            async (batch, token) =>
            {
                if (writerStarted.TrySetResult())
                    await Task.WhenAll(Task.Delay(milliseconds, token), snapshotObserved.Task.WaitAsync(token));
                await store.AddUsageAsync(batch, token);
                writerCompleted.TrySetResult();
            });

        await worker.SampleAsync(sources, clock, async token =>
        {
            if (clock.Tick == 5) await writerStarted.Task.WaitAsync(token);
            if (clock.Tick == 6)
            {
                Assert.Equal(clock.GetUtcNow().ToUnixTimeMilliseconds(), state.Current.ObservedUtcMs);
                Assert.Equal(10, Assert.Single(state.Current.Adapters).ReceiveBytesPerSecond);
                Assert.Equal(0, state.Current.EtwLost);
                Assert.Equal(0, state.Current.QueueLost);
                Assert.Equal(0, state.Current.PersistenceLostBuckets);
                Assert.False(writerCompleted.Task.IsCompleted);
                snapshotObserved.TrySetResult();
                await writerCompleted.Task.WaitAsync(token);
                return false;
            }
            clock.Advance();
            return true;
        }, timeout.Token);

        var history = await store.QueryUsageAsync(new UsageQuery("adapter", "nic", 0, 60_000, 1), timeout.Token);
        Assert.Equal(50, history.Download);
        Assert.Equal(20, history.Upload);
    }

    [Fact]
    public async Task PublishingContinuesWhileWritesAreBoundedAndIndependentFailureIsCounted()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        using var store = new SqliteStore(root);
        await store.InitializeAsync(timeout.Token);
        var state = new TrafficState();
        using var worker = new TrafficWorker(store, state, store, NullLogger<TrafficWorker>.Instance);
        var clock = new SampleClock(wallSecondsPerTick: 60);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var unblock = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var published = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var observedWrites = new List<(long FirstMinute, int Buckets)>();
        var sources = new TrafficSources(
            () => null,
            () => Enumerable.Range(0, 256)
                .Select(id => new InterfaceCounters(id.ToString(), "Fixture", "Ethernet", true, clock.Tick, clock.Tick, 1)).ToArray(),
            () => ([], []),
            async (batch, token) =>
            {
                observedWrites.Add((batch[0].Minute, batch.Count));
                if (observedWrites.Count == 1)
                {
                    entered.SetResult();
                    await unblock.Task.WaitAsync(token);
                    throw new OperationCanceledException("Fixture writer deadline, independent of service stop.");
                }
                await store.AddUsageAsync(batch, token);
            });

        var run = worker.SampleAsync(sources, clock, async token =>
        {
            if (clock.Tick == 3) await entered.Task.WaitAsync(token);
            if (clock.Tick == 14)
            {
                Assert.Equal(clock.GetUtcNow().ToUnixTimeMilliseconds(), state.Current.ObservedUtcMs);
                Assert.Equal("ready", state.Current.AdapterStatus);
                Assert.Equal(256, state.Current.Adapters.Count);
                Assert.Equal(0, state.Current.EtwLost);
                Assert.Equal(0, state.Current.QueueLost);
                Assert.True(state.Current.PersistenceLostBuckets >= 256);
                published.SetResult();
                return false;
            }
            clock.Advance();
            return true;
        }, timeout.Token);
        try
        {
            var first = await Task.WhenAny(published.Task, run).WaitAsync(timeout.Token);
            await first;
            Assert.True(published.Task.IsCompletedSuccessfully);
        }
        finally
        {
            unblock.TrySetResult();
            await run.WaitAsync(timeout.Token);
        }

        Assert.Equal(6, observedWrites.Count);
        Assert.Equal(new[] { 500, 500, 500, 500, 256, 500 }, observedWrites.Select(batch => batch.Buckets));
        Assert.Equal(observedWrites.OrderBy(batch => batch.FirstMinute), observedWrites);
        var history = await store.QueryUsageAsync(new UsageQuery("adapter", "0", 0, 1_200_000, 20), timeout.Token);
        Assert.Equal(9, history.Download);
    }

    [Fact]
    public async Task CancellingBetweenTicksFlushesTheCurrentBucket()
    {
        using var store = new SqliteStore(root);
        await store.InitializeAsync(CancellationToken.None);
        var state = new TrafficState();
        using var worker = new TrafficWorker(store, state, store, NullLogger<TrafficWorker>.Instance);
        var clock = new SampleClock();
        using var stopping = new CancellationTokenSource();
        var sources = new TrafficSources(
            () => null,
            () => [new("nic", "Ethernet", "Ethernet", true, clock.Tick * 10, clock.Tick * 4, 1000)],
            () => ([], []),
            store.AddUsageAsync);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            worker.SampleAsync(sources, clock, token =>
            {
                if (clock.Tick == 2) stopping.Cancel();
                token.ThrowIfCancellationRequested();
                clock.Advance();
                return ValueTask.FromResult(true);
            }, stopping.Token));
        var history = await store.QueryUsageAsync(new UsageQuery("adapter", "nic", 0, 60_000, 1), CancellationToken.None);
        Assert.Equal(10, history.Download);
        Assert.Equal(4, history.Upload);
    }

    private static void Observe(ApplicationMeter meter, int pid, uint bytes, DateTime at)
    {
        Span<byte> packet = stackalloc byte[8];
        BinaryPrimitives.WriteInt32LittleEndian(packet, pid);
        BinaryPrimitives.WriteUInt32LittleEndian(packet[4..], bytes);
        meter.ObserveNetwork(42, 42, 0, packet, at);
    }

    private sealed class SampleClock(int wallSecondsPerTick = 1) : TimeProvider
    {
        public int Tick { get; private set; }
        public void Advance() => Tick++;
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;
        public override long GetTimestamp() => Tick * TimeSpan.TicksPerSecond;
        public override DateTimeOffset GetUtcNow() => DateTimeOffset.UnixEpoch.AddSeconds(Tick * wallSecondsPerTick);
    }

    public void Dispose()
    {
        if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
    }
}
