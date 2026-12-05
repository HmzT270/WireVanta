using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using Grpc.Core;
using WireVanta.Contracts;
using WireVanta.Contracts.V1;
using WireVanta.IPC.Client;

namespace WireVanta.Acceptance;

internal static partial class Program
{
    private static int Duration(string value) =>
        int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var seconds) && seconds is >= 5 and <= 86400
            ? seconds : throw new ArgumentException("Duration must be 5–86400 seconds.");

    private static int PeerPort(string value) =>
        int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var port) && port is >= 1024 and <= 65535
            ? port : throw new ArgumentException("Specify the lab port (1024–65535).");

    private static IPAddress LabAddress(string value) =>
        IPAddress.TryParse(value, out var address) && !IPAddress.IsLoopback(address) &&
        !address.Equals(IPAddress.Any) && !address.Equals(IPAddress.IPv6Any) && !address.IsIPv6Multicast &&
        !address.IsIPv6LinkLocal && !address.IsIPv4MappedToIPv6 &&
        (address.AddressFamily != AddressFamily.InterNetwork || address.GetAddressBytes()[0] is > 0 and < 224)
            ? address : throw new ArgumentException("An explicit, routed unicast lab address is required.");

    private static bool IsLocalAddress(IPAddress address) => NetworkInterface.GetAllNetworkInterfaces()
        .Any(adapter => adapter.GetIPProperties().UnicastAddresses.Any(row => row.Address.Equals(address)));

    private static async Task<int> PeerServerAsync(TextWriter output, string bind, string requester, string port)
    {
        try
        {
            var local = LabAddress(bind);
            var remote = LabAddress(requester);
            if (!IsLocalAddress(local) || IsLocalAddress(remote) || local.AddressFamily != remote.AddressFamily)
                throw new ArgumentException("Use two independent lab systems and the same address family.");
            using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(5));
            await ServePeerAsync(output, new(local, PeerPort(port)), remote, timeout.Token);
            return 0;
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or SocketException or OperationCanceledException)
        {
            await output.WriteLineAsync($"Peer FAIL {ex.GetType().Name}; code=0x{ex.HResult:X8}");
            return 1;
        }
    }

    private static async Task ServePeerAsync(TextWriter output, IPEndPoint endpoint, IPAddress requester, CancellationToken token)
    {
        using var tcp = new TcpListener(endpoint);
        using var udp = new UdpClient(endpoint);
        tcp.Start(1);
        await output.WriteLineAsync($"Peer ready; family={endpoint.AddressFamily}; port={endpoint.Port}; deadline=5 minutes.");
        using (var connection = await tcp.AcceptTcpClientAsync(token))
        {
            if (connection.Client.RemoteEndPoint is not IPEndPoint remote || !remote.Address.Equals(requester))
                throw new IOException("Unexpected TCP requester.");
            using var stream = connection.GetStream();
            var bytes = new byte[TcpBytes];
            await stream.ReadExactlyAsync(bytes, token);
            await stream.WriteAsync(bytes, token);
            await output.WriteLineAsync($"Peer TCP received={bytes.Length}; sent={bytes.Length}");
        }
        var counted = 0;
        while (counted < Datagrams)
        {
            var packet = await udp.ReceiveAsync(token);
            if (!packet.RemoteEndPoint.Address.Equals(requester)) continue;
            if (packet.Buffer.Length != DatagramBytes) throw new IOException("Unexpected fixture datagram size.");
            if (await udp.SendAsync(packet.Buffer, packet.RemoteEndPoint, token) != DatagramBytes)
                throw new IOException("Short datagram send.");
            counted++;
        }
        await output.WriteLineAsync($"Peer UDP received={counted * DatagramBytes}; sent={counted * DatagramBytes}");
    }

    private static async Task<int> PeerFixtureAsync()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        foreach (var address in new[] { IPAddress.Loopback, IPAddress.IPv6Loopback })
        {
            using var reserved = new TcpListener(address, 0);
            reserved.Start();
            var endpoint = (IPEndPoint)reserved.LocalEndpoint;
            reserved.Stop();
            var server = ServePeerAsync(Console.Out, endpoint, address, timeout.Token);
            if (await ExchangeAsync(endpoint, tcp: true, timeout.Token) != TcpBytes ||
                await ExchangeAsync(endpoint, tcp: false, timeout.Token) != Datagrams * DatagramBytes) return 1;
            await server;
        }
        return 0;
    }

    private static async Task<int> ExchangeAsync(IPEndPoint endpoint, bool tcp, CancellationToken token)
    {
        var request = new byte[tcp ? TcpBytes : DatagramBytes];
        System.Security.Cryptography.RandomNumberGenerator.Fill(request);
        if (tcp)
        {
            using var client = new TcpClient(endpoint.AddressFamily);
            await client.ConnectAsync(endpoint, token);
            using var stream = client.GetStream();
            await stream.WriteAsync(request, token);
            var response = new byte[request.Length];
            await stream.ReadExactlyAsync(response, token);
            if (!request.AsSpan().SequenceEqual(response)) throw new IOException("TCP echo differed.");
            return response.Length;
        }
        using var udp = new UdpClient(endpoint.AddressFamily);
        udp.Connect(endpoint);
        for (var i = 0; i < Datagrams; i++)
        {
            if (await udp.SendAsync(request, token) != request.Length)
                throw new IOException("Short UDP fixture send.");
            var response = await udp.ReceiveAsync(token);
            if (!request.AsSpan().SequenceEqual(response.Buffer))
                throw new IOException("UDP echo differed.");
        }
        return request.Length * Datagrams;
    }

    private static async Task<int> ExternalTrafficAsync(TextWriter output, string ipv4, string ipv6, string port, CancellationToken token)
    {
        using var client = new LocalHealthClient(PipeAddress.Production);
        var passed = true;
        var exercised = false;
        foreach (var (literal, family) in new[] { (ipv4, AddressFamily.InterNetwork), (ipv6, AddressFamily.InterNetworkV6) })
        {
            if (literal == "-")
            {
                await output.WriteLineAsync($"Non-loopback {family} BLOCKED no approved peer address.");
                continue;
            }
            var address = LabAddress(literal);
            if (IsLocalAddress(address) || address.AddressFamily != family)
                throw new ArgumentException("The peer must be a different system in the requested address family.");
            exercised = true;
            var endpoint = new IPEndPoint(address, PeerPort(port));
            foreach (var tcp in new[] { true, false })
            {
                var mode = $"Non-loopback {family} {(tcp ? "TCP" : "UDP")}";
                var baseline = await client.GetTelemetryAsync(token);
                var frames = new Dictionary<long, TelemetrySnapshot>();
                using var timer = CancellationTokenSource.CreateLinkedTokenSource(token);
                timer.CancelAfter(TimeSpan.FromSeconds(14));
                using var sampler = CancellationTokenSource.CreateLinkedTokenSource(token);
                var collecting = CollectAsync(client, frames, sampler.Token);
                var sent = 0;
                try
                {
                    sent = await ExchangeAsync(endpoint, tcp, timer.Token);
                    await Task.Delay(3500, timer.Token);
                }
                catch (Exception ex) when (!token.IsCancellationRequested &&
                    ex is IOException or SocketException or OperationCanceledException)
                {
                    await output.WriteLineAsync($"{mode} FAIL {ex.GetType().Name}; code=0x{ex.HResult:X8}");
                    sent = 0;
                }
                finally
                {
                    sampler.Cancel();
                    try { await collecting; }
                    catch (OperationCanceledException) when (!token.IsCancellationRequested) { }
                    catch (RpcException ex) when (ex.StatusCode == StatusCode.Cancelled && !token.IsCancellationRequested) { }
                }
                var observed = frames.Values.Where(frame => frame.ObservedUtcMs > baseline.ObservedUtcMs).ToArray();
                var apps = observed.SelectMany(frame => frame.Applications.Where(app => app.ProcessId == Environment.ProcessId)).ToArray();
                var up = apps.Sum(app => long.Parse(app.UploadBytes, CultureInfo.InvariantCulture));
                var down = apps.Sum(app => long.Parse(app.DownloadBytes, CultureInfo.InvariantCulture));
                var last = observed.LastOrDefault();
                var mismatch = sent == 0 ? double.PositiveInfinity : Math.Max(Math.Abs(up - sent), Math.Abs(down - sent)) / (double)sent;
                var correct = sent > 0 && mismatch <= 0.1 && last is { AttributionStatus: "ready", LostEvents: 0 } &&
                    apps.All(app => app.Name.Equals(ImageName, StringComparison.OrdinalIgnoreCase));
                await output.WriteLineAsync(FormattableString.Invariant(
                    $"{mode} {(correct ? "PASS" : "FAIL")}; socket bidirectional={sent}; ETW sent={up}; received={down}; difference={mismatch:P2}; lost={last?.LostEvents}"));
                passed &= correct;
            }
        }
        return exercised && passed ? 0 : 1;
    }

    private static async Task<int> ObserveAsync(TextWriter output, int seconds, int intervalMs, CancellationToken token)
    {
        if (intervalMs is not (250 or 10000)) return 2;
        using var client = new LocalHealthClient(PipeAddress.Production);
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(intervalMs));
        var clock = Stopwatch.StartNew();
        do
        {
            try
            {
                var data = await client.GetTelemetryAsync(token);
                var ready = data.Adapters.Count(adapter => adapter.HasDownloadPerSecond && adapter.HasUploadPerSecond);
                await output.WriteLineAsync(FormattableString.Invariant(
                    $"SAMPLE {DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()},{data.ObservedUtcMs},{data.AdapterStatus},{data.AttributionStatus},{ready},{data.Adapters.Count},{data.EtwLostEvents},{data.QueueLostEvents}"));
            }
            catch (RpcException ex)
            {
                await output.WriteLineAsync(FormattableString.Invariant($"SAMPLE-ERROR {DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()},{ex.StatusCode}"));
                await WriteRpcFailureAsync(output, "observe.telemetry", ex, token.IsCancellationRequested);
                return 1;
            }
        }
        while (clock.Elapsed < TimeSpan.FromSeconds(seconds) && await timer.WaitForNextTickAsync(token));
        return 0;
    }

    private static async Task<int> ReferenceLoadAsync(TextWriter output, int seconds, CancellationToken token)
    {
        using var client = new LocalHealthClient(PipeAddress.Production);
        var clock = Stopwatch.StartNew();
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(30));
        while (clock.Elapsed + TimeSpan.FromSeconds(10) < TimeSpan.FromSeconds(seconds))
        {
            var baseline = await client.GetTelemetryAsync(token);
            var frames = new Dictionary<long, TelemetrySnapshot>();
            var transfers = new List<(long Bytes, int Sender, long CreationFileTime)>(Protocols.Length);
            using var sampler = CancellationTokenSource.CreateLinkedTokenSource(token);
            var collecting = CollectAsync(client, frames, sampler.Token);
            try
            {
                foreach (var protocol in Protocols)
                    transfers.Add(await TransferAsync(protocol, token));
                await Task.Delay(3500, token);
            }
            finally
            {
                sampler.Cancel();
                try { await collecting; }
                catch (OperationCanceledException) when (!token.IsCancellationRequested) { }
                catch (RpcException ex) when (ex.StatusCode == StatusCode.Cancelled && !token.IsCancellationRequested) { }
            }
            var samples = frames.Values.Where(frame => frame.ObservedUtcMs > baseline.ObservedUtcMs).ToArray();
            var applications = samples.SelectMany(frame => frame.Applications)
                .Where(app => app.Name.Equals(ImageName, StringComparison.OrdinalIgnoreCase)).ToArray();
            var upByPid = applications.GroupBy(app => app.ProcessId).ToDictionary(
                group => group.Key, group => group.Sum(app => long.Parse(app.UploadBytes, CultureInfo.InvariantCulture)));
            var bytes = transfers.Sum(transfer => transfer.Bytes);
            var received = applications.Where(app => app.ProcessId == Environment.ProcessId)
                .Sum(app => long.Parse(app.DownloadBytes, CultureInfo.InvariantCulture));
            var sendersCorrect = transfers.All(transfer =>
                Math.Abs(upByPid.GetValueOrDefault(transfer.Sender) - transfer.Bytes) <= transfer.Bytes / 10D);
            var counters = samples.LastOrDefault();
            var passed = bytes == 2 * (TcpBytes + DatagramBytes * Datagrams) && sendersCorrect &&
                Math.Abs(received - bytes) <= bytes / 10D && counters is { AttributionStatus: "ready", EtwLostEvents: 0, QueueLostEvents: 0 };
            await output.WriteLineAsync(FormattableString.Invariant(
                $"ATTRIBUTION {(passed ? "PASS" : "FAIL")}; socket={bytes}; ETW received={received}; sendersMatched={sendersCorrect}; frames={samples.Length}; ETW lost={counters?.EtwLostEvents}; queue lost={counters?.QueueLostEvents}"));
            if (!passed) return 1;
            await output.WriteLineAsync(FormattableString.Invariant($"LOAD {DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()},{bytes}"));
            await timer.WaitForNextTickAsync(token);
        }
        return 0;
    }

    private static async Task<int> PolicyAsync(TextWriter output, bool restricted, CancellationToken token)
    {
        using var client = new LocalHealthClient(PipeAddress.Production);
        var view = await client.FirewallCommands.GetAsync(new FirewallRequest(), cancellationToken: token);
        await output.WriteLineAsync($"Service Firewall status={view.Status}; canModify={view.CanModify}; managed={view.Rules.Count}");
        if (!restricted) return view is { Status: "ready", CanModify: true } ? 0 : 1;
        if (view is not { Status: "policy-restricted", CanModify: false, Applications.Count: 0, CallerLookupPids.Count: 0 })
            return 1;
        try
        {
            var ticket = await client.FirewallCommands.PrepareAsync(new FirewallPrepare
            { RuleId = Guid.NewGuid().ToString("N"), Enable = true }, cancellationToken: token);
            if (ticket.Id.Length > 0)
                await client.FirewallCommands.CancelAsync(new FirewallId { Id = ticket.Id }, cancellationToken: token);
            return 1;
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.PermissionDenied)
        {
            await output.WriteLineAsync("Firewall prepare denied by the service. No ticket was issued.");
            return 0;
        }
    }
}
