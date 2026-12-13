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
            output.WriteLine($"burst {iteration} sendUs={sent.TotalMicroseconds:F0} processed={processed} totalUs={elapsed.TotalMicroseconds:F0} peak={peak} lost={lost} gc={GC.CollectionCount(0) - gc}");
            Assert.Equal(count + 1, Read(meter, "processed") + lost);
            Assert.Equal(0, Read(meter, "droppedLifecycle"));
            Assert.Equal(lost * payload, Read(meter, "droppedUploadBytes"));
            var rows = first.Applications.Concat(last.Applications).ToArray();
            Assert.Equal((count - lost) * payload, rows.Sum(row => row.Upload));
            Assert.All(rows, row => Assert.True(row.ProcessId is pid or 0));
            Assert.Empty(meter.Drain().Applications);
        }
    }

    private static long Read(ApplicationMeter meter, string key) =>
        long.Parse(meter.Diagnostics.Split("; ").Single(field => field.StartsWith(key + "=", StringComparison.Ordinal))
            .Split('=')[1], CultureInfo.InvariantCulture);
}
