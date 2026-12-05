using System.ComponentModel;
using System.IO.Pipes;
using System.Security.Principal;
using Grpc.Core;
using Grpc.Net.Client;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using WireVanta.Abstractions;
using WireVanta.Contracts.V1;
using WireVanta.IPC.Server;
using WireVanta.Modules.Traffic;
using Xunit;

namespace WireVanta.Service.Tests;

public sealed class PipeTelemetryContractTests
{
    [Fact]
    public async Task ObservationQueriesFilterBeyondLegacyLimitsAndKeepTheOriginalSnapshot()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var token = timeout.Token;
        var pipe = "wirevanta-test-" + Guid.NewGuid().ToString("N");
        var observed = Enumerable.Range(1, 260).Select(id => new AppTraffic(id, $"Process-{id:000}", id, 0)).ToArray();
        var traffic = new TrafficState();
        traffic.Publish(TrafficFrame.Empty with
        {
            ObservedUtcMs = 15,
            ConnectionStatus = "ready",
            AttributionStatus = "ready",
            Applications = observed[..100],
            ObservedProcesses = observed.Select(row => new AppProcessTraffic(row.ProcessId, row.Name, 100, row.Download, row.Upload)).ToArray()
        });
        var builder = WebApplication.CreateEmptyBuilder(new WebApplicationOptions());
        PipeTransport.Configure(builder, pipe, production: false);
        builder.Services.AddSingleton<ITrafficReader>(traffic);
        builder.Services.AddSingleton<IConnectionObservationSource>(new ConnectionSamples());
        await using var app = builder.Build();
        PipeTransport.Map(app);
        await app.StartAsync(token);
        using var channel = Connect(pipe);
        var client = new Telemetry.TelemetryClient(channel);

