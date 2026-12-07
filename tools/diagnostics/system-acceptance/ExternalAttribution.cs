using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using WireVanta.Contracts;
using WireVanta.Contracts.V1;
using WireVanta.IPC.Client;

namespace WireVanta.Acceptance;

internal static partial class Program
{
    private const int ExternalWindowMs = 3500;
    private const int SnapshotPeriodMs = 1000;

    private sealed record Generation(int Pid, long CreationUtcTicks);
    private sealed record SocketReceipt(long BeginUtcMs, long EndUtcMs, int Bytes);
    private sealed record SenderEvidence(string Protocol, Generation Process, SocketReceipt Socket);
    private sealed record Observation(TelemetrySnapshot Frame, long ReadUtcMs, long PollMs);

    private static Generation Identify(Process process) => new(process.Id, process.StartTime.ToUniversalTime().Ticks);

    private static async Task<Generation> ServiceGenerationAsync(CancellationToken token)
    {
        // An ordinary Reader cannot open the LocalService process handle, but Windows exposes its
        // creation time through Win32_Process. Keep this query outside the polling loop.
        var powershell = Path.Combine(Environment.SystemDirectory, "WindowsPowerShell", "v1.0", "powershell.exe");
        const string query = """
            $ErrorActionPreference = 'Stop'
            $service = Get-CimInstance Win32_Service -Filter "Name='WireVanta'"
            if ($service.State -ne 'Running' -or !$service.ProcessId) { exit 1 }
            $process = Get-CimInstance Win32_Process -Filter ('ProcessId=' + $service.ProcessId)
            if ($process.Name -ne 'WireVanta.Service.exe' -or !$process.CreationDate) { exit 1 }
            [Console]::WriteLine(('{0} {1}' -f $process.ProcessId, $process.CreationDate.ToUniversalTime().Ticks))
            """;
        using var worker = Process.Start(new ProcessStartInfo(powershell, ["-NoProfile", "-NonInteractive", "-Command", query])
        { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true })
            ?? throw new IOException("Could not read the service generation from Windows.");
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromSeconds(5));
        try
        {
            var value = await worker.StandardOutput.ReadLineAsync(timeout.Token);
            await worker.WaitForExitAsync(timeout.Token);
            if (worker.ExitCode != 0 || value?.Split(' ') is not [var pidText, var creationText] ||
                !int.TryParse(pidText, CultureInfo.InvariantCulture, out var pid) ||
                !long.TryParse(creationText, CultureInfo.InvariantCulture, out var creation) || pid <= 0 || creation <= 0)
                throw new IOException("Expected one live WireVanta service generation from Windows.");
            return new(pid, creation);
        }
        finally
        {
            if (!worker.HasExited)
            {
                try { worker.Kill(); }
                catch (InvalidOperationException) when (worker.HasExited) { }
            }
        }
    }

    private static async Task<int> ExternalSenderAsync(string mode, string address, string port)
    {
        var peer = LabAddress(address);
        if (mode is not ("tcp" or "udp") || IsLocalAddress(peer)) return 2;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(14));
        var begin = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var bytes = await ExchangeAsync(new(peer, PeerPort(port)), mode == "tcp", timeout.Token);
        Console.WriteLine(JsonSerializer.Serialize(new SocketReceipt(begin, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), bytes)));
        // Keep the PID reserved until the coordinator has validated all telemetry frames.
        using var hold = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        await Console.In.ReadLineAsync(hold.Token);
        return 0;
    }

    private static async Task<int> ExternalTrafficAsync(TextWriter output, string ipv4, string ipv6, string port, CancellationToken token)
    {
        var cases = new List<(IPAddress Address, bool Tcp)>();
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
            cases.Add((address, true));
            cases.Add((address, false));
        }
        if (cases.Count == 0) return 1;

        using var client = new LocalHealthClient(PipeAddress.Production);
        var generation = await ServiceGenerationAsync(token);
        await client.GetAsync(token);
        var baseline = await client.GetTelemetryAsync(token);
        var clock = Stopwatch.StartNew();
        using var sampler = CancellationTokenSource.CreateLinkedTokenSource(token);
        var observations = new List<Observation>();
        var collecting = ObserveExternalFramesAsync(client, observations, clock, sampler.Token);
        var workers = new List<Process>();
        var evidence = new List<SenderEvidence>();
        try
        {
            try
            {
                foreach (var (address, tcp) in cases)
                {
                    if (collecting.IsCompleted) await collecting;
                    var executable = Environment.ProcessPath ?? throw new InvalidOperationException("Published probe required.");
                    var start = new ProcessStartInfo(executable, ["--external-sender", tcp ? "tcp" : "udp", address.ToString(), port])
                    { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardInput = true };
                    var worker = Process.Start(start) ?? throw new InvalidOperationException("Could not start external sender.");
                    workers.Add(worker);
                    var identity = Identify(worker);
                    using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
                    timeout.CancelAfter(TimeSpan.FromSeconds(14));
                    var line = await worker.StandardOutput.ReadLineAsync(timeout.Token);
                    var receipt = line is null ? null : JsonSerializer.Deserialize<SocketReceipt>(line);
                    if (receipt is null || receipt.Bytes != (tcp ? TcpBytes : Datagrams * DatagramBytes))
                        throw new IOException("External sender has no valid socket receipt.");
                    var protocol = $"{address.AddressFamily} {(tcp ? "TCP" : "UDP")}";
                    evidence.Add(new(protocol, identity, receipt));
                    await output.WriteLineAsync($"SENDER {JsonSerializer.Serialize(evidence[^1])}");
                    await Task.Delay(ExternalWindowMs, timeout.Token);
                }
                // Give the final sender the same single extra publication tick as the earlier senders.
                await Task.Delay(SnapshotPeriodMs, token);
            }
            finally
            {
                sampler.Cancel();
                try { await collecting; }
                catch (OperationCanceledException) when (!token.IsCancellationRequested) { }
                catch (Grpc.Core.RpcException ex) when (ex.StatusCode == Grpc.Core.StatusCode.Cancelled && !token.IsCancellationRequested) { }
            }

            var serviceAfter = await ServiceGenerationAsync(token);
            var frameIssue = ValidateExternalWindow(generation, serviceAfter, baseline, observations);
            var identitiesMatch = DistinctSenders(evidence) && workers.All(worker => !worker.HasExited);
            var passed = frameIssue is null && identitiesMatch;
            await output.WriteLineAsync($"WINDOW {JsonSerializer.Serialize(new { generation, serviceAfter, baseline = baseline.ObservedUtcMs, frameIssue })}");
            var pids = evidence.Select(sender => sender.Process.Pid).ToHashSet();
            foreach (var (observation, sequence) in observations.Select((item, index) => (item, index + 1)))
            {
                var frame = observation.Frame;
                await output.WriteLineAsync($"FRAME {JsonSerializer.Serialize(new { sequence, frame.ObservedUtcMs, observation.ReadUtcMs, observation.PollMs, frame.EtwLostEvents, frame.QueueLostEvents, apps = frame.Applications.Where(app => pids.Contains(app.ProcessId)), recoveries = frame.EtwDiagnostics?.Recoveries.Where(row => pids.Contains(row.ProcessId)) })}");
            }
            foreach (var sender in evidence)
            {
                var (up, down, correct) = EvaluateExternalSender(sender, observations);
                correct &= frameIssue is null && identitiesMatch;
                var mismatch = Math.Max(Math.Abs(up - sender.Socket.Bytes), Math.Abs(down - sender.Socket.Bytes)) / (double)sender.Socket.Bytes;
                var firstObserved = observations.FirstOrDefault(item => item.Frame.ObservedUtcMs >= sender.Socket.BeginUtcMs &&
                    item.Frame.Applications.Any(app => app.ProcessId == sender.Process.Pid));
                await output.WriteLineAsync($"TIMING {JsonSerializer.Serialize(new
                {
                    sender.Process.Pid,
                    firstSnapshotMinusSocketEndMs = firstObserved?.Frame.ObservedUtcMs - sender.Socket.EndUtcMs,
                    firstReadMinusSocketEndMs = firstObserved?.ReadUtcMs - sender.Socket.EndUtcMs
                })}");
                await output.WriteLineAsync(FormattableString.Invariant(
                    $"Non-loopback {sender.Protocol} {(correct ? "PASS" : "FAIL")}; socket bidirectional={sender.Socket.Bytes}; ETW sent={up}; received={down}; difference={mismatch:P2}; lost={observations.LastOrDefault()?.Frame.LostEvents}"));
                passed &= correct;
            }
            return passed ? 0 : 1;
        }
        finally
        {
            foreach (var worker in workers)
            {
                using (worker)
                {
                    if (worker.HasExited) continue;
                    try { worker.StandardInput.Close(); }
                    catch (IOException) when (worker.HasExited) { }
                    if (!worker.WaitForExit(1000))
                    {
                        try { worker.Kill(); }
                        catch (InvalidOperationException) when (worker.HasExited) { }
                    }
                }
            }
        }
    }

    private static async Task ObserveExternalFramesAsync(LocalHealthClient client, List<Observation> observations, Stopwatch clock, CancellationToken token)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(100));
        do
        {
            var frame = await client.GetTelemetryAsync(token, includeEtwDiagnostics: true);
            observations.Add(new(frame, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), clock.ElapsedMilliseconds));
        } while (await timer.WaitForNextTickAsync(token));
    }

    private static string? ValidateExternalWindow(Generation before, Generation after, TelemetrySnapshot baseline, List<Observation> observations)
    {
        if (before != after) return "service-generation-changed";
        if (observations.Count == 0 || observations[0].PollMs > SnapshotPeriodMs) return "no-initial-observation";
        var prior = baseline;
        var priorRead = 0L;
        foreach (var item in observations)
        {
            var frame = item.Frame;
            // The service publishes its deltas once per second. A polling gap of one tick can skip a frame.
            if (item.PollMs - priorRead >= SnapshotPeriodMs) return "polling-gap";
            if (frame.ObservedUtcMs < prior.ObservedUtcMs || frame.ObservedUtcMs > item.ReadUtcMs)
                return "invalid-frame-time";
            if (frame.ObservedUtcMs == prior.ObservedUtcMs && !frame.Applications.SequenceEqual(prior.Applications))
                return "conflicting-snapshot";
            if (frame is not { AttributionStatus: "ready", LostEvents: 0, EtwLostEvents: 0, QueueLostEvents: 0 }) return "attribution-or-loss";
            prior = frame;
            priorRead = item.PollMs;
        }
        return null;
    }

    private static bool DistinctSenders(IReadOnlyCollection<SenderEvidence> senders) =>
        senders.Select(sender => sender.Process.Pid).Distinct().Count() == senders.Count;

    private static (long Up, long Down, bool Correct) EvaluateExternalSender(SenderEvidence sender, IEnumerable<Observation> observations)
    {
        var frames = observations.Select(item => item.Frame).Where(frame => frame.ObservedUtcMs >= sender.Socket.BeginUtcMs)
            .DistinctBy(frame => frame.ObservedUtcMs).ToArray();
        var apps = frames.SelectMany(frame => frame.Applications.Where(app => app.ProcessId == sender.Process.Pid)).ToArray();
        var up = apps.Sum(app => long.Parse(app.UploadBytes, CultureInfo.InvariantCulture));
        var down = apps.Sum(app => long.Parse(app.DownloadBytes, CultureInfo.InvariantCulture));
        var deadline = sender.Socket.EndUtcMs + ExternalWindowMs + SnapshotPeriodMs;
        var outsideDeadline = frames.Any(frame => frame.ObservedUtcMs > deadline && frame.Applications.Any(app =>
            app.ProcessId == sender.Process.Pid && (app.UploadBytes != "0" || app.DownloadBytes != "0")));
        var correct = sender.Socket.Bytes > 0 && !outsideDeadline &&
            frames.Any(frame => frame.ObservedUtcMs >= sender.Socket.EndUtcMs && frame.ObservedUtcMs <= deadline) &&
            apps.All(app => app.Name.Equals(ImageName, StringComparison.OrdinalIgnoreCase)) &&
            Math.Max(Math.Abs(up - sender.Socket.Bytes), Math.Abs(down - sender.Socket.Bytes)) <= sender.Socket.Bytes / 10D;
        return (up, down, correct);
    }
}
