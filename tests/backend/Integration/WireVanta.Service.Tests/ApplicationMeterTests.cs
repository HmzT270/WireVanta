using System.Buffers.Binary;
using System.ComponentModel;
using WireVanta.Abstractions;
using WireVanta.Platform.Windows;
using Xunit;

namespace WireVanta.Service.Tests;

public sealed class ApplicationMeterTests
{
    [Fact]
    public void ProcessTotalsSeparateSameNameAndPidAcrossGenerations()
    {
        using var meter = new ApplicationMeter();
        var first = DateTime.UnixEpoch.AddMinutes(1);
        var next = first.AddSeconds(1);
        const int pid = int.MaxValue;
        WriteProcess(meter, pid, first, first.AddMilliseconds(5), "worker");
        WriteTcp(meter, 10, pid, 0, 256, first.AddMilliseconds(10), sourcePort: 50100);
        WriteProcess(meter, pid, first, first.AddMilliseconds(15), "worker", stop: true);
        WriteProcess(meter, pid, next, next.AddMilliseconds(5), "worker");
        WriteTcp(meter, 10, pid, 0, 1024, next.AddMilliseconds(10), sourcePort: 50100);
        var legacy = meter.Drain();
        Assert.Equal(1280, Assert.Single(legacy.Applications).Upload);
        var generations = meter.ObservedProcesses.OrderBy(row => row.CreatedFileTime).ToArray();
        Assert.Equal(new[] { first.ToFileTimeUtc(), next.ToFileTimeUtc() }, generations.Select(row => row.CreatedFileTime));
        Assert.Equal(new long[] { 256, 1024 }, generations.Select(row => row.Upload));
    }

    [Fact]
    public void IndependentConsumerAccountsFor120SendersWithoutMergingProcessGenerations()
    {
        using var trace = new TraceSession();
        using var meter = new ApplicationMeter(_ => trace, continuous: true);
        meter.Start();
        var born = DateTime.UnixEpoch.AddMinutes(1);
        // Reuse fixture PIDs with distinct creation times and labels.
        for (var generation = 0; generation < 10; generation++)
        {
            var start = born.AddSeconds(generation);
            for (var sender = 0; sender < 12; sender++)
            {
                var pid = int.MaxValue - sender;
                WriteProcess(meter, pid, start, start.AddMilliseconds(5), $"sender-{generation}-{sender}");
                WriteTcp(meter, sender % 2 == 0 ? 10 : 26, pid, 0, 4096, start.AddMilliseconds(10),
                    sourcePort: (ushort)(50100 + sender));
                WriteProcess(meter, pid, start, start.AddMilliseconds(15), $"sender-{generation}-{sender}", stop: true);
            }
        }
        meter.Dispose();

        var frame = meter.Drain();
        Assert.Equal(0, frame.QueueLost);
        Assert.Equal(0, frame.EtwLost);
        Assert.Equal(120, frame.Applications.Count);
        Assert.All(frame.Applications, row => Assert.Equal(4096, row.Upload));
        for (var generation = 0; generation < 10; generation++)
        {
            for (var sender = 0; sender < 12; sender++)
            {
                Assert.Contains(frame.Applications, row => row.ProcessId == int.MaxValue - sender &&
                    row.Name == $"sender-{generation}-{sender}");
            }
        }
        Assert.Empty(meter.Drain().Applications);
    }

    [Theory]
    [InlineData(10)]
    [InlineData(26)]
    public async Task IndependentConsumerRetainsLateTcpForBothAddressFamilies(int sendId)
    {
        using var trace = new TraceSession();
        using var meter = new ApplicationMeter(_ => trace, continuous: true);
        meter.Start();
        var born = DateTime.UnixEpoch.AddMinutes(1);
        const int pid = int.MaxValue;
        WriteProcess(meter, pid, born, born.AddMilliseconds(5), "late");
        WriteProcess(meter, pid, born, born.AddMilliseconds(30), "late", stop: true);
        WriteTcp(meter, sendId + 2, pid, 0, 0, born.AddMilliseconds(20), sourcePort: 50100);
        WriteTcp(meter, sendId, pid, 0, 512, born.AddMilliseconds(38), sourcePort: 50100);

        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        while (!meter.Diagnostics.Contains("processed=4;", StringComparison.Ordinal))
            await Task.Delay(10, timeout.Token);
        Assert.Empty(meter.Drain().Applications);

        WriteTcp(meter, sendId + 3, pid, 0, 0, born.AddMilliseconds(60), sourcePort: 50100);
        while (true)
        {
            var sample = meter.Drain();
            if (sample.Applications.Count > 0)
            {
                Assert.Equal(new AppTraffic(pid, "late", 0, 512), Assert.Single(sample.Applications));
                Assert.Equal("endpoint-tuple", Assert.Single(meter.Recoveries).Witness);
                Assert.Equal(0, sample.QueueLost);
                break;
            }
            await Task.Delay(10, timeout.Token);
        }
    }

    [Theory]
    [InlineData(10, true)]
    [InlineData(10, false)]
    [InlineData(26, true)]
    [InlineData(26, false)]
    public void DocumentedEndpointFieldsProveLateTcpWhenConnectionIdIsUnavailable(int sendId, bool prefixOnly)
    {
        using var meter = new ApplicationMeter();
        var utc = DateTime.UnixEpoch.AddMinutes(1);
        const int pid = int.MaxValue;
        var prefix = prefixOnly ? sendId == 10 ? 20 : 44 : (int?)null;
        WriteProcess(meter, pid, utc, utc.AddMilliseconds(5), "sender");
        WriteTcp(meter, sendId + 3, pid, 0, 0, utc.AddMilliseconds(60), prefix, 50001);
        WriteTcp(meter, sendId + 2, pid, 0, 0, utc.AddMilliseconds(20), prefix, 50001);
        WriteProcess(meter, pid, utc, utc.AddMilliseconds(30), "sender", stop: true);
        WriteTcp(meter, sendId, pid, 0, 262144, utc.AddMilliseconds(38), prefix, 50001);

        var result = meter.Drain();
        Assert.Equal(new AppTraffic(pid, "sender", 0, 262144), Assert.Single(result.Applications));
        var proof = Assert.Single(meter.Recoveries);
        Assert.Equal("endpoint-tuple", proof.Witness);
        Assert.Equal("recovered-after-stop", proof.Reason);
        Assert.Equal(utc, proof.CreatedUtc);
        Assert.Equal(utc.AddMilliseconds(38), proof.NetworkUtc);
        Assert.Equal(utc.AddMilliseconds(20), proof.TcpOpenedUtc);
        Assert.Equal(utc.AddMilliseconds(60), proof.TcpClosedUtc);
        Assert.Contains(meter.NetworkSchema, row => row.Contains($"id={sendId};", StringComparison.Ordinal) &&
            row.Contains($"connid={(prefixOnly ? "Truncated" : "Zero")}; endpoints=True; outcome=send-with-identity", StringComparison.Ordinal));
        Assert.Empty(meter.Drain().Applications);
        Assert.Empty(meter.Recoveries);
    }

