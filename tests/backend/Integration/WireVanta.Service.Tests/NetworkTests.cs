using System.Net;
using WireVanta.Abstractions;
using WireVanta.Modules.Traffic;
using WireVanta.Platform.Windows;
using Xunit;

namespace WireVanta.Service.Tests;

public sealed class NetworkTests
{
    [Fact]
    public void ReadsWindowsAdapterConfigurationAndOnlySelectedNeighborEntries()
    {
        var adapters = NetworkDetails.ReadAdapters();
        Assert.NotEmpty(adapters);
        Assert.All(adapters.SelectMany(adapter => adapter.Addresses), address => Assert.True(IPAddress.TryParse(address, out _)));
        foreach (var adapter in adapters.Where(adapter => adapter.CanReadNeighbors))
        {
            var neighbors = NetworkDetails.ReadNeighbors(adapter);
            Assert.InRange(neighbors.Count, 0, 200);
            Assert.All(neighbors, row =>
            {
                Assert.True(IPAddress.TryParse(row.Address, out _));
                Assert.Matches("^[0-9A-F]{64}$", row.Id);
                Assert.Matches("^([0-9A-F]{2}:){5}[0-9A-F]{2}$", row.HardwareAddress);
            });
        }
    }

    [Theory]
    [InlineData("Loopback", true)]
    [InlineData("Tunnel", true)]
    [InlineData("Ethernet", false)]
    public void DeniesInactiveAndExcludedInterfaces(string kind, bool up)
    {
        var other = new NetworkAdapterInfo("excluded", "excluded", kind, up, 0, 0, [], [], []);
        Assert.Throws<UnauthorizedAccessException>(() => NetworkDetails.ReadNeighbors(other));
    }

    [Fact]
    public void OpensOnThreeTimeoutsAndClosesOnTwoSuccessesWithoutInventingJitter()
    {
        var tracker = new GatewayQuality();
        Assert.Null(tracker.Observe("nic", "gateway", 30_000, null).OutageSinceUtcMs);
        Assert.Null(tracker.Observe("nic", "gateway", 60_000, null).OutageSinceUtcMs);
        Assert.Equal(90_000, tracker.Observe("nic", "gateway", 90_000, null).OutageSinceUtcMs);
        Assert.Equal(90_000, tracker.Observe("nic", "gateway", 120_000, 4).OutageSinceUtcMs);
        var recovered = tracker.Observe("nic", "gateway", 150_000, 7);
        Assert.True(recovered.RecoveryConfirmed);
        Assert.Null(recovered.OutageSinceUtcMs);
        Assert.Equal(3, recovered.JitterMs);
        Assert.Equal(60, recovered.TimeoutPercent);
    }

    [Fact]
    public void KeepsOnlyTwentyProbesAndResetsAfterSleepOrRouteChange()
    {
        var tracker = new GatewayQuality();
        for (var tick = 1; tick <= 25; tick++)
        {
            tracker.Observe("nic", "gateway", tick * 30_000, 2);
        }
        Assert.Equal(20, tracker.Observe("nic", "gateway", 780_000, 2).Samples.Count);
        var resume = tracker.Observe("nic", "gateway", 900_000, 30);
        Assert.Single(resume.Samples);
        Assert.Equal(0, resume.TimeoutPercent);
        Assert.Null(resume.JitterMs);
        Assert.Single(tracker.Observe("nic", "gateway2", 930_000, null).Samples);
    }
}
