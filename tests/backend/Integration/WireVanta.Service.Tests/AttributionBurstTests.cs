using System.Buffers.Binary;
using System.Diagnostics;
using System.Globalization;
using WireVanta.Platform.Windows;
using Xunit;
using Xunit.Abstractions;

namespace WireVanta.Service.Tests;

public sealed class AttributionBurstTests(ITestOutputHelper output)
{
    [Fact]
    public void ConsumerWakesOffTheThreadPoolAndDrainsBeforeShutdown()
    {
        var threads = new System.Collections.Concurrent.ConcurrentQueue<(int Id, bool Pool)>();
        using var trace = new ApplicationMeterTests.TraceSession
        {
            OnLossRead = () => threads.Enqueue((Environment.CurrentManagedThreadId, Thread.CurrentThread.IsThreadPoolThread))
        };
        using var meter = new ApplicationMeter(_ => trace, continuous: true);
        meter.Start();
        var now = DateTime.UnixEpoch.AddMinutes(1);
        const int pid = int.MaxValue;
        ApplicationMeterTests.WriteProcess(meter, pid, now, now, "paced");
        Span<byte> packet = stackalloc byte[8];
        BinaryPrimitives.WriteInt32LittleEndian(packet, pid);
        BinaryPrimitives.WriteUInt32LittleEndian(packet[4..], 1400);
        for (var burst = 1; burst <= 12; burst++)
        {
            for (var i = 0; i < 2048; i++)
                meter.ObserveNetwork(42, 42, 0, packet, now.AddTicks(burst * 2048 + i));
            var expected = 1 + burst * 2048;
            Assert.True(SpinWait.SpinUntil(() => Read(meter, "processed") == expected, TimeSpan.FromSeconds(3)));
        }
        meter.Dispose();
        var reader = Assert.Single(threads.Distinct());
        Assert.False(reader.Pool);
        Assert.NotEqual(Environment.CurrentManagedThreadId, reader.Id);
        var frame = meter.Drain();
        Assert.Equal(0, frame.QueueLost);
        var app = Assert.Single(frame.Applications);
        Assert.Equal(pid, app.ProcessId);
        Assert.Equal(12 * 2048 * 1400, app.Upload);
    }

    [Fact]
    public void ContinuousUdpBurstClosesAccountingAcrossSnapshots()
    {
        const int count = 22_176;
        const int pid = int.MaxValue;
        const uint payload = 1_400;
        var now = DateTime.UnixEpoch.AddMinutes(1);
        Span<byte> packet = stackalloc byte[8];
        BinaryPrimitives.WriteInt32LittleEndian(packet, pid);
        BinaryPrimitives.WriteUInt32LittleEndian(packet[4..], payload);
        for (var iteration = 0; iteration < 8; iteration++)
        {
            using var trace = new ApplicationMeterTests.TraceSession();
            using var meter = new ApplicationMeter(_ => trace, continuous: true);
            meter.Start();
            ApplicationMeterTests.WriteProcess(meter, pid, now, now, "burst");
            Assert.True(SpinWait.SpinUntil(() => Read(meter, "processed") == 1, TimeSpan.FromSeconds(3)));
            var gc = GC.CollectionCount(0);
            var start = Stopwatch.GetTimestamp();
            for (var i = 0; i < count; i++)
                meter.ObserveNetwork(42, 42, 0, packet, now);
            var sent = Stopwatch.GetElapsedTime(start);
            var processed = Read(meter, "processed") - 1;
            var first = meter.Drain();
            meter.Dispose();
            var elapsed = Stopwatch.GetElapsedTime(start);
            var last = meter.Drain();
            var lost = last.QueueLost;
            var peak = Read(meter, "queueHighWater");
            output.WriteLine($"burst {iteration} sendUs={sent.TotalMicroseconds:F0} processed={processed} totalUs={elapsed.TotalMicroseconds:F0} peak={peak} lost={lost} gc={GC.CollectionCount(0) - gc} waits={Read(meter, "backpressureWaits")} maxWaitUs={Read(meter, "backpressureMaxWaitUs")}");
            // With a live dedicated reader the trace thread waits for space instead of dropping,
            // including the first, cold-JIT burst that previously lost about 1.7k events.
            Assert.Equal(0, lost);
            Assert.Equal(0, Read(meter, "backpressureTimeouts"));
            Assert.True(peak <= 15_360);
            Assert.Equal(count + 1, Read(meter, "processed") + lost);
            Assert.Equal(0, Read(meter, "droppedLifecycle"));
            Assert.Equal(lost * payload, Read(meter, "droppedUploadBytes"));
            var rows = first.Applications.Concat(last.Applications).ToArray();
            Assert.Equal((count - lost) * payload, rows.Sum(row => row.Upload));
            Assert.All(rows, row => Assert.True(row.ProcessId is pid or 0));
            Assert.Empty(meter.Drain().Applications);
        }
    }

