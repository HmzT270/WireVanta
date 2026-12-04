using Microsoft.Extensions.Hosting.WindowsServices;
using WireVanta.Abstractions;
using WireVanta.Modules.Traffic;
using WireVanta.Persistence;
using WireVanta.Platform.Windows;

namespace WireVanta.Service;

internal sealed class TrafficWorker(
    SqliteStore store, TrafficState state, IMachineSettingsStore settings, ILogger<TrafficWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        ApplicationMeter? attribution = null;
        var tracker = new AdapterRateTracker();
        var clock = TimeProvider.System;
        var pending = new Dictionary<(long Minute, string Category, string Key), UsageDelta>();
        var writes = new TrafficUsageWriter();
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1), clock);
        var collect = (await settings.ReadAsync(stoppingToken)).CaptureEnabled;
        var tick = 0;
        string? lastTraceFailure = null;
        long attributedSent = 0, attributedReceived = 0, unknownSent = 0, unknownReceived = 0;
        long previousEtwLoss = 0, previousQueueLoss = 0;
        using var writerCancellation = new CancellationTokenSource();
        var writer = writes.RunAsync(store.AddUsageAsync,
            ex => logger.LogWarning("Traffic batch could not be stored ({Failure}).", ex.GetType().Name),
            writerCancellation.Token);
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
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

                    if (attribution is null && WindowsServiceHelpers.IsWindowsService())
                    {
                        attribution = new ApplicationMeter();
                        attribution.Start();
                    }

                    var (adapters, usage) = tracker.Observe(WindowsNetwork.ReadInterfaces(), clock.GetTimestamp(), clock);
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
                        connections = WindowsNetwork.ReadConnections(out owners);
                    }
                    catch (System.ComponentModel.Win32Exception)
                    {
                        connections = [];
                        connectionStatus = "unavailable";
                    }

                    foreach (var delta in usage) AddUsage(now, delta);
                    AddApplicationUsage(now, apps);

                    if (currentTick % 5 == 0 || pending.Count >= TrafficUsageWriter.BucketLimit)
                    {
                        QueuePending();
                    }
                    state.Publish(new TrafficFrame(now, adapters, apps.Take(100).ToArray(), connections,
                        adapters.Count == 0 ? "unavailable" : "ready", attributionStatus, connectionStatus,
                        previousEtwLoss + etwLost, previousQueueLoss + queueLost,
                        owners, diagnostics, writes.LostBuckets));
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
            var (apps, _, etwLoss, queueLoss) = meter.Drain();
            AddApplicationUsage(now, apps);
            previousEtwLoss += etwLoss;
            previousQueueLoss += queueLoss;
            if (etwLoss != 0 || queueLoss != 0)
                logger.LogWarning("Stopped ETW session with {EtwLost} ETW and {QueueLost} queue losses.", etwLoss, queueLoss);
        }

        void AddApplicationUsage(long now, IReadOnlyList<AppTraffic> apps)
        {
            foreach (var group in apps.GroupBy(app => app.Name, StringComparer.Ordinal))
                AddUsage(now, new UsageDelta("application", group.Key, group.Key,
                    group.Sum(app => app.Download), group.Sum(app => app.Upload)));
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