    [Theory]
    [InlineData(11, 0u)]
    [InlineData(11, 70u)]
    [InlineData(27, 0u)]
    [InlineData(27, 70u)]
    public void ReceiveDeliveredToAStoppedProcessSocketKeepsItsConnectionOwner(int receiveId, uint connection)
    {
        // Physical Phase 19 evidence: a 3.4 s process received 42 bytes 41 ms after its ETW stop, before disconnect.
        using var meter = new ApplicationMeter();
        var utc = DateTime.UnixEpoch.AddMinutes(1);
        const int pid = int.MaxValue;
        WriteProcess(meter, pid, utc, utc.AddMilliseconds(5), "client");
        WriteTcp(meter, receiveId + 1, pid, connection, 0, utc.AddMilliseconds(20), sourcePort: 50001);
        WriteTcp(meter, receiveId + 2, pid, connection, 0, utc.AddMilliseconds(90), sourcePort: 50001);
        WriteProcess(meter, pid, utc, utc.AddMilliseconds(30), "client", stop: true);
        WriteTcp(meter, receiveId, pid, connection, 42, utc.AddMilliseconds(71), sourcePort: 50001);

        Assert.Equal(new AppTraffic(pid, "client", 42, 0), Assert.Single(meter.Drain().Applications));
        var proof = Assert.Single(meter.Recoveries);
        Assert.Equal("recovered-after-stop", proof.Reason);
        Assert.Equal("endpoint-tuple", proof.Witness);
        Assert.Equal(receiveId, proof.EventId);
        Assert.False(proof.Upload);
        Assert.Equal(utc.AddMilliseconds(20), proof.TcpOpenedUtc);
        Assert.Equal(utc.AddMilliseconds(90), proof.TcpClosedUtc);
        Assert.Contains("tcpReceivesWithIdentity=1;", meter.Diagnostics, StringComparison.Ordinal);
        Assert.Contains("tcpLifetimeMatches=1;", meter.Diagnostics, StringComparison.Ordinal);
        Assert.Empty(meter.Rejections);
    }

    [Theory]
    [InlineData(11, 20, 60, 50001, "data-at-or-after-disconnect")]
    [InlineData(27, 20, 60, 50001, "data-at-or-after-disconnect")]
    [InlineData(11, null, 90, 50001, "connection-open-missing")]
    [InlineData(27, 20, 90, 50003, "connection-open-missing")]
    [InlineData(11, 2, 90, 50001, "open-outside-process-lifetime")]
    public void ReceiveAfterStopNeedsTheSameConnectionWindowAsASend(int receiveId, int? open, int close, ushort port, string witness)
    {
        using var meter = new ApplicationMeter();
        var utc = DateTime.UnixEpoch.AddMinutes(1);
        const int pid = int.MaxValue;
        WriteProcess(meter, pid, utc, utc.AddMilliseconds(5), "client");
        if (open is { } opened) WriteTcp(meter, receiveId + 1, pid, 0, 0, utc.AddMilliseconds(opened), sourcePort: 50001);
        WriteTcp(meter, receiveId + 2, pid, 0, 0, utc.AddMilliseconds(close), sourcePort: 50001);
        WriteProcess(meter, pid, utc, utc.AddMilliseconds(30), "client", stop: true);
        WriteTcp(meter, receiveId, pid, 0, 42, utc.AddMilliseconds(71), sourcePort: port);

        Assert.Empty(meter.Drain().Applications);
        Assert.Equal(new AppTraffic(0, "Unknown", 42, 0), Assert.Single(meter.Drain().Applications));
        var rejected = Assert.Single(meter.Rejections);
        Assert.Equal("after-stop", rejected.Reason);
        Assert.Equal(witness, rejected.Witness);
        Assert.Empty(meter.Recoveries);
    }

    [Theory]
    [InlineData(43)]
    [InlineData(59)]
    public void UdpAfterStopHasNoConnectionWitness(int receiveId)
    {
        using var meter = new ApplicationMeter();
        var utc = DateTime.UnixEpoch.AddMinutes(1);
        const int pid = int.MaxValue;
        WriteProcess(meter, pid, utc, utc.AddMilliseconds(5), "client");
        WriteProcess(meter, pid, utc, utc.AddMilliseconds(30), "client", stop: true);
        WriteTcp(meter, receiveId, pid, 0, 42, utc.AddMilliseconds(71));

        Assert.Empty(meter.Drain().Applications);
        Assert.Equal(new AppTraffic(0, "Unknown", 42, 0), Assert.Single(meter.Drain().Applications));
        Assert.Equal("not-tcp-data", Assert.Single(meter.Rejections).Witness);
    }

    [Theory]
    [InlineData(10)]
    [InlineData(26)]
    public void TcpBurstRetainsProvenConnectionOwnerAfterProcessStop(int delayedProtocol)
    {
        using var meter = new ApplicationMeter();
        var origin = DateTime.UtcNow.AddMinutes(-1);
        var modes = new[] { 10, 42, 26, 58 };
        for (var round = 0; round < 8; round++)
        {
            var t = origin.AddSeconds(round);
            const int firstPid = int.MaxValue - 100;
            var expected = new Dictionary<int, (string Name, long Bytes)>();
            for (var sender = 0; sender < 12; sender++)
            {
                var id = modes[(sender + round) % modes.Length];
                var tcp = id is 10 or 26;
                var pid = firstPid + sender;
                var name = $"sender{round}";
                var size = tcp ? 262144u : 32768u;
                var delayed = id == delayedProtocol && sender < 8;
                var conn = (uint)(100 + sender);
                expected.Add(pid, (name, size));
                WriteProcess(meter, pid, t, t.AddMilliseconds(10), name);

                if (tcp)
                {
                    // Connect and disconnect can arrive after a send callback. They are
                    // ordered by their ETW headers. Both failures carry the full TCP payload.
                    var port = (ushort)(50010 + 12 * round + sender);
                    WriteTcp(meter, id + 3, pid, conn, 0, t.AddMilliseconds(60), sourcePort: port);
                    WriteTcp(meter, id, pid, conn, size, t.AddMilliseconds(delayed ? 40 : 25), sourcePort: port);
                    WriteTcp(meter, id + 2, pid, conn, 0, t.AddMilliseconds(20), sourcePort: port);
                }
                else WriteTcp(meter, id, pid, 0, size, t.AddMilliseconds(25));
                WriteProcess(meter, pid, t, t.AddMilliseconds(30), name, stop: true);
            }
            var sample = meter.Drain();
            var settled = meter.Drain();
            Assert.True(sample.Applications.Sum(app => app.Upload) == 1769472,
                $"round={round}; {meter.Diagnostics}; {string.Join(", ", meter.Rejections)}");
            Assert.Equal(12, sample.Applications.Count);
            foreach (var app in sample.Applications)
            {
                var (name, bytes) = expected[app.ProcessId];
                Assert.Equal(name, app.Name);
                Assert.Equal(bytes, app.Upload);
            }
            Assert.Empty(settled.Applications);
        }
    }

