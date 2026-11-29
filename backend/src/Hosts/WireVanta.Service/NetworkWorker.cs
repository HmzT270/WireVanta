using System.Net.NetworkInformation;
using WireVanta.Abstractions;
using WireVanta.Modules.Traffic;
using WireVanta.Persistence;
using WireVanta.Platform.Windows;

namespace WireVanta.Service;

internal sealed class NetworkWorker(SqliteStore store, IMachineSettingsStore settings, ILogger<NetworkWorker> logger)
    : BackgroundService, INetworkReader
{
    private readonly GatewayQuality quality = new();
    private volatile QualityState current = QualityState.Empty("starting");
    private readonly SemaphoreSlim neighborGate = new(1);
    public QualityState CurrentQuality => current;

    public IReadOnlyList<NetworkAdapterInfo> ReadAdapters() => NetworkDetails.ReadAdapters();

    public async Task<IReadOnlyList<NeighborObservation>> ReadNeighborsAsync(string adapterId, CancellationToken cancellationToken)
    {
        if (!await neighborGate.WaitAsync(0, cancellationToken))
        {
            throw new InvalidOperationException("A neighbor view is already being refreshed.");
        }
        try
        {
            var adapter = ReadAdapters().SingleOrDefault(row => row.Id == adapterId);
            if (adapter is null || !adapter.CanReadNeighbors ||
                !(await settings.ReadAsync(cancellationToken)).CaptureEnabled)
            {
                throw new UnauthorizedAccessException("The adapter is unavailable for passive local discovery.");
            }

            return await store.RecordSightingsAsync(NetworkDetails.ReadNeighbors(adapter),
                DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), cancellationToken);
        }
        finally
        {
            neighborGate.Release();
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await store.CloseInterruptedOutagesAsync(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), stoppingToken);
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(30));
        do
        {
            try
            {
                var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                QualityState next;
                if (!(await settings.ReadAsync(stoppingToken)).CaptureEnabled)
                {
                    next = quality.Reset("disabled");
                }
                else if (NetworkDetails.FindGateway(ReadAdapters()) is { } route)
                {
                    using var ping = new Ping();
                    var reply = await ping.SendPingAsync(route.Address, TimeSpan.FromSeconds(2), cancellationToken: stoppingToken);
                    var stableRoute = NetworkDetails.FindGateway(ReadAdapters()) is { } latest &&
                        latest.Adapter.Id == route.Adapter.Id && latest.Address.Equals(route.Address);
                    next = stableRoute && reply.Status is IPStatus.Success or IPStatus.TimedOut
                        ? quality.Observe(route.Adapter.Id, route.Address.ToString(), now,
                            reply.Status == IPStatus.Success ? reply.RoundtripTime : null)
                        : quality.Reset("unavailable");
                }
                else
                {
                    next = quality.Reset("unavailable");
                }
                if (next.Status == "ready" || current.OutageSinceUtcMs is not null)
                {
                    await store.StoreQualityAsync(current, next, now, stoppingToken);
                }
                current = next;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning("Gateway measurement failed ({Failure}).", ex.GetType().Name);
                var failed = quality.Reset("unavailable");
                if (current.OutageSinceUtcMs is null)
                {
                    current = failed;
                }
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
