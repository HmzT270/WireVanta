namespace WireVanta.Abstractions;

public sealed record DiagnosticRecord(string Id, long ObservedUtcMs, string Adapter, string Gateway,
    string Dns, long? RoundTripMs);
public sealed record NotificationRecord(string Id, string Kind, string Code, long ObservedUtcMs, bool Read = false);

public interface IUserOperationsStore
{
    Task<IReadOnlyList<DiagnosticRecord>> ReadDiagnosticsAsync(string sid, CancellationToken cancellationToken);
    Task SaveDiagnosticAsync(string sid, DiagnosticRecord diagnostic, CancellationToken cancellationToken);
    Task<IReadOnlyList<NotificationRecord>> ReadNotificationsAsync(string sid, CancellationToken cancellationToken);
    Task MarkReadAsync(string sid, string id, CancellationToken cancellationToken);
}

public interface INetworkDiagnostics
{
    Task<DiagnosticRecord> RunAsync(string sid, string? externalHost, CancellationToken cancellationToken);
}
