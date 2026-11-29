namespace WireVanta.Abstractions;

public sealed record InterfaceCounters(string Id, string Name, string Kind, bool Up, long Received, long Sent, long LinkBitsPerSecond);
public sealed record AdapterTraffic(InterfaceCounters Interface, double? ReceiveBytesPerSecond, double? SendBytesPerSecond);
public sealed record AppTraffic(int ProcessId, string Name, long Download, long Upload);
public sealed record NetworkConnection(int ProcessId, string Protocol, string LocalAddress, int LocalPort,
    string? RemoteAddress, int? RemotePort, string? State);
public sealed record UsageDelta(string Category, string Key, string Label, long Download, long Upload);

public sealed record TrafficFrame(long ObservedUtcMs, IReadOnlyList<AdapterTraffic> Adapters,
    IReadOnlyList<AppTraffic> Applications, IReadOnlyList<NetworkConnection> Connections,
    string AdapterStatus, string AttributionStatus, string ConnectionStatus, long EtwLost, long QueueLost = 0)
{
    public static TrafficFrame Empty { get; } = new(0, [], [], [], "starting", "starting", "starting", 0);
}

public interface ITrafficReader
{
    TrafficFrame Current { get; }
}
