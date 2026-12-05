namespace WireVanta.Abstractions;

public sealed record InterfaceCounters(string Id, string Name, string Kind, bool Up, long Received, long Sent, long LinkBitsPerSecond,
    string Classification = "", bool DefaultV4 = false, bool DefaultV6 = false);
public sealed record AdapterTraffic(InterfaceCounters Interface, double? ReceiveBytesPerSecond, double? SendBytesPerSecond);
public sealed record AppTraffic(int ProcessId, string Name, long Download, long Upload);
public sealed record AppProcessTraffic(int ProcessId, string Name, long CreatedFileTime, long Download, long Upload);
public sealed record ApplicationMetadata(string Id, string DisplayName);

public interface IApplicationMetadata
{
    ApplicationMetadata? FindOrSchedule(AppProcessTraffic process);
    string? ReadIcon(string identity) => null;
}
public sealed record NetworkConnection(int ProcessId, string Protocol, string LocalAddress, int LocalPort,
    string? RemoteAddress, int? RemotePort, string? State);
public sealed record UsageDelta(string Category, string Key, string Label, long Download, long Upload);
public sealed record EtwAttributionRejection(int ProcessId, int EventId, bool Upload, uint Bytes, DateTime NetworkUtc,
    DateTime? TraceStartUtc, DateTime? TraceStopUtc, DateTime? CreatedUtc, DateTime? TcpOpenedUtc, DateTime? TcpClosedUtc,
    string Reason, string? Witness = null);
public sealed record EtwDiagnostics(bool Subscribed, string Counters, string? Failure,
    IReadOnlyList<EtwAttributionRejection>? Rejections = null, IReadOnlyList<EtwAttributionRejection>? Recoveries = null,
    IReadOnlyList<string>? NetworkSchema = null);

public sealed record TrafficFrame(long ObservedUtcMs, IReadOnlyList<AdapterTraffic> Adapters,
    IReadOnlyList<AppTraffic> Applications, IReadOnlyList<NetworkConnection> Connections,
    string AdapterStatus, string AttributionStatus, string ConnectionStatus, long EtwLost, long QueueLost = 0,
    IReadOnlyList<int>? ConnectionOwners = null, EtwDiagnostics? Etw = null, long PersistenceLostBuckets = 0,
    bool ApplicationsTruncated = false,
    IReadOnlyList<AppProcessTraffic>? ObservedProcesses = null)
{
    public static TrafficFrame Empty { get; } = new(0, [], [], [], "starting", "starting", "starting", 0);
}

public interface ITrafficReader
{
    TrafficFrame Current { get; }
}

public sealed record ConnectionObservation(long ObservedUtcMs, IReadOnlyList<NetworkConnection> Connections, bool Truncated,
    long StartedFileTime = 0);
public sealed record ConnectionOwner(string Name, long CreatedFileTime);

public interface IConnectionObservationSource
{
    ConnectionObservation Read();
    ConnectionOwner? ReadOwner(int processId, long observedFromFileTime) => null;
}
