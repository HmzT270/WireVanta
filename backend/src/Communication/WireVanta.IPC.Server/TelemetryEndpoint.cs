using Grpc.Core;
using WireVanta.Abstractions;
using WireVanta.Contracts.V1;
using System.Globalization;

namespace WireVanta.IPC.Server;

internal sealed class TelemetryEndpoint(ITrafficReader traffic) : Telemetry.TelemetryBase
{
    public override Task<TelemetrySnapshot> Get(TelemetryRequest request, ServerCallContext context)
    {
        HealthEndpoint.RequireLocalIdentity(context);
        return Task.FromResult(ToReply(traffic.Current));
    }

    public override async Task Watch(TelemetryRequest request, IServerStreamWriter<TelemetrySnapshot> response, ServerCallContext context)
    {
        HealthEndpoint.RequireLocalIdentity(context);
        var current = traffic.Current;
        await response.WriteAsync(ToReply(current), context.CancellationToken);
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
        while (await timer.WaitForNextTickAsync(context.CancellationToken))
        {
            var next = traffic.Current;
            if (!ReferenceEquals(next, current))
            {
                current = next;
                await response.WriteAsync(ToReply(current), context.CancellationToken);
            }
        }
    }

    private static TelemetrySnapshot ToReply(TrafficFrame frame)
    {
        var reply = new TelemetrySnapshot
        {
            ObservedUtcMs = frame.ObservedUtcMs,
            AdapterStatus = frame.AdapterStatus,
            AttributionStatus = frame.AttributionStatus,
            ConnectionStatus = frame.ConnectionStatus,
            LostEvents = frame.EtwLost + frame.QueueLost,
            EtwLostEvents = frame.EtwLost,
            QueueLostEvents = frame.QueueLost
        };
        foreach (var item in frame.Adapters)
        {
            var adapter = new AdapterSnapshot
            {
                Id = item.Interface.Id,
                Name = item.Interface.Name,
                Kind = item.Interface.Kind,
                Up = item.Interface.Up,
                DownloadBytes = item.Interface.Received.ToString(CultureInfo.InvariantCulture),
                UploadBytes = item.Interface.Sent.ToString(CultureInfo.InvariantCulture),
                LinkBitsPerSecond = item.Interface.LinkBitsPerSecond
            };
            if (item.ReceiveBytesPerSecond is { } down) adapter.DownloadPerSecond = down;
            if (item.SendBytesPerSecond is { } up) adapter.UploadPerSecond = up;
            reply.Adapters.Add(adapter);
        }
        foreach (var app in frame.Applications)
        {
            reply.Applications.Add(new ApplicationSnapshot
            {
                ProcessId = app.ProcessId,
                Name = app.Name,
                DownloadBytes = app.Download.ToString(CultureInfo.InvariantCulture),
                UploadBytes = app.Upload.ToString(CultureInfo.InvariantCulture)
            });
        }
        foreach (var row in frame.Connections)
        {
            var message = new ConnectionSnapshot
            {
                ProcessId = row.ProcessId,
                Protocol = row.Protocol,
                LocalAddress = row.LocalAddress,
                LocalPort = row.LocalPort
            };
            if (row.State is { } state) message.State = state;
            if (row.RemoteAddress is { } address) message.RemoteAddress = address;
            if (row.RemotePort is { } port) message.RemotePort = port;
            reply.Connections.Add(message);
        }
        return reply;
    }
}
