using System.Buffers.Binary;
using WireVanta.Abstractions;
using WireVanta.Modules.Traffic;
using WireVanta.Platform.Windows;
using Xunit;

namespace WireVanta.Service.Tests;

public sealed class TrafficTests
{
    [Theory]
    [InlineData(100)]
    [InlineData(500)]
    public async Task ADelayedConsumerKeepsAcceptedBytesAndProcessGeneration(int milliseconds)
    {
        const int pid = int.MaxValue - 1;
        var now = DateTime.UnixEpoch;
        var attribution = new ApplicationAttribution(_ => null, capacity: 32);
        attribution.StartProcess(pid, now, "fixture");
        attribution.Measure(pid, now.AddMilliseconds(1), 512, upload: true);
        await Task.Delay(milliseconds);
        attribution.Measure(pid, now.AddMilliseconds(2), 256, upload: false);

        var frame = attribution.Drain("ready", 0);
        Assert.Equal(new AppTraffic(pid, "fixture", 256, 512), Assert.Single(frame.Applications));
        Assert.Equal(0, frame.EtwLost);
        Assert.Equal(0, frame.QueueLost);
        Assert.Empty(attribution.Drain("ready", 0).Applications);
    }

    [Fact]
    public void AStalledConsumerAccountsForEveryRejectedTrafficObservation()
    {
        const int capacity = 16_384;
        const int offered = capacity + 3_596;
        const uint bytes = 512;
        var attribution = new ApplicationAttribution(_ => null, capacity);
        for (var index = 0; index < offered; index++)
        {
            attribution.Measure(0, DateTime.UnixEpoch, bytes, upload: true);
        }

        var frame = attribution.Drain("ready", 0);
        Assert.Equal(0, frame.EtwLost);
        Assert.Equal("degraded", frame.Status);
        Assert.Equal(offered * (long)bytes,
            frame.Applications.Sum(application => application.Upload) + frame.QueueLost * bytes);
        Assert.Equal(4_620, frame.QueueLost);
        Assert.Contains("queueHighWater=15360", attribution.Diagnostics);
        Assert.Empty(attribution.Drain("ready", 0).Applications);
    }

    [Fact]
    public void TrafficCannotConsumeTheLifecycleReserve()
    {
        var attribution = new ApplicationAttribution(_ => null, capacity: 32);
        var now = DateTime.UnixEpoch;
        for (var index = 0; index < 30; index++) attribution.Measure(0, now, 1, upload: true);
        attribution.StartProcess(10, now, "fixture");
        attribution.StopProcess(10, now, now.AddSeconds(1));

        Assert.Equal(0, attribution.Drain("ready", 0).QueueLost);
        Assert.Contains("queueHighWater=32", attribution.Diagnostics);
        Assert.Contains("processed=32", attribution.Diagnostics);
    }

    [Theory]
    [InlineData(System.Net.NetworkInformation.NetworkInterfaceType.Ethernet, 3, 0, "filter")]
    [InlineData(System.Net.NetworkInformation.NetworkInterfaceType.Ethernet, 1, 0, "ethernet")]
    [InlineData(System.Net.NetworkInformation.NetworkInterfaceType.Ethernet, 0, 0, "virtual")]
    [InlineData(System.Net.NetworkInformation.NetworkInterfaceType.Wireless80211, 1, 0, "wifi")]
    [InlineData(System.Net.NetworkInformation.NetworkInterfaceType.Loopback, 0, 0, "loopback")]
    [InlineData(System.Net.NetworkInformation.NetworkInterfaceType.Tunnel, 0, 1, "tunnel")]
    public void ClassifiesAdaptersByWindowsMetadata(System.Net.NetworkInformation.NetworkInterfaceType kind,
        byte flags, uint tunnel, string expected) => Assert.Equal(expected, WindowsAdapterCatalog.Classify(kind, flags, tunnel));

    [Fact]
    public void ReadsSharedWindowsCatalogAndLiveCounterIdentities()
    {
        var details = NetworkDetails.ReadAdapters();
        Assert.NotEmpty(details);
        Assert.All(details, item => Assert.Contains(item.Classification, new[] { "ethernet", "wifi", "physical", "tunnel", "virtual", "loopback" }));
        var counters = WindowsNetwork.ReadInterfaces();
        Assert.Contains(counters, row => details.Any(item => item.Id == row.Id && item.Classification == row.Classification));
    }

