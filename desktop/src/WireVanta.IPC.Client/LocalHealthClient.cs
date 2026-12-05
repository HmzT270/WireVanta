using System.IO.Pipes;
using System.Security.Principal;
using Grpc.Net.Client;
using WireVanta.Contracts;
using WireVanta.Contracts.V1;

namespace WireVanta.IPC.Client;

public sealed class LocalHealthClient : IDisposable
{
    private readonly GrpcChannel channel;
    private readonly Health.HealthClient health;
    private readonly Telemetry.TelemetryClient telemetry;
    private readonly Network.NetworkClient network;

    public LocalHealthClient(string pipeName)
    {
        var production = string.Equals(pipeName, PipeAddress.Production, StringComparison.Ordinal);
        channel = GrpcChannel.ForAddress("http://localhost", new GrpcChannelOptions
        {
            MaxReceiveMessageSize = 1024 * 1024,
            MaxSendMessageSize = 1024 * 1024,
            HttpHandler = new SocketsHttpHandler
            {
                ConnectCallback = async (_, token) =>
                {
                    // GENERIC_WRITE also requests the right to create another server instance.
                    var pipe = new NamedPipeClientStream(".", pipeName, PipeAccessRights.ReadWrite | PipeAccessRights.Synchronize,
                        PipeOptions.Asynchronous, TokenImpersonationLevel.Identification, HandleInheritability.None);
                    try
                    {
                        await pipe.ConnectAsync(token);
                        if (production)
                        {
                            ServiceProcessIdentity.Verify(pipe.SafePipeHandle);
                        }
                        return pipe;
                    }
                    catch
                    {
                        await pipe.DisposeAsync();
                        throw;
                    }
                }
            }
        });
        health = new Health.HealthClient(channel);
        telemetry = new Telemetry.TelemetryClient(channel);
        network = new Network.NetworkClient(channel);
        FirewallCommands = new Firewall.FirewallClient(channel);
        UsageQueries = new Usage.UsageClient(channel);
        OperationCommands = new Operations.OperationsClient(channel);
        AnalyticsQueries = new Analytics.AnalyticsClient(channel);
    }

    public Firewall.FirewallClient FirewallCommands { get; }
    public Usage.UsageClient UsageQueries { get; }
    public Operations.OperationsClient OperationCommands { get; }
    public Analytics.AnalyticsClient AnalyticsQueries { get; }

    public async Task<HealthSnapshot> GetAsync(CancellationToken cancellationToken) =>
        Verify(await health.GetAsync(new HealthRequest(), deadline: DateTime.UtcNow.AddSeconds(5), cancellationToken: cancellationToken));

    public async Task<TelemetrySnapshot> GetTelemetryAsync(CancellationToken cancellationToken, bool includeEtwDiagnostics = false) =>
        await telemetry.GetAsync(new TelemetryRequest { IncludeEtwDiagnostics = includeEtwDiagnostics },
            deadline: DateTime.UtcNow.AddSeconds(5), cancellationToken: cancellationToken);

    public async Task<ApplicationPage> QueryApplicationsAsync(ObservationQuery query, CancellationToken cancellationToken) =>
        await telemetry.QueryApplicationsAsync(query, deadline: DateTime.UtcNow.AddSeconds(5), cancellationToken: cancellationToken);

    public async Task<ConnectionPage> QueryConnectionsAsync(ObservationQuery query, CancellationToken cancellationToken) =>
        await telemetry.QueryConnectionsAsync(query, deadline: DateTime.UtcNow.AddSeconds(5), cancellationToken: cancellationToken);

    public async Task<NetworkSnapshot> GetNetworkAsync(CancellationToken cancellationToken) =>
        await network.GetAsync(new NetworkRequest(), deadline: DateTime.UtcNow.AddSeconds(5), cancellationToken: cancellationToken);

    public async Task<NeighborSnapshot> GetNeighborsAsync(string adapterId, CancellationToken cancellationToken) =>
        await network.NeighborsAsync(new NeighborRequest { AdapterId = adapterId },
            deadline: DateTime.UtcNow.AddSeconds(5), cancellationToken: cancellationToken);

    public async IAsyncEnumerable<HealthSnapshot> WatchAsync(
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
    {
        using var stream = health.Watch(new HealthRequest(), cancellationToken: cancellationToken);
        while (await stream.ResponseStream.MoveNext(cancellationToken))
        {
            yield return Verify(stream.ResponseStream.Current);
        }
    }

    private static HealthSnapshot Verify(HealthSnapshot result) =>
        result.ProtocolMajor == 1 ? result : throw new InvalidDataException("VERSION_MISMATCH");

    public void Dispose() => channel.Dispose();
}
