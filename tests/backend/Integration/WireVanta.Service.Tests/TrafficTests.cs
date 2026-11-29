using WireVanta.Abstractions;
using WireVanta.Modules.Traffic;
using WireVanta.Platform.Windows;
using Xunit;

namespace WireVanta.Service.Tests;

public sealed class TrafficTests
{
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
}