    [Theory]
    [InlineData(5, 20, 60, 70, 70, null, "before-start")]
    [InlineData(40, 20, 35, 70, 70, null, "after-stop")]
    [InlineData(40, 35, 60, 70, 70, null, "after-stop")]
    [InlineData(40, 20, 60, 70, 71, null, "after-stop")]
    [InlineData(40, 20, 60, 70, 70, 35, "after-stop")]
    [InlineData(40, 20, null, 70, 70, null, "after-stop")]
    public void DelayedTcpRequiresAValidConnectionWindow(int send, int open, int? close, uint connection, uint sendConnection,
        int? length, string reason)
    {
        using var meter = new ApplicationMeter();
        var t = DateTime.UtcNow.AddMinutes(-1);
        const int pid = int.MaxValue;
        WriteProcess(meter, pid, t, t.AddMilliseconds(10), "exit");
        WriteTcp(meter, 12, pid, connection, 0, t.AddMilliseconds(open));
        if (close is { } end) WriteTcp(meter, 13, pid, connection, 0, t.AddMilliseconds(end));
        WriteProcess(meter, pid, t, t.AddMilliseconds(30), "exit", stop: true);
        WriteTcp(meter, 10, pid, sendConnection, 262144, t.AddMilliseconds(send), length);

        Assert.Empty(meter.Drain().Applications);
        Assert.Equal(new AppTraffic(0, "Unknown", 0, 262144), Assert.Single(meter.Drain().Applications));
        var rejected = Assert.Single(meter.Rejections);
        Assert.Equal(reason, rejected.Reason);
        Assert.Equal(pid, rejected.ProcessId);
        Assert.Equal(10, rejected.EventId);
        Assert.Equal(t, rejected.CreatedUtc);
        Assert.Equal(t.AddMilliseconds(send), rejected.NetworkUtc);
        Assert.Equal(t.AddMilliseconds(10), rejected.TraceStartUtc);
        Assert.Equal(t.AddMilliseconds(30), rejected.TraceStopUtc);
        if (connection == sendConnection && length is null) Assert.Equal(t.AddMilliseconds(open), rejected.TcpOpenedUtc);
        else Assert.Null(rejected.TcpOpenedUtc);
    }

    [Fact]
    public void RetriedSendCanUseDisconnectAndConnectDeliveredInDifferentDrains()
    {
        using var meter = new ApplicationMeter();
        var t = DateTime.UtcNow.AddMinutes(-1);
        const int pid = int.MaxValue;
        WriteProcess(meter, pid, t, t.AddMilliseconds(10), "sender");
        WriteProcess(meter, pid, t, t.AddMilliseconds(30), "sender", stop: true);
        WriteTcp(meter, 13, pid, 70, 0, t.AddMilliseconds(60));
        WriteTcp(meter, 10, pid, 70, 262144, t.AddMilliseconds(40));
        Assert.Empty(meter.Drain().Applications);
        WriteTcp(meter, 12, pid, 70, 0, t.AddMilliseconds(20));
        Assert.Equal(new AppTraffic(pid, "sender", 0, 262144), Assert.Single(meter.Drain().Applications));
        Assert.Contains("lateMatches=1", meter.Diagnostics);
        Assert.Contains("tcpLifetimeMatches=1", meter.Diagnostics);
        Assert.Empty(meter.Rejections);
    }

    [Fact]
    public void ReusedPidCannotInheritAnEarlierGenerationsConnection()
    {
        using var meter = new ApplicationMeter();
        var t = DateTime.UtcNow.AddMinutes(-1);
        const int pid = int.MaxValue;
        WriteProcess(meter, pid, t, t.AddMilliseconds(10), "first");
        WriteTcp(meter, 12, pid, 70, 0, t.AddMilliseconds(20));
        WriteProcess(meter, pid, t, t.AddMilliseconds(30), "first", stop: true);
        WriteProcess(meter, pid, t.AddMilliseconds(35), t.AddMilliseconds(40), "next");
        WriteTcp(meter, 13, pid, 70, 0, t.AddMilliseconds(60));
        WriteTcp(meter, 10, pid, 70, 262144, t.AddMilliseconds(50));
        WriteTcp(meter, 26, pid, 70, 40, t.AddMilliseconds(50)); // Same key on IPv6 is unrelated.
        Assert.Equal(new AppTraffic(pid, "next", 0, 40), Assert.Single(meter.Drain().Applications));
        Assert.Equal(new AppTraffic(0, "Unknown", 0, 262144), Assert.Single(meter.Drain().Applications));
        Assert.Equal("connection-before-generation", Assert.Single(meter.Rejections).Reason);

        WriteTcp(meter, 12, pid, 71, 0, t.AddMilliseconds(65));
        WriteTcp(meter, 10, pid, 71, 512, t.AddMilliseconds(70));
        Assert.Equal(new AppTraffic(pid, "next", 0, 512), Assert.Single(meter.Drain().Applications));
    }

    [Fact]
    public void RejectionSamplesAreBoundedWithoutDroppingUnknownBytes()
    {
        using var meter = new ApplicationMeter();
        var t = DateTime.UtcNow.AddMinutes(-1);
        for (var i = 0; i < 40; i++)
        {
            var pid = int.MaxValue - i;
            WriteProcess(meter, pid, t, t.AddMilliseconds(10), "sender");
            WriteProcess(meter, pid, t, t.AddMilliseconds(30), "sender", stop: true);
            WriteTcp(meter, 10, pid, 0, 8, t.AddMilliseconds(40));
            WriteTcp(meter, 10, pid, 0, 8, t.AddMilliseconds(41));
        }
        Assert.Empty(meter.Drain().Applications);
        Assert.Equal(new AppTraffic(0, "Unknown", 0, 640), Assert.Single(meter.Drain().Applications));
        Assert.Equal(32, meter.Rejections.Count);
        Assert.Equal(32, meter.Rejections.Select(row => row.ProcessId).Distinct().Count());
        Assert.Contains("rejectionOmissions=48", meter.Diagnostics);
        Assert.Empty(meter.Drain().Applications);
        Assert.Empty(meter.Rejections);
    }

