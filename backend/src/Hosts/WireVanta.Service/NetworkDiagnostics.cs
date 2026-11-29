using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using WireVanta.Abstractions;
using WireVanta.Platform.Windows;

namespace WireVanta.Service;

internal sealed class NetworkDiagnostics(IUserOperationsStore store) : INetworkDiagnostics
{
    private readonly SemaphoreSlim gate = new(1);

    public async Task<DiagnosticRecord> RunAsync(string sid, string? externalHost, CancellationToken cancellationToken)
    {
        if (externalHost is not null && (externalHost.Length is < 3 or > 253 ||
                !externalHost.Contains('.', StringComparison.Ordinal) || Uri.CheckHostName(externalHost) != UriHostNameType.Dns))
        {
            throw new ArgumentException("Invalid diagnostic host.");
        }
        if (!await gate.WaitAsync(0, cancellationToken))
        {
            throw new InvalidOperationException("A diagnostic run is already active.");
        }
        try
        {
            var recent = await store.ReadDiagnosticsAsync(sid, cancellationToken);
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            if (recent.Count > 0 && recent[0].ObservedUtcMs > now - 10_000)
            {
                throw new InvalidOperationException("Diagnostics require a short interval between runs.");
            }

            var interfaces = NetworkDetails.ReadAdapters();
            var adapter = interfaces.Any(row => row.CanReadNeighbors) ? "ready" : "missing";
            var gateway = "missing";
            long? latency = null;
            if (NetworkDetails.FindGateway(interfaces) is { } route)
            {
                try
                {
                    using var ping = new Ping();
                    var reply = await ping.SendPingAsync(route.Address, TimeSpan.FromSeconds(2), cancellationToken: cancellationToken);
                    gateway = reply.Status switch
                    {
                        IPStatus.Success => "ready",
                        IPStatus.TimedOut => "timeout",
                        _ => "unreachable"
                    };
                    if (reply.Status == IPStatus.Success) latency = reply.RoundtripTime;
                }
                catch (PingException)
                {
                    gateway = "unavailable";
                }
            }

            var dns = externalHost is null ? "skipped" : await CheckDnsAsync(externalHost, cancellationToken);
            var result = new DiagnosticRecord(Guid.NewGuid().ToString("N"), now, adapter, gateway, dns, latency);
            await store.SaveDiagnosticAsync(sid, result, cancellationToken);
            return result;
        }
        finally
        {
            gate.Release();
        }
    }

    private static async Task<string> CheckDnsAsync(string host, CancellationToken cancellationToken)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(TimeSpan.FromSeconds(2));
        try
        {
            return (await Dns.GetHostAddressesAsync(host, deadline.Token)).Length > 0 ? "ready" : "unreachable";
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return "timeout";
        }
        catch (SocketException)
        {
            return "unreachable";
        }
    }
}
