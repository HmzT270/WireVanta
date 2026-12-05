using Microsoft.Extensions.Hosting.WindowsServices;
using WireVanta.Abstractions;
using WireVanta.Modules.Traffic;
using WireVanta.Persistence;
using WireVanta.Platform.Windows;

namespace WireVanta.Service;

internal sealed class TrafficWorker(
    SqliteStore store, TrafficState state, IMachineSettingsStore settings, ILogger<TrafficWorker> logger,
    IApplicationMetadata? metadata = null) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var clock = TimeProvider.System;
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1), clock);
        var sources = new TrafficSources(
            () =>
            {
                if (!WindowsServiceHelpers.IsWindowsService()) return null;
                var meter = new ApplicationMeter();
                meter.Start();
                return meter;
            },
            WindowsNetwork.ReadInterfaces,
            () =>
            {
                var connections = WindowsNetwork.ReadConnections(out var owners);
                return (connections, owners);
            },
            store.AddUsageAsync);
        await SampleAsync(sources, clock, timer.WaitForNextTickAsync, stoppingToken);
    }

    internal async Task SampleAsync(TrafficSources sources, TimeProvider clock,
        Func<CancellationToken, ValueTask<bool>> nextTick, CancellationToken stoppingToken)
    {
        ApplicationMeter? attribution = null;
        var tracker = new AdapterRateTracker();
        var pending = new Dictionary<(long Minute, string Category, string Key), UsageDelta>();
        var writes = new TrafficUsageWriter();
        var collect = (await settings.ReadAsync(stoppingToken)).CaptureEnabled;
        var tick = 0;
        string? lastTraceFailure = null;
        long attributedSent = 0, attributedReceived = 0, unknownSent = 0, unknownReceived = 0;
        long previousEtwLoss = 0, previousQueueLoss = 0;
        using var writerCancellation = new CancellationTokenSource();
        var writer = writes.RunAsync(sources.WriteUsage,
            ex => logger.LogWarning("Traffic batch could not be stored ({Failure}).", ex.GetType().Name),
            writerCancellation.Token);
        try
        {
            while (await nextTick(stoppingToken))
            {
                var now = clock.GetUtcNow().ToUnixTimeMilliseconds();
                var currentTick = ++tick;
                try
                {
                    if (currentTick % 5 == 0)
                    {
                        collect = (await settings.ReadAsync(stoppingToken)).CaptureEnabled;
                    }
                    if (!collect)
                    {
                        tracker.Reset();
                        StopMeter(now);
                        attributedSent = attributedReceived = unknownSent = unknownReceived = 0;
                        QueuePending();
                        state.Publish(new TrafficFrame(now, [], [], [], "disabled", "disabled", "disabled", previousEtwLoss, previousQueueLoss,
                            PersistenceLostBuckets: writes.LostBuckets));
                        continue;
                    }

                    attribution ??= sources.StartMeter();

                    var (adapters, usage) = tracker.Observe(sources.ReadInterfaces(), clock.GetTimestamp(), clock);
                    var (apps, attributionStatus, etwLost, queueLost) =
                        attribution?.Drain() ?? (Array.Empty<AppTraffic>(), "unavailable", 0L, 0L);
                    foreach (var app in apps)
                    {
                        if (app.ProcessId > 0)
                        {
                            attributedSent += app.Upload;
                            attributedReceived += app.Download;
                        }
                        else
                        {
                            unknownSent += app.Upload;
                            unknownReceived += app.Download;
                        }
                    }
                    var diagnostics = attribution is null ? null : new EtwDiagnostics(attribution.IsSubscribed,
                        FormattableString.Invariant(
                            $"{attribution.Diagnostics}; attributedSent={attributedSent}; attributedReceived={attributedReceived}; unknownSent={unknownSent}; unknownReceived={unknownReceived}"),
                        attribution.Failure, attribution.Rejections, attribution.Recoveries, attribution.NetworkSchema);
                    if (attribution?.Failure is { } failure && failure != lastTraceFailure)
                    {
                        logger.LogWarning("ETW capture unavailable ({Failure}).", failure);
                        lastTraceFailure = failure;
                    }
                    IReadOnlyList<NetworkConnection> connections;
                    IReadOnlyList<int> owners = [];
                    var connectionStatus = "ready";
                    try
                    {
                        (connections, owners) = sources.ReadConnections();
                    }
                    catch (System.ComponentModel.Win32Exception)
                    {
                        connections = [];
                        connectionStatus = "unavailable";
                    }

                    foreach (var delta in usage) AddUsage(now, delta);
                    var generations = attribution?.ObservedProcesses ?? [];
                    AddApplicationUsage(now, generations);

                    if (currentTick % 5 == 0 || pending.Count >= TrafficUsageWriter.BucketLimit)
                    {
                        QueuePending();
                    }
                    state.Publish(new TrafficFrame(now, adapters, apps.Take(100).ToArray(), connections,
                        adapters.Count == 0 ? "unavailable" : "ready", attributionStatus, connectionStatus,
                        previousEtwLoss + etwLost, previousQueueLoss + queueLost,
                        owners, diagnostics, writes.LostBuckets,
                        ApplicationsTruncated: generations.Count > 4096,
                        ObservedProcesses: generations.Count <= 4096 ? generations :
                            generations.OrderByDescending(row => row.Download + row.Upload).Take(4096).ToArray()));
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    logger.LogWarning("Traffic sample failed ({Failure}).", ex.GetType().Name);
                    tracker.Reset();
                    state.Publish(state.Current with
                    {
                        ObservedUtcMs = now,
                        Adapters = [],
                        Applications = [],
                        ObservedProcesses = [],
                        ApplicationsTruncated = false,
                        Connections = [],
                        ConnectionOwners = [],
                        AdapterStatus = "unavailable",
                        AttributionStatus = "unavailable",
                        ConnectionStatus = "unavailable",
                        PersistenceLostBuckets = writes.LostBuckets
                    });
                }
            }
        }
        finally
        {
            StopMeter(clock.GetUtcNow().ToUnixTimeMilliseconds());
            writerCancellation.CancelAfter(TimeSpan.FromSeconds(3));
            try
            {
                if (pending.Count > 0)
                {
                    await writes.EnqueueAsync(pending.Select(item => (item.Key.Minute, item.Value)).ToArray(), writerCancellation.Token);
                    pending.Clear();
                }
            }
            catch (OperationCanceledException)
            {
                writes.RecordLoss(pending.Count);
            }
            finally { writes.Complete(); }
            await writer;
            if (writes.LostBuckets > 0) logger.LogWarning("Traffic persistence dropped {BucketUpdates} bucket updates.", writes.LostBuckets);
        }

        void StopMeter(long now)
        {
            if (attribution is not { } meter) return;
            attribution = null;
            meter.Dispose();
            var (_, _, etwLoss, queueLoss) = meter.Drain();
            AddApplicationUsage(now, meter.ObservedProcesses);
            previousEtwLoss += etwLoss;
            previousQueueLoss += queueLoss;
            if (etwLoss != 0 || queueLoss != 0)
                logger.LogWarning("Stopped ETW session with {EtwLost} ETW and {QueueLost} queue losses.", etwLoss, queueLoss);
        }

        void AddApplicationUsage(long now, IReadOnlyList<AppProcessTraffic> processes)
        {
            foreach (var process in processes)
            {
                var image = metadata?.FindOrSchedule(process);
                AddUsage(now, new UsageDelta("application", image is null ? "image:unverified" : $"image:{image.Id}",
                    image?.DisplayName ?? "Unknown", process.Download, process.Upload));
            }
        }

        void AddUsage(long now, UsageDelta delta)
        {
            var key = (now / 60_000 * 60_000, delta.Category, delta.Key);
            if (pending.TryGetValue(key, out var prior))
                pending[key] = delta with { Download = prior.Download + delta.Download, Upload = prior.Upload + delta.Upload };
            else if (pending.Count < TrafficUsageWriter.BucketLimit)
                pending[key] = delta;
            else
                writes.RecordLoss(1);
        }

        void QueuePending()
        {
            if (pending.Count > 0 && writes.TryEnqueue(pending.Select(item => (item.Key.Minute, item.Value)).ToArray()))
            {
                pending.Clear();
            }
        }
    }
}

internal sealed record TrafficSources(
    Func<ApplicationMeter?> StartMeter,
    Func<IReadOnlyList<InterfaceCounters>> ReadInterfaces,
    Func<(IReadOnlyList<NetworkConnection> Connections, IReadOnlyList<int> Owners)> ReadConnections,
    Func<IReadOnlyList<(long Minute, UsageDelta Delta)>, CancellationToken, Task> WriteUsage);
