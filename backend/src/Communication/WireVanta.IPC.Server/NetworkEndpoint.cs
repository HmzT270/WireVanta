using System.ComponentModel;
using Grpc.Core;
using WireVanta.Abstractions;
using WireVanta.Contracts.V1;

namespace WireVanta.IPC.Server;

internal sealed class NetworkEndpoint(INetworkReader network, IServiceReadiness readiness) : Network.NetworkBase
{
    public override Task<NetworkSnapshot> Get(NetworkRequest request, ServerCallContext context)
    {
        RequireReader(context);
        var result = new NetworkSnapshot();
        foreach (var adapter in network.ReadAdapters())
        {
            var item = new NetworkAdapter
            {
                Id = adapter.Id,
                Name = adapter.Name,
                Kind = adapter.Kind,
                Up = adapter.Up,
                CanReadNeighbors = adapter.CanReadNeighbors,
                Classification = adapter.Classification,
                DefaultV4 = adapter.DefaultV4,
                DefaultV6 = adapter.DefaultV6
            };
            item.Addresses.AddRange(adapter.Addresses);
            item.Gateways.AddRange(adapter.Gateways);
            item.DnsServers.AddRange(adapter.DnsServers);
            result.Adapters.Add(item);
        }
        var sample = network.CurrentQuality;
        result.Quality = new QualitySnapshot { Status = sample.Status, AdapterId = sample.AdapterId, Target = sample.Target };
        if (sample.RoundTripMs is { } roundTrip) result.Quality.RoundTripMs = roundTrip;
        if (sample.JitterMs is { } jitter) result.Quality.JitterMs = jitter;
        if (sample.TimeoutPercent is { } timeout) result.Quality.TimeoutPercent = timeout;
        if (sample.OutageSinceUtcMs is { } outage) result.Quality.OutageSinceUtcMs = outage;
        foreach (var point in sample.Samples)
        {
            var item = new QualityPoint { ObservedUtcMs = point.ObservedUtcMs };
            if (point.RoundTripMs is { } rtt) item.RoundTripMs = rtt;
            result.Quality.Samples.Add(item);
        }
        return Task.FromResult(result);
    }

    public override async Task<NeighborSnapshot> Neighbors(NeighborRequest request, ServerCallContext context)
    {
        RequireReader(context);
        if (request.AdapterId.Length is < 1 or > 128)
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, "INVALID_ARGUMENT"));
        }
        var result = new NeighborSnapshot();
        try
        {
            var observations = await network.ReadNeighborsAsync(request.AdapterId, context.CancellationToken);
            result.Neighbors.AddRange(observations.Select(row => new NeighborDevice
            {
                Id = row.Id,
                Address = row.Address,
                HardwareAddress = row.HardwareAddress,
                State = row.State,
                FirstSeenUtcMs = row.FirstSeenUtcMs,
                LastSeenUtcMs = row.LastSeenUtcMs
            }));
        }
        catch (UnauthorizedAccessException)
        {
            throw new RpcException(new Status(StatusCode.PermissionDenied, "PERMISSION_REQUIRED"));
        }
        catch (Exception ex) when (ex is InvalidOperationException or Win32Exception)
        {
            throw new RpcException(new Status(StatusCode.Unavailable, "UNAVAILABLE"));
        }
        return result;
    }

    private void RequireReader(ServerCallContext context)
    {
        HealthEndpoint.RequireLocalIdentity(context);
        if (readiness.State != "ready")
        {
            throw new RpcException(new Status(StatusCode.Unavailable, "UNAVAILABLE"));
        }
    }
}
