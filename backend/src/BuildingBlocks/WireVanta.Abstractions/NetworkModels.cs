namespace WireVanta.Abstractions;

public sealed record NetworkAdapterInfo(string Id, string Name, string Kind, bool Up, int IndexV4, int IndexV6,
    IReadOnlyList<string> Addresses, IReadOnlyList<string> Gateways, IReadOnlyList<string> DnsServers,
    string Classification = "", bool DefaultV4 = false, bool DefaultV6 = false)
{
    public bool CanReadNeighbors =>
        Up && (Classification is "ethernet" or "wifi" || Classification.Length == 0 &&
            Kind is "Ethernet" or "GigabitEthernet" or "FastEthernetFx" or "FastEthernetT" or "Wireless80211");
}

public sealed record NeighborObservation(string Id, string Address, string HardwareAddress, string State,
    long FirstSeenUtcMs = 0, long LastSeenUtcMs = 0);

public sealed record QualitySample(long ObservedUtcMs, double? RoundTripMs);
public sealed record QualityState(string Status, string AdapterId, string Target, double? RoundTripMs,
    double? JitterMs, double? TimeoutPercent, long? OutageSinceUtcMs, IReadOnlyList<QualitySample> Samples,
    bool RecoveryConfirmed = false)
{
    public static QualityState Empty(string status) => new(status, "", "", null, null, null, null, []);
}

public interface INetworkReader
{
    IReadOnlyList<NetworkAdapterInfo> ReadAdapters();
    Task<IReadOnlyList<NeighborObservation>> ReadNeighborsAsync(string adapterId, CancellationToken cancellationToken);
    QualityState CurrentQuality { get; }
}
