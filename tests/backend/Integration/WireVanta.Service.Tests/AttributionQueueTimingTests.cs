using System.Globalization;
using WireVanta.Platform.Windows;
using Xunit;

namespace WireVanta.Service.Tests;

public sealed class AttributionQueueTimingTests
{
    private const int TrafficEvents = 15_850;
    private const int TrafficLimit = 15_360;
    private const uint PacketBytes = 64;
    private const int Sender = 24;

    [Theory]
    [InlineData(10, 0, true, 1_585, 0, -1)] // Baseline, fixed volume spread across 10 ms.
    [InlineData(2, 0, true, 13_802, 0, -1)] // Same volume in two slices, consumer still drains.
    [InlineData(1, 0, true, TrafficLimit, 490, 0)] // Single burst with consumer available.
    [InlineData(1, 0, false, TrafficLimit, 490, 0)] // Control without per-slice observation.
    [InlineData(10, 10, true, TrafficLimit, 490, 9)] // Baseline arrivals, consumer held for 10 ms.
    [InlineData(10, 100, true, TrafficLimit, 490, 9)]
    [InlineData(10, 500, true, TrafficLimit, 490, 9)]
    public void SameVolumeSeparatesIngressBurstFromConsumerPause(int slices, int pausedUntilMs,
        bool observeSlices, int expectedPeak, long expectedLoss, int expectedFirstLossMs)
    {
        var clock = new QueueClock();
        var queue = new ApplicationAttribution(_ => new ProcessLifetime(DateTime.UnixEpoch, "fixture"), clock: clock);
        var samples = new List<(long Accepted, long Processed, long Rejected, long Depth)>(10);
        long attributedBytes = 0, unknownBytes = 0;
        int? firstLossMs = null;

        void DrainBatch()
        {
            var frame = queue.Drain("ready", 0, continuous: true);
            Assert.Equal(0, frame.EtwLost);
            foreach (var row in frame.Applications)
            {
                if (row.ProcessId == 0) unknownBytes += row.Upload;
                else
                {
                    Assert.Equal(Sender, row.ProcessId);
                    attributedBytes += row.Upload;
                }
            }
        }

        for (var ms = 0; ms < slices; ms++)
        {
            clock.Millisecond = ms;
            for (var index = 0; index < TrafficEvents / slices; index++)
                queue.Measure(Sender, clock.GetUtcNow().UtcDateTime, PacketBytes, upload: true);
            if (queue.QueueLost != 0) firstLossMs ??= ms;
            // Each simulated turn uses the production 512-event drain, four times.
            for (var batch = 0; ms >= pausedUntilMs && batch < 4 && queue.HasQueuedEvents; batch++)
                DrainBatch();

            if (observeSlices)
            {
                var counters = Counters(queue);
                samples.Add((counters["accepted"], counters["processed"], queue.QueueLost, counters["queueDepth"]));
            }
        }

        clock.Millisecond = Math.Max(slices, pausedUntilMs);
        while (queue.HasQueuedEvents) DrainBatch();
        var final = Counters(queue);
        Assert.Equal(expectedFirstLossMs, firstLossMs ?? -1);
        Assert.Equal(expectedPeak, final["queueHighWater"]);
        Assert.Equal(0, final["queueDepth"]);
        Assert.Equal(expectedLoss, queue.QueueLost);
        Assert.Equal(0, final["droppedLifecycle"]);
        Assert.Equal(TrafficEvents - expectedLoss, final["accepted"]);
        Assert.Equal(final["accepted"], final["processed"]);
        Assert.Equal(expectedLoss * PacketBytes, final["droppedUploadBytes"]);
        Assert.Equal(final["accepted"] * PacketBytes, attributedBytes + unknownBytes);
        if (expectedLoss == 0) Assert.Equal(0, unknownBytes);
        else Assert.True(unknownBytes > 0);
        if (observeSlices)
        {
            Assert.Equal(slices, samples.Count);
            for (var index = 0; index < samples.Count; index++)
            {
                var sample = samples[index];
                Assert.Equal((index + 1) * (TrafficEvents / slices), sample.Accepted + sample.Rejected);
                Assert.Equal(sample.Accepted - sample.Processed, sample.Depth);
            }
            if (pausedUntilMs > 0)
            {
                Assert.All(samples, sample => Assert.Equal(0, sample.Processed));
                Assert.Equal(pausedUntilMs, final["maximumQueueDelayMs"]);
            }
        }
    }