    [Theory]
    [InlineData(10, true)]
    [InlineData(11, false)]
    [InlineData(26, true)]
    [InlineData(27, false)]
    [InlineData(42, true)]
    [InlineData(43, false)]
    [InlineData(58, true)]
    [InlineData(59, false)]
    public void ReadsManifestPidAndUnsignedSizeForEachTrafficDirection(int eventId, bool isUpload)
    {
        Span<byte> payload = stackalloc byte[8];
        BinaryPrimitives.WriteInt32LittleEndian(payload, 567);
        BinaryPrimitives.WriteUInt32LittleEndian(payload[4..], uint.MaxValue);
        Assert.True(ApplicationMeter.TryReadNetwork(eventId, 0, payload, out var pid, out var bytes, out var upload));
        Assert.Equal(567, pid);
        Assert.Equal(uint.MaxValue, bytes);
        Assert.Equal(isUpload, upload);
        Assert.False(ApplicationMeter.TryReadNetwork(eventId, 0, payload[..7], out _, out _, out _));
        Assert.False(ApplicationMeter.TryReadNetwork(eventId, 1, payload, out _, out _, out _));
        Assert.False(ApplicationMeter.TryReadNetwork(14, 0, payload, out _, out _, out _));
        BinaryPrimitives.WriteUInt32LittleEndian(payload[4..], 0);
        Assert.False(ApplicationMeter.TryReadNetwork(eventId, 0, payload, out _, out _, out _));
    }

    [Fact]
    public void ReportsRawParserRejectionsAndRetainsBytesWithoutAPid()
    {
        using var meter = new ApplicationMeter();
        Span<byte> payload = stackalloc byte[8];
        payload.Clear();
        BinaryPrimitives.WriteUInt32LittleEndian(payload[4..], 128);
        meter.ObserveNetwork(26, 10, 0, payload, DateTime.UtcNow);
        meter.ObserveNetwork(59, 43, 0, payload, DateTime.UtcNow);
        meter.ObserveNetwork(26, 26, 0, payload, DateTime.UtcNow);
        meter.ObserveNetwork(14, 14, 0, payload, DateTime.UtcNow);
        meter.ObserveNetwork(10, 10, 1, payload, DateTime.UtcNow);
        meter.ObserveNetwork(11, 11, 0, payload[..7], DateTime.UtcNow);
        meter.ObserveNetwork(42, 42, 0, new byte[8], DateTime.UtcNow);
        var sample = meter.Drain();
        Assert.Equal(new AppTraffic(0, "Unknown", 128, 128), Assert.Single(sample.Applications));
        Assert.Equal("unavailable", sample.Status);
        Assert.Contains("networkRaw=7", meter.Diagnostics);
        Assert.Contains("id26=1", meter.Diagnostics);
        Assert.Contains("id59=1", meter.Diagnostics);
        Assert.Contains("unsupportedId=1; unsupportedSchema=3; invalidMeasurement=1", meter.Diagnostics);
        Assert.Contains("sentBytes=128; receivedBytes=128", meter.Diagnostics);
    }

    [Fact]
    public void UsesManifestLifecycleToAttributeBytesFromAnExitedProcess()
    {
        using var meter = new ApplicationMeter();
        const int pid = int.MaxValue - 1;
        var started = DateTime.UtcNow.AddSeconds(-3);
        var process = new byte[160];
        BinaryPrimitives.WriteInt32LittleEndian(process, pid);
        BinaryPrimitives.WriteInt64LittleEndian(process.AsSpan(12), started.ToFileTimeUtc());
        var stop = new byte[28];
        process.AsSpan(0, 20).CopyTo(stop);
        BinaryPrimitives.WriteInt64LittleEndian(stop.AsSpan(20), started.AddSeconds(1).ToFileTimeUtc());
        process[48] = 1;
        process[49] = 1;
        System.Text.Encoding.Unicode.GetBytes(@"C:\Fixtures\meter.exe").CopyTo(process, 60);
        var network = new byte[8];
        BinaryPrimitives.WriteInt32LittleEndian(network, pid);
        BinaryPrimitives.WriteUInt32LittleEndian(network.AsSpan(4), 512);

        meter.ObserveProcess(1, 1, 4, process, started);
        meter.ObserveNetwork(10, 10, 0, network, started.AddSeconds(1));
        meter.ObserveProcess(2, 2, 2, stop, started.AddSeconds(1));
        meter.ObserveNetwork(11, 11, 0, network, started.AddSeconds(2));
        meter.ObserveProcess(1, 1, 4, process.AsSpan(0, 51), started);
        meter.ObserveProcess(1, 2, 4, process, started);
        meter.ObserveProcess(1, 1, 5, process, started);
        Assert.Equal(new AppTraffic(pid, "meter", 0, 512), Assert.Single(meter.Drain().Applications));
        Assert.Equal(new AppTraffic(0, "Unknown", 512, 0), Assert.Single(meter.Drain().Applications));
        Assert.Contains("processRaw=5; processParsed=2; processRejected=3", meter.Diagnostics);
    }

