using System.Diagnostics;
using System.IO;
using System.Text.Json;
using Microsoft.Web.WebView2.Core;
using WireVanta.Contracts.V1;
using WireVanta.IPC.Client;
using WireVanta.Platform.Windows;

namespace WireVanta.Desktop;

internal sealed class DesktopAcceptanceEvidence(string file, int fixturePid, bool dashboardRequested)
{
    private readonly Dictionary<string, string> previous = new(StringComparer.Ordinal);
    public bool HasFirewallFixture => fixturePid > 0;
    public bool DashboardRequested => dashboardRequested;

    public void Record(string stage, string details)
    {
        if (previous.TryGetValue(stage, out var last) && last == details) return;
        try
        {
            File.AppendAllText(file, FormattableString.Invariant($"{DateTimeOffset.UtcNow:O} {stage} {details}{Environment.NewLine}"));
            previous[stage] = details;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Trace.TraceWarning("Acceptance evidence could not be written (0x{0:X8}).", ex.HResult);
        }
    }

    public void Resolve(FirewallSnapshot snapshot)
    {
        var lookup = snapshot.CallerLookupPids.Contains(fixturePid);
        var backend = snapshot.CandidateDiagnostics.FirstOrDefault(row => row.StartsWith(
            FormattableString.Invariant($"{fixturePid}="), StringComparison.Ordinal)) ?? "not-observed";
        var backendListed = snapshot.Applications.Any(app => app.ProcessId == fixturePid);
        var result = "not-requested";
        FirewallCandidates.Resolve(snapshot, FirewallPolicy.ReadRunningImage, (pid, outcome) =>
        {
            if (pid == fixturePid) result = outcome;
        });
        var inBridge = snapshot.Applications.Any(app => app.ProcessId == fixturePid);
        Record("FirewallBridge", FormattableString.Invariant(
            $"pid={fixturePid}; service={backend}; backendListed={backendListed}; callerLookup={lookup}; callerResult={result}; listed={inBridge}; count={snapshot.Applications.Count}"));
    }

    public async Task ObserveFirewallDomAsync(CoreWebView2 webView, CancellationToken token)
    {
        try
        {
            if (await ReadFirewallDomAsync(webView, token) is { } dom)
                Record("FirewallUI", FormattableString.Invariant(
                    $"pid={fixturePid}; listed={dom.ProcessIds.Contains(fixturePid)}; enabled={dom.Enabled}; count={dom.ProcessIds.Length}"));
        }
        catch (Exception ex) when (ex is OperationCanceledException or InvalidOperationException or JsonException or System.Runtime.InteropServices.COMException)
        {
            Record("FirewallUIError", $"code=0x{ex.HResult:X8}");
        }
    }

    internal static async Task<FirewallDom?> ReadFirewallDomAsync(CoreWebView2 webView, CancellationToken token)
    {
        await Task.Delay(350, token);
        var result = await webView.ExecuteScriptAsync("""
                (() => {
                    if (location.hash !== '#/firewall') return null;
                    const list = document.querySelector('select[data-firewall-candidates]');
                    return list === null ? null : {
                        ProcessIds: Array.from(list.querySelectorAll('option[data-process-id]'),
                          option => Number(option.dataset.processId)),
                        Enabled: !list.disabled
                    };
                })()
                """);
        return JsonSerializer.Deserialize<FirewallDom>(result);
    }

    internal sealed record FirewallDom(int[] ProcessIds, bool Enabled);

    public async Task MeasureDashboardAsync(CoreWebView2 webView, CancellationToken token)
    {
        const string measure = """
            (async () => {
                const frame = () => new Promise(resolve => requestAnimationFrame(resolve));
                async function waitFor(predicate, stage) {
                    const deadline = Date.now() + 5000;
                    while (Date.now() < deadline) {
                        if (predicate()) return;
                        await frame();
                    }
                    throw new Error(stage);
                }
                const overviewReady = () => document.querySelector('#connection-title') &&
                    document.querySelector('.service-state[data-state="ready"]') &&
                    document.querySelector('#page-content select option');
                await waitFor(overviewReady, 'Overview service and adapters unavailable');
                const traffic = document.querySelector('nav a[href="#/traffic"]');
                const overview = document.querySelector('nav a[href="#/"]');
                if (!traffic || !overview) throw new Error('Dashboard routes unavailable');
                const timings = [];
                for (let trial = 0; trial < 20; trial++) {
                    traffic.click();
                    await waitFor(() => location.hash === '#/traffic' && !document.querySelector('#connection-title'), 'Traffic navigation timed out');
                    const start = performance.now();
                    const startUtc = Date.now();
                    overview.click();
                    await waitFor(() => location.hash === '#/' && overviewReady(), 'Overview navigation timed out');
                    await frame();
                    const duration = performance.now() - start;
                    if (Date.now() - startUtc >= 5000 || duration >= 5000) throw new Error('Dashboard frame timed out');
                    timings.push(duration);
                }
                return timings;
            })()
            """;
        try
        {
            var response = await webView.CallDevToolsProtocolMethodAsync("Runtime.evaluate", JsonSerializer.Serialize(new
            { expression = measure, awaitPromise = true, returnByValue = true })).WaitAsync(TimeSpan.FromSeconds(120), token);
            using var json = JsonDocument.Parse(response);
            if (json.RootElement.TryGetProperty("exceptionDetails", out var failure))
            {
                var description = failure.TryGetProperty("exception", out var exception) && exception.TryGetProperty("description", out var message)
                    ? message.GetString()?.Split('\n')[0] : "unknown";
                Record("DashboardFailure", $"Renderer: {description}");
                return;
            }

            var durations = json.RootElement.GetProperty("result").GetProperty("value").Deserialize<double[]>();
            if (durations is not { Length: 20 } || durations.Any(duration => !double.IsFinite(duration) || duration <= 0 || duration >= 5000))
            {
                Record("DashboardFailure", "Invalid trial evidence");
                return;
            }

            for (var index = 0; index < durations.Length; index++)
                Record("DashboardTrial", FormattableString.Invariant($"n={index + 1}; ms={durations[index]:F3}"));
        }
        catch (Exception ex) when (ex is OperationCanceledException or TimeoutException or InvalidOperationException or KeyNotFoundException or JsonException or System.Runtime.InteropServices.COMException)
        {
            Record("DashboardFailure", $"{ex.GetType().Name}: 0x{ex.HResult:X8}");
        }
    }
}