    [Fact]
    public void UploadOverflowAccountsForEveryRejectedByteAndKeepsLifecycleReserve()
    {
        const int excess = 6_816;
        const uint payload = 1_400;
        var clock = new QueueClock();
        var queue = new ApplicationAttribution(_ => new ProcessLifetime(DateTime.UnixEpoch, "fixture"), clock: clock);
        var now = clock.GetUtcNow().UtcDateTime;
        // A controlled overflow checks accounting independently of the actual arrival timing.
        for (var i = 0; i < TrafficLimit + excess; i++)
            queue.Measure(Sender, now, payload, upload: true);

        var peak = Counters(queue);
        Assert.Equal(TrafficLimit, peak["queueHighWater"]);
        Assert.Equal(TrafficLimit, peak["accepted"]);
        Assert.Equal(excess, queue.QueueLost);
        Assert.Equal(9_542_400, peak["droppedUploadBytes"]);
        Assert.Equal(0, peak["droppedDownloadBytes"]);
        Assert.Equal(TrafficLimit + 1, peak["overflowDepth"]);
        Assert.Equal(TrafficLimit, peak["overflowAccepted"]);
        Assert.Equal(0, peak["overflowProcessed"]);
        Assert.Equal(-1, peak["overflowDrainGapUs"]);

        for (var i = 0; i < 1_024; i++)
            queue.StopProcess(Sender + i, now, now);
        Assert.Equal(16_384, Counters(queue)["accepted"]);
        while (queue.HasQueuedEvents) queue.Drain("ready", 0, continuous: true);
        var final = Counters(queue);
        Assert.Equal(0, final["droppedLifecycle"]);
        Assert.Equal(final["accepted"], final["processed"]);
        Assert.Equal(excess, queue.QueueLost);
        Assert.Equal(peak["droppedUploadBytes"], final["droppedUploadBytes"]);
        Assert.Equal(peak["overflowDepth"], final["overflowDepth"]);
    }

    [Fact]
    public void FirstOverflowKeepsTheOriginalConsumerGapAndUtc()
    {
        var clock = new QueueClock { Millisecond = 1 };
        var queue = new ApplicationAttribution(_ => null, capacity: 16, clock: clock);
        queue.Measure(0, DateTime.UnixEpoch, 64, upload: false);
        queue.Drain("ready", 0, continuous: true);
        clock.Millisecond = 21;
        for (var i = 0; i < 16; i++)
            queue.Measure(0, DateTime.UnixEpoch, 64, upload: false);
        clock.Millisecond = 42;
        queue.Measure(0, DateTime.UnixEpoch, 64, upload: false);
        var counters = Counters(queue);
        Assert.Equal(21, counters["overflowUtcMs"]);
        Assert.Equal(20_000, counters["overflowDrainGapUs"]);
        Assert.Equal(1, counters["overflowProcessed"]);
        Assert.Equal(128, counters["droppedDownloadBytes"]);
    }

    private static Dictionary<string, long> Counters(ApplicationAttribution queue) =>
        queue.Diagnostics.Split("; ").Select(field => field.Split('=', 2))
            .Where(field => long.TryParse(field[1], CultureInfo.InvariantCulture, out _))
            .ToDictionary(field => field[0], field => long.Parse(field[1], CultureInfo.InvariantCulture));

    private sealed class QueueClock : TimeProvider
    {
        public int Millisecond { get; set; }
        public override long TimestampFrequency => 1_000;
        public override long GetTimestamp() => Millisecond;
        public override DateTimeOffset GetUtcNow() => DateTimeOffset.UnixEpoch.AddMilliseconds(Millisecond);
    }
}