    [Fact]
    public void MatchesLateAndReorderedBuffersToTheirExactPidLifetimes()
    {
        var now = DateTime.UtcNow.AddSeconds(-5);
        var attribution = new ApplicationAttribution(_ => null);
        attribution.Measure(6, now.AddMilliseconds(1), 100, true);
        Assert.Empty(attribution.Drain("ready", 0).Applications);
        attribution.StopProcess(6, now, now.AddMilliseconds(100));
        attribution.StartProcess(6, now, "old");
        attribution.StartProcess(6, now.AddSeconds(2), "new");
        attribution.StartProcess(6, now, "stale");
        attribution.Measure(6, now.AddMilliseconds(90), 120, false);
        attribution.Measure(6, now.AddSeconds(3), 600, false);
        attribution.StopProcess(6, now.AddSeconds(2), now.AddSeconds(3));
        attribution.Measure(6, now.AddSeconds(4), 80, true);
        attribution.Measure(6, now.AddSeconds(1), 90, false);
        var sample = attribution.Drain("ready", 0);
        Assert.Equal(new AppTraffic(6, "new", 600, 0), sample.Applications[0]);
        Assert.Equal(new AppTraffic(6, "old", 120, 100), sample.Applications[1]);
        Assert.Equal(new AppTraffic(0, "Unknown", 90, 80), Assert.Single(attribution.Drain("ready", 0).Applications));
        Assert.Contains("retiredMatches=3; lateMatches=1", attribution.Diagnostics);
        Assert.Contains("outsideLifetimeBytes=170", attribution.Diagnostics);
        Assert.Empty(attribution.Drain("ready", 0).Applications);
    }

    [Fact]
    public void QueueAndEtwLossInvalidateOnlyTheAffectedMeasurementsAndClearCachedIdentity()
    {
        var now = DateTime.UnixEpoch.AddMinutes(1);
        var lookupCount = 0;
        var attribution = new ApplicationAttribution(pid =>
        {
            lookupCount++;
            return pid == 4 ? new(now, "existing") : null;
        }, 2);
        attribution.Measure(4, now, 100, true);
        attribution.Measure(4, now, 600, false);
        attribution.Measure(0, now, 999, true);
        var overflow = attribution.Drain("ready", 0);
        Assert.Equal("degraded", overflow.Status);
        Assert.Equal(1, overflow.QueueLost);
        Assert.Equal(new AppTraffic(0, "Unknown", 600, 100), Assert.Single(overflow.Applications));
        Assert.Equal(0, lookupCount);

        attribution.Measure(4, now, 33, true);
        Assert.Equal(new AppTraffic(4, "existing", 0, 33), Assert.Single(attribution.Drain("ready", 0).Applications));
        attribution.Measure(4, now, 25, true);
        attribution.Measure(0, now, 10, false);
        var lost = attribution.Drain("ready", 3);
        Assert.Equal((3L, 1L), (lost.EtwLost, lost.QueueLost));
        Assert.Equal(new AppTraffic(0, "Unknown", 10, 25), Assert.Single(lost.Applications));
        attribution.Measure(4, now.AddMilliseconds(-1), 19, true);
        Assert.Empty(attribution.Drain("ready", 3).Applications);
        Assert.Equal(0, Assert.Single(attribution.Drain("ready", 3).Applications).ProcessId);
        Assert.Equal(3, lookupCount);
        Assert.Contains("lossBytes=735", attribution.Diagnostics);
    }

    [Fact]
    public void RetiredIdentityExpiresOnElapsedTimeEvenIfTheWallClockJumps()
    {
        var created = DateTime.UnixEpoch.AddMinutes(1);
        var clock = new IndependentClock { UtcNow = created.AddSeconds(2) };
        var attribution = new ApplicationAttribution(_ => null, clock: clock);
        attribution.StartProcess(70, created, "short", created);
        attribution.StopProcess(70, created, created.AddMilliseconds(100));
        Assert.Empty(attribution.Drain("ready", 0).Applications);

        clock.UtcNow += TimeSpan.FromMinutes(1);
        attribution.Measure(70, created.AddMilliseconds(90), 40, true);
        Assert.Equal(new AppTraffic(70, "short", 0, 40), Assert.Single(attribution.Drain("ready", 0).Applications));

        clock.Timestamp += TimeSpan.FromSeconds(10).Ticks;
        attribution.Measure(70, created.AddMilliseconds(90), 50, true);
        Assert.Empty(attribution.Drain("ready", 0).Applications);
        Assert.Equal(new AppTraffic(0, "Unknown", 0, 50), Assert.Single(attribution.Drain("ready", 0).Applications));
    }