    [Fact]
    public void UnsupportedTcpMetadataCannotProveConnectionOwnership()
    {
        using var meter = new ApplicationMeter();
        var t = DateTime.UtcNow.AddMinutes(-1);
        const int pid = int.MaxValue;
        var open = new byte[68];
        BinaryPrimitives.WriteInt32LittleEndian(open, pid);
        BinaryPrimitives.WriteUInt32LittleEndian(open.AsSpan(64), 70);
        WriteProcess(meter, pid, t, t.AddMilliseconds(10), "sender");
        meter.ObserveNetwork(28, 10, 0, open, t.AddMilliseconds(20)); // Wrong opcode.
        meter.ObserveNetwork(28, 12, 1, open, t.AddMilliseconds(20)); // Unsupported version.
        meter.ObserveNetwork(28, 12, 0, open.AsSpan(0, 67), t.AddMilliseconds(20)); // Partial key.
        WriteTcp(meter, 28, pid, 0, 0, t.AddMilliseconds(20));
        WriteProcess(meter, pid, t, t.AddMilliseconds(30), "sender", stop: true);
        WriteTcp(meter, 29, pid, 70, 0, t.AddMilliseconds(60));
        WriteTcp(meter, 26, pid, 70, 262144, t.AddMilliseconds(40));

        Assert.Empty(meter.Drain().Applications);
        Assert.Equal(new AppTraffic(0, "Unknown", 0, 262144), Assert.Single(meter.Drain().Applications));
        var rejection = Assert.Single(meter.Rejections);
        Assert.Null(rejection.TcpOpenedUtc);
        Assert.Equal(t.AddMilliseconds(60), rejection.TcpClosedUtc);
        Assert.Contains("unsupportedSchema=2", meter.Diagnostics);
        Assert.Contains("tcpOpens=0; tcpCloses=1; tcpSendsWithConnection=1", meter.Diagnostics);
        Assert.Contains(meter.NetworkSchema, row => row.Contains("outcome=opcode-mismatch", StringComparison.Ordinal));
        Assert.Contains(meter.NetworkSchema, row => row.Contains("outcome=version-unsupported", StringComparison.Ordinal));
        Assert.Contains(meter.NetworkSchema, row => row.Contains("connid=Truncated; endpoints=False; outcome=boundary-no-identity", StringComparison.Ordinal));
        Assert.Contains(meter.NetworkSchema, row => row.Contains("connid=Zero; endpoints=False; outcome=boundary-no-identity", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(0, 0, 0, 50003, "connection-open-missing")]
    [InlineData(70, 70, 70, 50003, "connection-open-missing")]
    [InlineData(70, 71, 70, 50001, "conflicting-connection-id")]
    [InlineData(70, 0, 71, 50001, "conflicting-connection-id")]
    public void EndpointMatchingDoesNotGuessDifferentSocketsOrConflictingIds(uint openId, uint closeId, uint sendId,
        ushort sourcePort, string witness)
    {
        using var meter = new ApplicationMeter();
        var t = DateTime.UnixEpoch.AddMinutes(1);
        const int pid = int.MaxValue;
        WriteProcess(meter, pid, t, t.AddMilliseconds(5), "sender");
        WriteTcp(meter, 28, pid, openId, 0, t.AddMilliseconds(20), sourcePort: 50001);
        WriteTcp(meter, 29, pid, closeId, 0, t.AddMilliseconds(60), sourcePort: 50001);
        WriteProcess(meter, pid, t, t.AddMilliseconds(30), "sender", stop: true);
        WriteTcp(meter, 26, pid, sendId, 262144, t.AddMilliseconds(38), sourcePort: sourcePort);

        Assert.Empty(meter.Drain().Applications);
        Assert.Equal(new AppTraffic(0, "Unknown", 0, 262144), Assert.Single(meter.Drain().Applications));
        Assert.Equal(witness, Assert.Single(meter.Rejections).Witness);
        Assert.Empty(meter.Recoveries);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(70)]
    public void ReusedExactFlowCannotProveAUniqueAfterStopOwner(uint id)
    {
        using var meter = new ApplicationMeter();
        var t = DateTime.UnixEpoch.AddMinutes(1);
        const int pid = int.MaxValue;
        // The later generation's records are delivered first.
        for (var run = 1; run >= 0; run--)
        {
            var utc = t.AddMilliseconds(100 * run);
            WriteProcess(meter, pid, utc, utc.AddMilliseconds(5), $"sender{run}");
            WriteTcp(meter, 12, pid, id, 0, utc.AddMilliseconds(20), sourcePort: 50001);
            WriteProcess(meter, pid, utc, utc.AddMilliseconds(30), $"sender{run}", stop: true);
            WriteTcp(meter, 13, pid, id, 0, utc.AddMilliseconds(60), sourcePort: 50001);
        }
        WriteTcp(meter, 10, pid, id, 262144, t.AddMilliseconds(138), sourcePort: 50001);

        Assert.Empty(meter.Drain().Applications);
        Assert.Equal(new AppTraffic(0, "Unknown", 0, 262144), Assert.Single(meter.Drain().Applications));
        Assert.Empty(meter.Recoveries);
        Assert.Equal("connection-before-generation", Assert.Single(meter.Rejections).Reason);
    }

    [Fact]
    public void OverlappingProcessGenerationsCannotProveAnAfterStopOwner()
    {
        using var meter = new ApplicationMeter();
        var t = DateTime.UnixEpoch.AddMinutes(1);
        const int pid = int.MaxValue;
        WriteProcess(meter, pid, t, t.AddMilliseconds(5), "first");
        WriteProcess(meter, pid, t, t.AddMilliseconds(35), "first", stop: true);
        var second = t.AddMilliseconds(1);
        WriteProcess(meter, pid, second, t.AddMilliseconds(10), "second");
        WriteProcess(meter, pid, second, t.AddMilliseconds(30), "second", stop: true);
        WriteTcp(meter, 12, pid, 0, 0, t.AddMilliseconds(20), sourcePort: 50001);
        WriteTcp(meter, 13, pid, 0, 0, t.AddMilliseconds(60), sourcePort: 50001);
        WriteTcp(meter, 10, pid, 0, 262144, t.AddMilliseconds(38), sourcePort: 50001);

        Assert.Empty(meter.Drain().Applications);
        Assert.Equal(new AppTraffic(0, "Unknown", 0, 262144), Assert.Single(meter.Drain().Applications));
        Assert.Equal("conflicting-process-generation", Assert.Single(meter.Rejections).Witness);
    }

    [Theory]
    [InlineData(10, 100, 36)]
    [InlineData(11, 100, 28)]
    [InlineData(27, 100, 52)]
    [InlineData(12, 100, 44)]
    [InlineData(13, 100, 28)]
    [InlineData(26, 59, 59)]
    [InlineData(28, 100, 68)]
    [InlineData(29, 100, 52)]
    [InlineData(58, 100, 8)]
    [InlineData(26, 0, 0)]
    public void NativeConsumerCopiesOnlyTheNecessaryPrefixWithoutMaskingActualLength(int eventId, int rawLength, int copyLength)
    {
        Assert.Equal(copyLength, ApplicationMeter.PayloadLengthToCopy(ApplicationMeter.NetworkProvider, eventId, rawLength));
        Assert.Equal(rawLength, ApplicationMeter.PayloadLengthToCopy(ApplicationMeter.ProcessProvider, eventId, rawLength));
        Assert.Equal(-1, ApplicationMeter.PayloadLengthToCopy(Guid.Empty, eventId, rawLength));
    }

    [Fact]
    public void DescriptorEvidenceIsBoundedAndDistinguishesByteRejections()
    {
        using var meter = new ApplicationMeter();
        var t = DateTime.UnixEpoch.AddMinutes(1);
        var data = new byte[8];
        BinaryPrimitives.WriteInt32LittleEndian(data, -1);
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(4), 2);
        meter.ObserveNetwork(10, 10, 0, data, t, new(4, 0x8000000000000010, 36));
        BinaryPrimitives.WriteInt32LittleEndian(data, int.MaxValue);
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(4), 0);
        meter.ObserveNetwork(10, 10, 0, data, t);
        meter.ObserveNetwork(12, 12, 0, data.AsSpan(0, 7), t);
        data.AsSpan().Clear();
        meter.ObserveNetwork(12, 12, 0, data, t);
        for (var id = 100; id < 170; id++) meter.ObserveNetwork(id, id, 0, data, t);
        meter.ObserveNetwork(100, 100, 0, data, t);

        Assert.Equal(65, meter.NetworkSchema.Count);
        Assert.Contains(meter.NetworkSchema, row => row.Contains("level=4; keywords=0x8000000000000010; length=36", StringComparison.Ordinal) &&
            row.Contains("outcome=invalid-measurement-pid", StringComparison.Ordinal));
        Assert.Contains(meter.NetworkSchema, row => row.Contains("outcome=zero-byte-measurement", StringComparison.Ordinal));
        Assert.Contains(meter.NetworkSchema, row => row.Contains("outcome=prefix-truncated", StringComparison.Ordinal));
        Assert.Contains(meter.NetworkSchema, row => row.Contains("outcome=boundary-no-pid", StringComparison.Ordinal));
        Assert.Contains(meter.NetworkSchema, row => row.StartsWith("id=100;", StringComparison.Ordinal) && row.EndsWith("count=2", StringComparison.Ordinal));
        Assert.Contains("omittedShapeEvents=10", meter.NetworkSchema);
    }

