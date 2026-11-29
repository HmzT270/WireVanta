using System.Security.Principal;
using Grpc.Core;
using Microsoft.AspNetCore.Connections.Features;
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
        ProtocolMinor = 1,
        Capabilities = { "health", "telemetry", "network" }
    };

    internal static void RequireLocalIdentity(ServerCallContext context)
    {
        var pipe = context.GetHttpContext().Features.Get<IConnectionNamedPipeFeature>()?.NamedPipe;
        var authenticated = false;
        try
        {
            pipe?.RunAsClient(() =>
            {
                using var identity = WindowsIdentity.GetCurrent(true);
                authenticated = identity?.User is { } sid && !sid.IsWellKnown(WellKnownSidType.AnonymousSid);
            });
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception)
        {
            throw new RpcException(new Status(StatusCode.PermissionDenied, "PERMISSION_REQUIRED"));
        }

        if (!authenticated)
        {
            throw new RpcException(new Status(StatusCode.PermissionDenied, "PERMISSION_REQUIRED"));
        }
    }
}