    [Theory]
    [InlineData(490)]
    [InlineData(2_293)]
    [InlineData(3_596)]
    [InlineData(6_816)]
    [InlineData(17_767)]
    public void HistoricalOverflowVolumesSurviveAPausedReader(int historicalLoss)
    {
        // Builds up to 27309db dropped every traffic event above 15,360 queued entries at once. The same
        // excess volume must now wait for a reader that is held for 500 ms.
        const int trafficLimit = 15_360;
        const int pid = int.MaxValue;
        const uint payload = 1_400;
        var count = trafficLimit + historicalLoss;
        var now = DateTime.UnixEpoch.AddMinutes(1);
        using var held = new ManualResetEventSlim();
        using var entered = new ManualResetEventSlim();
        var armed = 0;
        using var trace = new ApplicationMeterTests.TraceSession
        {
            OnLossRead = () =>
            {
                if (Interlocked.Exchange(ref armed, 0) == 0) return;
                entered.Set();
                held.Wait(TimeSpan.FromMilliseconds(500));
            }
        };
        using var meter = new ApplicationMeter(_ => trace, continuous: true);
        meter.Start();
        ApplicationMeterTests.WriteProcess(meter, pid, now, now, "history");
        Assert.True(SpinWait.SpinUntil(() => Read(meter, "processed") == 1, TimeSpan.FromSeconds(3)));
        Volatile.Write(ref armed, 1);
        Span<byte> packet = stackalloc byte[8];
        BinaryPrimitives.WriteInt32LittleEndian(packet, pid);
        BinaryPrimitives.WriteUInt32LittleEndian(packet[4..], payload);
        meter.ObserveNetwork(42, 42, 0, packet, now);
        Assert.True(entered.Wait(TimeSpan.FromSeconds(3)));
        for (var i = 1; i < count + 512; i++)
            meter.ObserveNetwork(42, 42, 0, packet, now);
        meter.Dispose();
        var frame = meter.Drain();
        Assert.Equal(0, frame.QueueLost);
        Assert.Equal(0, Read(meter, "backpressureTimeouts"));
        Assert.True(Read(meter, "backpressureWaits") > 0);
        Assert.Equal(trafficLimit, Read(meter, "queueHighWater"));
        Assert.Equal((count + 512L) * payload, frame.Applications.Sum(row => row.Upload));
    }