    [Theory]
    [InlineData("fe80::1", "::1")]
    [InlineData("::1", "fe80::2")]
    [InlineData("ff02::1", "::1")]
    [InlineData("::1", "::")]
    public void IncompleteOrScopedIpv6CannotSupplyAnEndpointIdentity(string destination, string source)
    {
        var payload = new byte[60];
        System.Net.IPAddress.Parse(destination).GetAddressBytes().CopyTo(payload, 8);
        System.Net.IPAddress.Parse(source).GetAddressBytes().CopyTo(payload, 24);
        BinaryPrimitives.WriteUInt16BigEndian(payload.AsSpan(40), 50002);
        BinaryPrimitives.WriteUInt16BigEndian(payload.AsSpan(42), 50001);
        var noKey = TcpEventIdentity.Read(26, payload);
        Assert.False(noKey.IsKnown);
        Assert.Equal(TcpIdField.Zero, noKey.IdField);

        BinaryPrimitives.WriteUInt32LittleEndian(payload.AsSpan(56), 85);
        var withId = TcpEventIdentity.Read(26, payload);
        Assert.True(withId.IsKnown);
        Assert.False(withId.Endpoints.IsComplete);
        Assert.Equal(85u, withId.Id);
    }

    [Fact]
    public void AmbiguousTcpKeyDoesNotExtendAStoppedProcessesLifetime()
    {
        using var meter = new ApplicationMeter();
        var t = DateTime.UtcNow.AddMinutes(-1);
        const int pid = int.MaxValue;
        WriteProcess(meter, pid, t, t.AddMilliseconds(10), "sender");
        WriteTcp(meter, 12, pid, 70, 0, t.AddMilliseconds(20));
        WriteProcess(meter, pid, t, t.AddMilliseconds(30), "sender", stop: true);
        for (var i = 0; i < 5; i++) WriteTcp(meter, 13, pid, 70, 0, t.AddMilliseconds(60 + i));
        WriteTcp(meter, 10, pid, 70, 262144, t.AddMilliseconds(40));

        Assert.Empty(meter.Drain().Applications);
        Assert.Equal(new AppTraffic(0, "Unknown", 0, 262144), Assert.Single(meter.Drain().Applications));
        Assert.Equal("after-stop", Assert.Single(meter.Rejections).Reason);
        Assert.Contains("tcpLifetimeMatches=0", meter.Diagnostics);
    }

    internal static void WriteProcess(ApplicationMeter meter, int pid, DateTime created, DateTime eventUtc, string image, bool stop = false)
    {
        var bytes = new byte[110];
        BinaryPrimitives.WriteInt32LittleEndian(bytes, pid);
        BinaryPrimitives.WriteInt64LittleEndian(bytes.AsSpan(4), created.ToFileTimeUtc());
        if (stop)
        {
            BinaryPrimitives.WriteInt64LittleEndian(bytes.AsSpan(12), created.AddMilliseconds(20).ToFileTimeUtc());
            System.Text.Encoding.ASCII.GetBytes(image + ".exe").CopyTo(bytes, 48);
        }
        else System.Text.Encoding.Unicode.GetBytes(image + ".exe").CopyTo(bytes, 20);
        var id = stop ? 2 : 1;
        meter.ObserveProcess(id, id, 0, bytes, eventUtc);
    }