        var legacy = await client.GetAsync(new TelemetryRequest(), cancellationToken: token);
        Assert.Equal(100, legacy.Applications.Count);
        var filtered = await client.QueryApplicationsAsync(new ObservationQuery { Search = "Process-250" }, cancellationToken: token);
        Assert.Equal(260u, filtered.Info.ObservedCount);
        Assert.Equal(250, Assert.Single(filtered.Items).Application.ProcessId);
        var start = await client.QueryApplicationsAsync(new ObservationQuery { Sort = "name" }, cancellationToken: token);
        Assert.Equal(50, start.Items.Count);
        Assert.NotEmpty(start.Info.NextCursor);
        traffic.Publish(traffic.Current with { ObservedUtcMs = 20, ObservedProcesses = [] });
        var next = await client.QueryApplicationsAsync(new ObservationQuery { Sort = "name", Cursor = start.Info.NextCursor },
            cancellationToken: token);
        Assert.Equal(15, next.Info.ObservedUtcMs);
        Assert.Equal(51, next.Items[0].Application.ProcessId);
        await AssertStatus(StatusCode.FailedPrecondition, () => client.QueryApplicationsAsync(
            new ObservationQuery { Search = "different", Sort = "name", Cursor = start.Info.NextCursor },
            cancellationToken: token).ResponseAsync);
        await AssertStatus(StatusCode.InvalidArgument, () => client.QueryConnectionsAsync(
            new ObservationQuery { PageSize = 101 }, cancellationToken: token).ResponseAsync);
        var connections = await client.QueryConnectionsAsync(new ObservationQuery { Search = "45250", Family = "6", Protocol = "TCP", ListenersOnly = true },
            cancellationToken: token);
        Assert.Equal(260u, connections.Info.ObservedCount);
        Assert.Equal(45250, Assert.Single(connections.Items).Connection.LocalPort);
        Assert.True(connections.Info.Truncated);
        await app.StopAsync(token);
    }

    private sealed class ConnectionSamples : IConnectionObservationSource
    {
        public ConnectionObservation Read() =>
            new(18, Enumerable.Range(1, 260)
                .Select(id => new NetworkConnection(id, "TCP", "fd00::1", 45000 + id, "::", 0, "Listen")).ToArray(), true);
    }

    [Fact]
    public async Task NetworkContractRetainsZeroAndMissingMeasurementsAndMapsNeighborFailures()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var token = timeout.Token;
        var pipe = "wirevanta-test-" + Guid.NewGuid().ToString("N");
        var readiness = new ServiceReadiness();
        var builder = WebApplication.CreateEmptyBuilder(new WebApplicationOptions());
        PipeTransport.Configure(builder, pipe, production: false);
        builder.Services.AddSingleton<IServiceReadiness>(readiness);
        builder.Services.AddSingleton<INetworkReader>(new NetworkSamples());
        await using var app = builder.Build();
        PipeTransport.Map(app);
        await app.StartAsync(token);
        using var channel = Connect(pipe);
        var client = new Network.NetworkClient(channel);

        await AssertStatus(StatusCode.Unavailable, () =>
            client.GetAsync(new NetworkRequest(), cancellationToken: token).ResponseAsync);
        readiness.Update("ready");
        var snapshot = await client.GetAsync(new NetworkRequest(), cancellationToken: token);
        var adapter = Assert.Single(snapshot.Adapters);
        Assert.True(adapter.DefaultV4);
        Assert.False(adapter.DefaultV6);
        Assert.True(snapshot.Quality.HasRoundTripMs);
        Assert.Equal(0, snapshot.Quality.RoundTripMs);
        Assert.True(snapshot.Quality.HasJitterMs);
        Assert.True(snapshot.Quality.HasOutageSinceUtcMs);
        Assert.True(snapshot.Quality.Samples[0].HasRoundTripMs);
        Assert.False(snapshot.Quality.Samples[1].HasRoundTripMs);

        foreach (var (id, status) in new[]
        {
            ("", StatusCode.InvalidArgument),
            (new string('a', 129), StatusCode.InvalidArgument),
            ("unknown", StatusCode.PermissionDenied),
            ("network-unavailable", StatusCode.Unavailable),
            ("adapter-unavailable", StatusCode.Unavailable)
        })
        {
            await AssertStatus(status, () =>
                client.NeighborsAsync(new NeighborRequest { AdapterId = id }, cancellationToken: token).ResponseAsync);
        }
        var data = await client.NeighborsAsync(new NeighborRequest { AdapterId = "ethernet" }, cancellationToken: token);
        Assert.Equal("fd00::4", Assert.Single(data.Neighbors).Address);
        await app.StopAsync(token);
    }

    [Fact]
    public async Task TelemetryStreamOnlyPublishesNewFramesAndHonorsClientCancellation()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var token = timeout.Token;
        var pipe = "wirevanta-test-" + Guid.NewGuid().ToString("N");
        var traffic = new TrafficState();
        var builder = WebApplication.CreateEmptyBuilder(new WebApplicationOptions());
        PipeTransport.Configure(builder, pipe, production: false);
        builder.Services.AddSingleton<ITrafficReader>(traffic);
        await using var app = builder.Build();
        PipeTransport.Map(app);
        await app.StartAsync(token);
        using var channel = Connect(pipe);
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(token);
        var client = new Telemetry.TelemetryClient(channel);
        using var call = client.Watch(new TelemetryRequest { IncludeEtwDiagnostics = true }, cancellationToken: stop.Token);
        var stream = call.ResponseStream;
        Assert.True(await stream.MoveNext(token));
        Assert.Equal(0, stream.Current.ObservedUtcMs);
        var next = stream.MoveNext(token);
        await Task.Delay(1200, token);
        Assert.False(next.IsCompleted);
        traffic.Publish(new TrafficFrame(10,
            [new(new InterfaceCounters("ethernet", "Ethernet", "Ethernet", true, 32, 64, 1000), 2, 3)],
            [new(90, "fixture", 1, 2)],
            [new(90, "TCP", "127.0.0.1", 4000, "127.0.0.1", 443, "Established")],
            "ready", "degraded", "ready", 3, 4, Etw: new(true, "", null), PersistenceLostBuckets: 5));
        Assert.True(await next.WaitAsync(token));
        Assert.Equal(10, stream.Current.ObservedUtcMs);
        Assert.Equal(7, stream.Current.LostEvents);
        Assert.Equal(5, stream.Current.PersistenceLostBuckets);
        Assert.True(stream.Current.EtwDiagnostics.Subscribed);
        Assert.Equal("Established", Assert.Single(stream.Current.Connections).State);
        stop.Cancel();
        await AssertStatus(StatusCode.Cancelled, () => stream.MoveNext(token));
        await app.StopAsync(token);
    }

    private static GrpcChannel Connect(string pipeName) =>
        GrpcChannel.ForAddress("http://localhost", new GrpcChannelOptions
        {
            HttpHandler = new SocketsHttpHandler
            {
                ConnectCallback = async (_, token) =>
                {
                    var pipe = new NamedPipeClientStream(".", pipeName, PipeDirection.InOut,
                        PipeOptions.Asynchronous, TokenImpersonationLevel.Identification);
                    try
                    {
                        await pipe.ConnectAsync(token);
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

    private static async Task AssertStatus(StatusCode expected, Func<Task> action)
    {
        var error = await Assert.ThrowsAsync<RpcException>(action);
        Assert.Equal(expected, error.StatusCode);
    }

    private sealed class NetworkSamples : INetworkReader
    {
        public QualityState CurrentQuality => new("ready", "ethernet", "fd00::1", 0, 0, 25, 1, [new(1, 0), new(2, null)]);

        public IReadOnlyList<NetworkAdapterInfo> ReadAdapters() =>
            [new("ethernet", "Ethernet", "Ethernet", true, 1, 1, ["fd00::2"], ["fd00::1"], ["fd00::3"], "ethernet", true)];

        public Task<IReadOnlyList<NeighborObservation>> ReadNeighborsAsync(string adapterId, CancellationToken cancellationToken) =>
            adapterId switch
            {
                "ethernet" => Task.FromResult<IReadOnlyList<NeighborObservation>>([new("neighbor", "fd00::4", "00:00:00:00:00:04", "Stale")]),
                "network-unavailable" => throw new Win32Exception(5),
                "adapter-unavailable" => throw new InvalidOperationException(),
                _ => throw new UnauthorizedAccessException()
            };
    }
}
