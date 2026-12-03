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
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1), clock);
        var collect = (await settings.ReadAsync(stoppingToken)).CaptureEnabled;
        var tick = 0;
        string? lastTraceFailure = null;
        long attributedSent = 0, attributedReceived = 0, unknownSent = 0, unknownReceived = 0;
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
                        attribution?.Dispose();
                        attribution = null;
                        attributedSent = attributedReceived = unknownSent = unknownReceived = 0;
                        await FlushAsync(stoppingToken);
                        state.Publish(new TrafficFrame(now, [], [], [], "disabled", "disabled", "disabled", 0));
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

                    state.Publish(new TrafficFrame(now, adapters, apps.Take(100).ToArray(), connections,
                        adapters.Count == 0 ? "unavailable" : "ready", attributionStatus, connectionStatus, etwLost, queueLost, owners, diagnostics));
                    foreach (var delta in usage.Concat(apps.GroupBy(app => app.Name, StringComparer.Ordinal)
                        .Select(group => new UsageDelta("application", group.Key, group.Key,
                            group.Sum(app => app.Download), group.Sum(app => app.Upload)))))
                    {
                        var key = (now / 60_000 * 60_000, delta.Category, delta.Key);
                        if (pending.TryGetValue(key, out var prior))
                        {
                            pending[key] = delta with { Download = prior.Download + delta.Download, Upload = prior.Upload + delta.Upload };
                        }
                        else if (pending.Count < 500)
                        {
                            pending[key] = delta;
                        }
                    }

                    if (currentTick % 5 == 0 || pending.Count >= 500)
                    {
                        await FlushAsync(stoppingToken);
                    }
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    logger.LogWarning("Traffic sample failed ({Failure}).", ex.GetType().Name);
                    tracker.Reset();
                    state.Publish(new TrafficFrame(now, [], [], [], "unavailable", "unavailable", "unavailable", 0));
                }
            }
        }
        finally
        {
            attribution?.Dispose();
            using var flushTimeout = new CancellationTokenSource(TimeSpan.FromSeconds(3));
            try
            {
                await FlushAsync(flushTimeout.Token);
            }
            catch (Exception ex)
            {
                logger.LogWarning("Final traffic write failed ({Failure}).", ex.GetType().Name);
            }
        }

        async Task FlushAsync(CancellationToken cancellationToken)
        {
            if (pending.Count == 0)
            {
                return;
            }

            await store.AddUsageAsync(pending.Select(item => (item.Key.Minute, item.Value)).ToArray(), cancellationToken);
            pending.Clear();
        }
    }
}