    [Fact]
    public async Task BackpressureWaitsForTheReaderThenFallsBackToAccountedDrops()
    {
        const int capacity = 64;
        const int trafficLimit = capacity - capacity / 16;
        const uint payload = 1_400;
        var now = DateTime.UnixEpoch.AddMinutes(1);
        var queue = new ApplicationAttribution(_ => new ProcessLifetime(DateTime.UnixEpoch, "fixture"), capacity);
        queue.EnableBackpressure();
        for (var i = 0; i < trafficLimit; i++) queue.Measure(7, now, payload, upload: true);

        // A reader that frees space releases the waiting producer without a loss.
        var producer = Task.Run(() => queue.Measure(7, now, payload, upload: true));
        await Task.Delay(50);
        Assert.False(producer.IsCompleted);
        queue.Drain("ready", 0, continuous: true);
        await producer.WaitAsync(TimeSpan.FromSeconds(2));
        Assert.Equal(0, queue.QueueLost);
        Assert.Equal(1, Read(queue.Diagnostics, "backpressureWaits"));
        Assert.Equal(0, Read(queue.Diagnostics, "backpressureTimeouts"));

        // A stalled reader bounds the wait, then later events drop at once with byte accounting.
        while (Read(queue.Diagnostics, "queueDepth") < trafficLimit) queue.Measure(7, now, payload, upload: true);
        var timer = Stopwatch.StartNew();
        queue.Measure(7, now, payload, upload: true);
        var bounded = timer.Elapsed;
        Assert.InRange(bounded, ApplicationAttribution.BackpressureLimit - TimeSpan.FromMilliseconds(50), TimeSpan.FromSeconds(5));
        timer.Restart();
        for (var i = 0; i < 100; i++) queue.Measure(7, now, payload, upload: true);
        Assert.True(timer.Elapsed < TimeSpan.FromMilliseconds(500));
        Assert.Equal(101, queue.QueueLost);
        Assert.Equal(1, Read(queue.Diagnostics, "backpressureTimeouts"));
        Assert.Equal(101 * payload, Read(queue.Diagnostics, "droppedUploadBytes"));

        // Lifecycle reserve stays usable while traffic is overloaded.
        queue.StopProcess(8, now, now);
        Assert.Equal(0, Read(queue.Diagnostics, "droppedLifecycle"));

        // Recovery below half of the traffic budget re-enables waiting.
        while (queue.HasQueuedEvents) queue.Drain("ready", 0, continuous: true);
        queue.Measure(7, now, payload, upload: true);
        for (var i = 1; i < trafficLimit; i++) queue.Measure(7, now, payload, upload: true);
        var resumed = Task.Run(() => queue.Measure(7, now, payload, upload: true));
        await Task.Delay(50);
        Assert.False(resumed.IsCompleted);
        queue.Drain("ready", 0, continuous: true);
        await resumed.WaitAsync(TimeSpan.FromSeconds(2));
        Assert.Equal(101, queue.QueueLost);
    }

    [Fact]
    public async Task CompletionReleasesAWaitingProducerAndCountsTheDrop()
    {
        const int capacity = 32;
        var now = DateTime.UnixEpoch.AddMinutes(1);
        var queue = new ApplicationAttribution(_ => null, capacity);
        queue.EnableBackpressure();
        for (var i = 0; i < capacity - capacity / 16; i++) queue.Measure(9, now, 100, upload: false);
        var producer = Task.Run(() => queue.Measure(9, now, 100, upload: false));
        await Task.Delay(50);
        Assert.False(producer.IsCompleted);
        var timer = Stopwatch.StartNew();
        queue.Complete();
        await producer.WaitAsync(TimeSpan.FromMilliseconds(500));
        Assert.True(timer.Elapsed < TimeSpan.FromMilliseconds(500));
        Assert.Equal(1, queue.QueueLost);
        Assert.Equal(100, Read(queue.Diagnostics, "droppedDownloadBytes"));
    }

    [Fact]
    public void WithoutADedicatedReaderOverflowStillDropsImmediately()
    {
        const int capacity = 32;
        var now = DateTime.UnixEpoch.AddMinutes(1);
        var queue = new ApplicationAttribution(_ => null, capacity);
        var timer = Stopwatch.StartNew();
        for (var i = 0; i < capacity; i++) queue.Measure(9, now, 100, upload: true);
        Assert.True(timer.Elapsed < TimeSpan.FromMilliseconds(500));
        Assert.Equal(capacity / 16, queue.QueueLost);
        Assert.Equal(0, Read(queue.Diagnostics, "backpressureWaits"));
    }

    private static long Read(ApplicationMeter meter, string key) => Read(meter.Diagnostics, key);

    private static long Read(string diagnostics, string key) =>
        long.Parse(diagnostics.Split("; ").Single(field => field.StartsWith(key + "=", StringComparison.Ordinal))
            .Split('=')[1], CultureInfo.InvariantCulture);
}