    private static void WriteTcp(ApplicationMeter meter, int id, int pid, uint connection, uint size, DateTime utc,
        int? length = null, ushort sourcePort = 0)
    {
        var opcode = id is >= 26 and <= 29 or 58 or 59 ? id - 16 : id;
        var offset = opcode switch { 10 => 32, 11 => 24, 12 => 40, 13 => 24, _ => 4 };
        if (id is >= 26 and <= 29) offset += 24;
        var bytes = new byte[offset + 4];
        BinaryPrimitives.WriteInt32LittleEndian(bytes, pid);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(4), size);
        if (sourcePort != 0)
        {
            // Windows Kernel-Network manifest v0 declares daddr, saddr, dport, sport in this order.
            var ipv6 = id is >= 26 and <= 29;
            var addressLength = ipv6 ? 16 : 4;
            var loopback = ipv6 ? System.Net.IPAddress.IPv6Loopback : System.Net.IPAddress.Loopback;
            loopback.GetAddressBytes().CopyTo(bytes, 8);
            loopback.GetAddressBytes().CopyTo(bytes, 8 + addressLength);
            var ports = bytes.AsSpan(8 + 2 * addressLength);
            BinaryPrimitives.WriteUInt16BigEndian(ports, 50002);
            BinaryPrimitives.WriteUInt16BigEndian(ports[2..], sourcePort);
        }
        if (connection != 0) BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(offset), connection);
        meter.ObserveNetwork(id, opcode, 0, bytes.AsSpan(0, length ?? bytes.Length), utc);
    }

    [Theory]
    [InlineData(10, 11, 1)]
    [InlineData(42, 43, 1)]
    [InlineData(26, 27, 1)]
    [InlineData(58, 59, 1)]
    [InlineData(10, 11, 12)]
    public void ProcessAndNetworkOrderingUsesEtwHeadersInsteadOfPayloadExitTime(int send, int receive, int senders)
    {
        using var trace = new TraceSession();
        using var meter = new ApplicationMeter(_ => trace);
        meter.Start();
        Assert.True(meter.IsSubscribed);
        var utc = DateTime.UtcNow;
        const int receiver = int.MaxValue - 1;
        WriteStart(receiver, utc.AddMilliseconds(200), utc, "receiver.exe");
        for (var index = 0; index < senders; index++)
        {
            var sender = receiver - index - 1;
            var shortName = "sender.exe";
            WriteStart(sender, utc, utc.AddMilliseconds(10), shortName);
            var stop = new byte[28];
            BinaryPrimitives.WriteInt32LittleEndian(stop, sender);
            BinaryPrimitives.WriteInt64LittleEndian(stop.AsSpan(12), utc.ToFileTimeUtc());
            BinaryPrimitives.WriteInt64LittleEndian(stop.AsSpan(20), utc.AddMilliseconds(50).ToFileTimeUtc());
            trace.Handler!(ApplicationMeter.ProcessProvider, 2, 2, 2, utc.AddMilliseconds(150), stop);
            WriteNetwork(send, sender, 8192);
            WriteNetwork(receive, receiver, 8192);
        }
        var sample = meter.Drain();
        Assert.Equal(senders * 8192, sample.Applications.Where(app => app.Name == "sender").Sum(app => app.Upload));
        Assert.Equal(senders * 8192, sample.Applications.Single(app => app.ProcessId == receiver).Download);
        Assert.Empty(meter.Drain().Applications);

        void WriteStart(int pid, DateTime created, DateTime eventUtc, string name)
        {
            var start = new byte[100];
            BinaryPrimitives.WriteInt32LittleEndian(start, pid);
            BinaryPrimitives.WriteInt64LittleEndian(start.AsSpan(4), created.ToFileTimeUtc());
            System.Text.Encoding.Unicode.GetBytes(name).CopyTo(start, 20);
            trace.Handler!(ApplicationMeter.ProcessProvider, 1, 1, 0, eventUtc, start);
        }

        void WriteNetwork(int id, int pid, uint size)
        {
            var payload = new byte[8];
            BinaryPrimitives.WriteInt32LittleEndian(payload, pid);
            BinaryPrimitives.WriteUInt32LittleEndian(payload.AsSpan(4), size);
            var opcode = id is 26 or 27 or 58 or 59 ? id - 16 : id;
            trace.Handler!(ApplicationMeter.NetworkProvider, id, opcode, 0, utc.AddMilliseconds(100), payload);
        }
    }

    [Fact]
    public void SubscriptionBecomesReadyOnlyAfterMeasurementAndReportsLoss()
    {
        using var trace = new TraceSession();
        string? name = null;
        using var meter = new ApplicationMeter(sessionName =>
        {
            name = sessionName;
            return trace;
        });
        meter.Start();
        Assert.StartsWith("WireVanta.Traffic.", name);
        Assert.Equal(new[] { (ApplicationMeter.NetworkProvider, 0x30UL), (ApplicationMeter.ProcessProvider, 0x10UL) }, trace.Enabled);
        Assert.Equal(new[] { 10, 11, 12, 13, 26, 27, 28, 29, 42, 43, 58, 59 }, trace.EventIds[0]);
        Assert.Null(trace.EventIds[1]);
        Assert.Contains("networkEventFilter=kernel-event-id;", meter.Diagnostics);
        Assert.Equal("starting", meter.Drain().Status);
        Assert.Throws<InvalidOperationException>(meter.Start);

        using var current = System.Diagnostics.Process.GetCurrentProcess();
        var bytes = new byte[8];
        BinaryPrimitives.WriteInt32LittleEndian(bytes, current.Id);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(4), 300);
        trace.Handler!(Guid.Empty, 10, 10, 0, DateTime.UtcNow, bytes);
        trace.Handler!(ApplicationMeter.ProcessProvider, 1, 1, 99, DateTime.UtcNow, bytes);
        trace.Handler!(ApplicationMeter.NetworkProvider, 10, 10, 0, DateTime.UtcNow, bytes);
        var measured = meter.Drain();
        Assert.Equal("ready", measured.Status);
        Assert.Equal(new AppTraffic(current.Id, current.ProcessName, 0, 300), Assert.Single(measured.Applications));
        trace.EventsLost = 2;
        trace.Handler!(ApplicationMeter.NetworkProvider, 11, 11, 0, DateTime.UtcNow, bytes);
        var degraded = meter.Drain();
        Assert.Equal("degraded", degraded.Status);
        Assert.Equal(2, degraded.EtwLost);
        Assert.Equal(new AppTraffic(0, "Unknown", 300, 0), Assert.Single(degraded.Applications));
        meter.Dispose();
        meter.Dispose();
        Assert.True(trace.Stopped);
        Assert.Null(meter.Failure);
        Assert.Throws<ObjectDisposedException>(meter.Start);
    }

    [Theory]
    [InlineData(0, 4, 48)]
    [InlineData(1, 4, 76)]
    [InlineData(2, 12, 84)]
    public void LateStopMetadataNamesTheExactProcessBeforeItsEtwStop(int version, int timeOffset, int imageOffset)
    {
        using var meter = new ApplicationMeter();
        var created = DateTime.UtcNow.AddSeconds(-1);
        const int pid = int.MaxValue - 1;
        var network = new byte[8];
        BinaryPrimitives.WriteInt32LittleEndian(network, pid);
        BinaryPrimitives.WriteUInt32LittleEndian(network.AsSpan(4), 512);
        meter.ObserveNetwork(10, 10, 0, network, created.AddMilliseconds(200));
        Assert.Empty(meter.Drain().Applications);

        var process = new byte[imageOffset + 10];
        BinaryPrimitives.WriteInt32LittleEndian(process, pid);
        BinaryPrimitives.WriteInt64LittleEndian(process.AsSpan(timeOffset), created.ToFileTimeUtc());
        BinaryPrimitives.WriteInt64LittleEndian(process.AsSpan(timeOffset + 8), created.AddMilliseconds(100).ToFileTimeUtc());
        "short.exe"u8.CopyTo(process.AsSpan(imageOffset));
        meter.ObserveProcess(2, 2, version, process, created.AddMilliseconds(300));
        Assert.Equal(new AppTraffic(pid, "short", 0, 512), Assert.Single(meter.Drain().Applications));
        Assert.Contains("stopNames=1", meter.Diagnostics);
        Assert.Contains("stopSkewTicks=2000000", meter.Diagnostics);

        meter.ObserveNetwork(11, 11, 0, network, created.AddMilliseconds(301));
        Assert.Empty(meter.Drain().Applications);
        Assert.Equal(new AppTraffic(0, "Unknown", 512, 0), Assert.Single(meter.Drain().Applications));
    }

    [Theory]
    [InlineData("short.com", 0)]
    [InlineData("short.exe", 1)]
    [InlineData("short.exe", 2)]
    public void UnverifiedStopImageDoesNotNameAnExitedProcess(string image, int invalidKind)
    {
        using var meter = new ApplicationMeter();
        const int pid = int.MaxValue;
        var created = DateTime.UtcNow.AddSeconds(-1);
        var process = new byte[48 + image.Length + 1];
        BinaryPrimitives.WriteInt32LittleEndian(process, pid);
        BinaryPrimitives.WriteInt64LittleEndian(process.AsSpan(4), created.ToFileTimeUtc());
        System.Text.Encoding.ASCII.GetBytes(image).CopyTo(process, 48);
        if (invalidKind == 1) process[^1] = 65; // Missing terminator.
        if (invalidKind == 2) process[48] = 0xff; // Unknown code-page byte.
        meter.ObserveProcess(2, 2, 0, process, created.AddMilliseconds(300));

        var network = new byte[8];
        BinaryPrimitives.WriteInt32LittleEndian(network, pid);
        BinaryPrimitives.WriteUInt32LittleEndian(network.AsSpan(4), 512);
        meter.ObserveNetwork(10, 10, 0, network, created.AddMilliseconds(200));
        Assert.Empty(meter.Drain().Applications);
        Assert.Equal(new AppTraffic(0, "Unknown", 0, 512), Assert.Single(meter.Drain().Applications));
        Assert.Contains("stopNames=0", meter.Diagnostics);
    }

    [Theory]
    [InlineData(0, "network-provider")]
    [InlineData(1, "process-provider")]
    [InlineData(2, "consumer-open")]
    public void PartialSubscriptionFailuresNeverAdvertiseReadyAndReleaseTheSession(int index, string stage)
    {
        using var trace = new TraceSession { FailAt = index };
        using var meter = new ApplicationMeter(_ => trace);
        meter.Start();
        Assert.Equal(stage + ":Win32Exception:0x00000005", meter.Failure);
        Assert.False(meter.IsSubscribed);
        Assert.Equal("unavailable", meter.Drain().Status);
        Assert.True(trace.Disposed);
    }

    [Theory]
    [InlineData(false, "consumer-ended")]
    [InlineData(true, "consumer:Win32Exception:0x00000006")]
    public void UnexpectedConsumerExitCannotLeaveTheCollectorReady(bool fails, string reason)
    {
        using var trace = new TraceSession { ExitImmediately = true, FailConsumer = fails };
        using var meter = new ApplicationMeter(_ => trace);
        meter.Start();
        Assert.True(SpinWait.SpinUntil(() => meter.Failure == reason && meter.Drain().Status == "unavailable", TimeSpan.FromSeconds(3)));
        Assert.Equal(reason, meter.Failure);
    }

    [Fact]
    public void SessionRequestsProcessRundownSoEarlierProcessesAreAttributed()
    {
        using var trace = new TraceSession();
        using var meter = new ApplicationMeter(_ => trace);
        meter.Start();
        Assert.Equal(new[] { (ApplicationMeter.ProcessProvider, 0x10UL) }, trace.Captured);
        Assert.Contains("processRundownRequests=1; processRundownFailure=none", meter.Diagnostics);

        // A process created before the session cannot be opened by LocalService. Only its
        // rundown record (event 15, version 1) names the generation.
        const int pid = int.MaxValue - 3;
        var created = DateTime.UtcNow.AddHours(-2);
        var traceUtc = DateTime.UtcNow;
        trace.Handler!(ApplicationMeter.ProcessProvider, 15, 0, 1, traceUtc, Rundown(0, created, "Idle"));
        trace.Handler!(ApplicationMeter.ProcessProvider, 15, 0, 1, traceUtc, Rundown(pid, created, "browser.exe"));
        var network = new byte[8];
        BinaryPrimitives.WriteInt32LittleEndian(network, pid);
        BinaryPrimitives.WriteUInt32LittleEndian(network.AsSpan(4), 1200);
        trace.Handler!(ApplicationMeter.NetworkProvider, 43, 43, 0, traceUtc.AddMilliseconds(5), network);

        var sample = meter.Drain();
        Assert.Equal(new AppTraffic(pid, "browser", 1200, 0), Assert.Single(sample.Applications));
        Assert.Equal(created.ToFileTimeUtc(), Assert.Single(meter.ObservedProcesses).CreatedFileTime);
        Assert.Contains("processRundowns=1", meter.Diagnostics);
        Assert.Contains("noIdentityBytes=0", meter.Diagnostics);
        // The Idle process rundown (PID 0) has no identity to record.
        Assert.Contains("processRejected=1", meter.Diagnostics);

        static byte[] Rundown(int processId, DateTime createdUtc, string image)
        {
            var name = System.Text.Encoding.Unicode.GetBytes(image + "\0");
            var payload = new byte[60 + name.Length];
            BinaryPrimitives.WriteInt32LittleEndian(payload, processId);
            BinaryPrimitives.WriteInt64LittleEndian(payload.AsSpan(12), createdUtc.ToFileTimeUtc());
            payload[48] = 1; // SID revision
            payload[49] = 1; // one sub-authority: the image name starts at 48 + 8 + 4
            name.CopyTo(payload, 60);
            return payload;
        }
    }

    [Fact]
    public void FailedRundownRequestIsReportedWithoutStoppingMeasurement()
    {
        using var trace = new TraceSession { FailCapture = true };
        using var meter = new ApplicationMeter(_ => trace);
        meter.Start();
        Assert.True(meter.IsSubscribed);
        Assert.Null(meter.Failure);
        Assert.Contains("processRundownRequests=0; processRundownFailure=process-rundown:Win32Exception:0x000006F8", meter.Diagnostics);
        Assert.False(trace.Disposed);
    }

    [Fact]
    public void LossThatDiscardsKnownGenerationsRequestsAnotherRundown()
    {
        using var trace = new TraceSession();
        using var meter = new ApplicationMeter(_ => trace, continuous: true);
        meter.Start();
        Assert.Single(trace.Captured);
        var network = new byte[8];
        BinaryPrimitives.WriteInt32LittleEndian(network, int.MaxValue - 4);
        BinaryPrimitives.WriteUInt32LittleEndian(network.AsSpan(4), 64);
        trace.EventsLost = 1;
        trace.Handler!(ApplicationMeter.NetworkProvider, 11, 11, 0, DateTime.UtcNow, network);
        Assert.True(SpinWait.SpinUntil(() => { lock (trace.Captured) return trace.Captured.Count == 2; }, TimeSpan.FromSeconds(5)));
        Assert.Contains("processRundownRequests=2", meter.Diagnostics);
    }

    [Fact]
    public void UnobservableProcessIsRetriedOnceAndCountedAsUnknown()
    {
        using var meter = new ApplicationMeter();
        var payload = new byte[8];
        BinaryPrimitives.WriteInt32LittleEndian(payload, int.MaxValue);
        BinaryPrimitives.WriteUInt32LittleEndian(payload.AsSpan(4), 64);
        meter.ObserveNetwork(10, 10, 0, payload, DateTime.UtcNow);
        Assert.Empty(meter.Drain().Applications);
        Assert.Equal(new AppTraffic(0, "Unknown", 0, 64), Assert.Single(meter.Drain().Applications));
        Assert.Contains("noIdentityBytes=64", meter.Diagnostics);
        Assert.Empty(meter.Drain().Applications);
    }

    [Fact]
    public void ProcessPayloadRejectsTruncatedAndImpossibleTimestampsAndNames()
    {
        using var meter = new ApplicationMeter();
        var traceUtc = DateTime.UtcNow;
        var payload = new byte[80];
        BinaryPrimitives.WriteInt32LittleEndian(payload, 27);
        BinaryPrimitives.WriteInt64LittleEndian(payload.AsSpan(4), 100);
        BinaryPrimitives.WriteInt64LittleEndian(payload.AsSpan(12), 99);
        meter.ObserveProcess(2, 2, 0, payload.AsSpan(0, 12), traceUtc);
        meter.ObserveProcess(2, 2, 0, payload, traceUtc);
        BinaryPrimitives.WriteInt64LittleEndian(payload.AsSpan(12), long.MaxValue);
        meter.ObserveProcess(2, 2, 1, payload, traceUtc);
        meter.ObserveProcess(1, 1, 0, payload, traceUtc);
        meter.ObserveProcess(1, 1, 0, payload.AsSpan(0, 3), traceUtc);
        BinaryPrimitives.WriteInt32LittleEndian(payload, -1);
        meter.ObserveProcess(1, 1, 0, payload, traceUtc);
        BinaryPrimitives.WriteInt32LittleEndian(payload, 27);
        BinaryPrimitives.WriteInt64LittleEndian(payload.AsSpan(12), 100);
        meter.ObserveProcess(1, 1, 4, payload, traceUtc);
        payload[48] = 1;
        payload[49] = 16;
        meter.ObserveProcess(1, 1, 4, payload, traceUtc);
        byte[] unterminated = [.. payload.AsSpan(0, 20), 65, 0];
        meter.ObserveProcess(1, 1, 0, unterminated, traceUtc);
        Assert.Contains("processRaw=9; processParsed=3; processRejected=6", meter.Diagnostics);
        Assert.Contains("missingExit=3", meter.Diagnostics);
    }

    [Fact]
    public void RejectedKernelEventFilterFallsBackToKeywordsAndKeepsMeasuring()
    {
        using var trace = new TraceSession { RejectEventFilter = true };
        using var meter = new ApplicationMeter(_ => trace);
        meter.Start();
        Assert.True(meter.IsSubscribed);
        Assert.Null(meter.Failure);
        Assert.Equal(new[] { (ApplicationMeter.NetworkProvider, 0x30UL), (ApplicationMeter.ProcessProvider, 0x10UL) }, trace.Enabled);
        Assert.All(trace.EventIds, Assert.Null);
        Assert.Contains("networkEventFilter=unfiltered:network-event-filter:Win32Exception:0x00000032;", meter.Diagnostics);

        // The consumer still rejects IDs it does not read when the kernel delivers them.
        trace.Handler!(ApplicationMeter.NetworkProvider, 18, 18, 0, DateTime.UtcNow, new byte[8]);
        Assert.Contains("unsupportedId=1;", meter.Diagnostics);
    }

    internal sealed class TraceSession : ApplicationMeter.ITraceSession
    {
        private readonly ManualResetEventSlim stop = new();
        public readonly List<(Guid Provider, ulong Keywords)> Enabled = [];
        public readonly List<int[]?> EventIds = [];
        public bool RejectEventFilter { get; init; }
        public Action? OnLossRead { get; init; }
        public int EventsLost
        {
            get
            {
                OnLossRead?.Invoke();
                return field;
            }
            set;
        }
        public int FailAt { get; init; } = -1;
        public bool ExitImmediately { get; init; }
        public bool FailConsumer { get; init; }
        public bool Disposed { get; private set; }
        public bool Stopped { get; private set; }
        public ApplicationMeter.TraceObservation? Handler { get; private set; }

        public void Enable(Guid provider, ulong keywords, IReadOnlyCollection<int>? eventIds)
        {
            if (Enabled.Count == FailAt) throw new Win32Exception(5);
            if (eventIds is not null && RejectEventFilter) throw new Win32Exception(50);
            Enabled.Add((provider, keywords));
            EventIds.Add(eventIds?.ToArray());
        }

        public readonly List<(Guid Provider, ulong Keywords)> Captured = [];
        public bool FailCapture { get; init; }

        public void CaptureState(Guid provider, ulong keywords)
        {
            if (FailCapture) throw new Win32Exception(1784);
            lock (Captured) Captured.Add((provider, keywords));
        }

        public void Subscribe(ApplicationMeter.TraceObservation handler)
        {
            if (FailAt == 2) throw new Win32Exception(5);
            Handler = handler;
        }

        public void Process()
        {
            if (FailConsumer) throw new Win32Exception(6);
            if (!ExitImmediately) stop.Wait(TimeSpan.FromSeconds(5));
        }

        public void Stop()
        {
            Stopped = true;
            stop.Set();
        }

        public void Dispose()
        {
            if (Disposed) return;
            Disposed = true;
            stop.Dispose();
        }
    }
}