    [Fact]
    public void PidReuseWithIndistinguishableTraceStartsIsUnknown()
    {
        var utc = DateTime.UnixEpoch.AddMinutes(1);
        var attribution = new ApplicationAttribution(_ => null);
        attribution.StartProcess(70, utc.AddMilliseconds(-2), "earlier", utc);
        attribution.StartProcess(70, utc.AddMilliseconds(-1), "later", utc);
        attribution.Measure(70, utc, 512, true);
        Assert.Empty(attribution.Drain("ready", 0).Applications);
        Assert.Equal(new AppTraffic(0, "Unknown", 0, 512), Assert.Single(attribution.Drain("ready", 0).Applications));
    }

    private sealed class IndependentClock : TimeProvider
    {
        public DateTimeOffset UtcNow { get; set; }
        public long Timestamp { get; set; }
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;
        public override DateTimeOffset GetUtcNow() => UtcNow;
        public override long GetTimestamp() => Timestamp;
    }

    [Theory]
    [InlineData(1, 1, 0, 4, 20)]
    [InlineData(1, 1, 1, 4, 24)]
    [InlineData(1, 1, 2, 4, 24)]
    [InlineData(1, 1, 3, 12, 60)]
    [InlineData(15, 0, 0, 4, 24)]
    [InlineData(15, 0, 1, 12, 60)]
    [InlineData(15, 0, 2, 12, 60)]
    public void AttributesNetworkEventsUsingEachSupportedStartOrRundownLayout(int id, int opcode, int version, int timeOffset, int nameOffset)
    {
        using var meter = new ApplicationMeter();
        var time = DateTime.UtcNow.AddSeconds(-1);
        var process = new byte[120];
        BinaryPrimitives.WriteInt32LittleEndian(process, 123);
        BinaryPrimitives.WriteInt64LittleEndian(process.AsSpan(timeOffset), time.ToFileTimeUtc());
        process[48] = 1;
        process[49] = 1;
        System.Text.Encoding.Unicode.GetBytes("worker.exe").CopyTo(process, nameOffset);
        var network = new byte[8];
        BinaryPrimitives.WriteInt32LittleEndian(network, 123);
        BinaryPrimitives.WriteUInt32LittleEndian(network.AsSpan(4), 46);
        meter.ObserveNetwork(43, 43, 0, network, time.AddMilliseconds(50));
        meter.ObserveProcess(id, opcode, version, process, id == 15 ? time.AddSeconds(2) : time);
        Assert.Equal(new AppTraffic(123, "worker", 46, 0), Assert.Single(meter.Drain().Applications));
    }

    [Fact]
    public void ReportsOnlyMonotonicMeasuredDeltaAndResetsAfterAGap()
    {
        var tracker = new AdapterRateTracker();
        var clock = TimeProvider.System;
        var first = new InterfaceCounters("adapter", "Ethernet", "Ethernet", true, 1000, 80, 1000000);
        Assert.Null(Assert.Single(tracker.Observe([first], 0, clock).Adapters).ReceiveBytesPerSecond);
        var sample = tracker.Observe([first with { Received = 1500, Sent = 100 }], clock.TimestampFrequency, clock);
        Assert.Equal(500, Assert.Single(sample.Adapters).ReceiveBytesPerSecond);
        Assert.Equal(20, Assert.Single(sample.Usage).Upload);
        Assert.Null(Assert.Single(tracker.Observe([first], clock.TimestampFrequency * 2, clock).Adapters).SendBytesPerSecond);
        Assert.Null(Assert.Single(tracker.Observe([first], clock.TimestampFrequency * 60, clock).Adapters).SendBytesPerSecond);
    }

    [Fact]
    public void NativeConnectionAndInterfaceTablesAreReadableInConsoleMode()
    {
        Assert.NotEmpty(WindowsNetwork.ReadInterfaces());
        var rows = WindowsNetwork.ReadConnections();
        Assert.InRange(rows.Count, 0, 200);
        Assert.All(rows, row =>
        {
            Assert.InRange(row.LocalPort, 0, 65535);
            Assert.True(System.Net.IPAddress.TryParse(row.LocalAddress, out _));
            if (row.Protocol == "UDP")
            {
                Assert.Null(row.RemoteAddress);
                Assert.Null(row.RemotePort);
            }
        });
    }

    [Fact]
    public void ActiveSocketOwnersAreCollectedSeparatelyFromDisplayRows()
    {
        using var socket = new System.Net.Sockets.UdpClient(new System.Net.IPEndPoint(System.Net.IPAddress.Loopback, 0));
        var rows = WindowsNetwork.ReadConnections(out var owners, 4);
        Assert.InRange(rows.Count, 1, 4);
        Assert.Contains(Environment.ProcessId, owners);
        Assert.Equal(owners.Count, owners.Distinct().Count());
        Assert.True(WindowsNetwork.IsLive(System.Net.NetworkInformation.TcpState.Listen));
        Assert.False(WindowsNetwork.IsLive(System.Net.NetworkInformation.TcpState.TimeWait));
    }
}
