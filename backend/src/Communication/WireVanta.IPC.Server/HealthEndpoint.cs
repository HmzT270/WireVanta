using Grpc.Core;
using WireVanta.Abstractions;
using WireVanta.Contracts.V1;

namespace WireVanta.IPC.Server;

internal sealed class HealthEndpoint(IServiceReadiness readiness) : Health.HealthBase
{
    public override Task<HealthSnapshot> Get(HealthRequest request, ServerCallContext context)
    {
        RequireLocalIdentity(context);
        return Task.FromResult(Snapshot());
    }

    public override async Task Watch(HealthRequest request, IServerStreamWriter<HealthSnapshot> response, ServerCallContext context)
    {
        RequireLocalIdentity(context);
        var last = Snapshot();
        await response.WriteAsync(last, context.CancellationToken);
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
        while (await timer.WaitForNextTickAsync(context.CancellationToken))
        {
            if (last.State != readiness.State)
            {
                last = Snapshot();
                await response.WriteAsync(last, context.CancellationToken);
            }
        }
    }

    private HealthSnapshot Snapshot() => new()
    {
        State = readiness.State,
        ProtocolMajor = 1,
        ProtocolMinor = 12,
        Capabilities = { "health", "telemetry", "network", "firewall", "history", "quota", "diagnostics", "reports", "notifications", "anomalies", "observation-pages" }
    };

    internal static void RequireLocalIdentity(ServerCallContext context) => _ = LocalCaller.Read(context);
}
