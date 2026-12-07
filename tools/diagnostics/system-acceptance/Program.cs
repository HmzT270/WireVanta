using System.Diagnostics;
using System.Globalization;
using System.IO.Pipes;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using Grpc.Core;
using Microsoft.Data.Sqlite;
using WireVanta.Contracts;
using WireVanta.Contracts.V1;
using WireVanta.IPC.Client;
using WireVanta.Platform.Windows;

namespace WireVanta.Acceptance;

internal static partial class Program
{
    private const int TcpBytes = 256 * 1024;
    private const int DatagramBytes = 512;
    private const int Datagrams = 64;
    private const int BurstRuns = 10;
    private const int RequiredLateTcpRecoveries = 8;
    private const string ImageName = "WireVanta.Acceptance";

    private static async Task<int> Main(string[] args)
    {
        if (args is ["--peer-server", var bind, var requester, var peerPort])
            return await PeerServerAsync(Console.Out, bind, requester, peerPort);
        if (args is ["--peer-fixture"])
            return await PeerFixtureAsync();
        if (args is ["--external-attribution-fixture"])
            return ExternalAttributionFixture(Console.Out);
        if (args is ["--external-sender", var senderMode, var senderAddress, var senderPort])
            return await ExternalSenderAsync(senderMode, senderAddress, senderPort);
        if (args is ["--send", var protocol, var port] && Protocols.Contains(protocol) &&
            int.TryParse(port, NumberStyles.None, CultureInfo.InvariantCulture, out var value) && value is > 0 and <= 65535)
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            await SendAsync(protocol, value, timeout.Token);
            return 0;
        }
        if (args is ["--fixture"])
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(90));
            foreach (var mode in Protocols)
            {
                var (bytes, _, _) = await TransferAsync(mode, timeout.Token);
                Console.WriteLine($"{mode} loopback payload={bytes}");
            }
            for (var run = 1; run <= BurstRuns; run++)
            {
                var burst = await TransferBurstAsync(timeout.Token);
                Console.WriteLine($"burst-{run} loopback processes={burst.Length}; payload={burst.Sum(transfer => transfer.Bytes)}");
            }
            return 0;
        }
        if (args is not [var action, var file, ..] || args.Length != (action switch
        {
            "--audit" or "--external-traffic" => 5,
            "--observe" => 4,
            "--candidate" or "--verify-image" or "--policy" or "--reference-load" => 3,
            _ => 2
        })) return 2;

        var seconds = action switch
        {
            "--firewall-workload" => 1200,
            "--traffic" => 330,
            "--observe" or "--reference-load" => Duration(args[2]) + 30,
            _ => 90
        };
        using var clock = new CancellationTokenSource(TimeSpan.FromSeconds(seconds));
        await using var evidence = new StreamWriter(file) { AutoFlush = true };
        try
        {
            using var identity = WindowsIdentity.GetCurrent();
            await evidence.WriteLineAsync($"SID={identity.User?.Value}");
            var code = action switch
            {
                "--denied" => await DeniedAsync(evidence, clock.Token),
                "--health" => await HealthAsync(evidence, clock.Token),
                "--trace-ready" => await TraceReadyAsync(evidence, clock.Token),
                "--traffic" => await TrafficAsync(evidence, clock.Token),
                "--external-traffic" => await ExternalTrafficAsync(evidence, args[2], args[3], args[4], clock.Token),
                "--observe" => await ObserveAsync(evidence, Duration(args[2]), int.Parse(args[3], CultureInfo.InvariantCulture), clock.Token),
                "--policy" => await PolicyAsync(evidence, args[2] == "1", clock.Token),
                "--reference-load" => await ReferenceLoadAsync(evidence, Duration(args[2]), clock.Token),
                "--candidate" => await FirewallCandidateAsync(evidence, int.Parse(args[2], CultureInfo.InvariantCulture), clock.Token),
                "--verify-image" => await VerifyImageAsync(evidence, int.Parse(args[2], CultureInfo.InvariantCulture)),
                "--firewall-workload" => await KeepProcessActiveAsync(evidence, file + ".stop", clock.Token),
                "--audit" => await AuditAsync(evidence, args[2], args[3], args[4], clock.Token),
                _ => 2
            };
            await evidence.WriteLineAsync($"RESULT={code}");
            return code;
        }
        catch (RpcException ex)
        {
            await WriteRpcFailureAsync(evidence, action, ex, clock.IsCancellationRequested);
            await evidence.WriteLineAsync("RESULT=1");
            return 1;
        }
        catch (Exception ex)
        {
            await evidence.WriteLineAsync($"FAIL {ex.GetType().Name}; code=0x{ex.HResult:X8}");
            await evidence.WriteLineAsync("RESULT=1");
            return 1;
        }
    }

    private static Task WriteRpcFailureAsync(TextWriter evidence, string operation, RpcException error, bool budgetExpired)
    {
        var detail = new string(error.Status.Detail.Take(500).Select(character => char.IsControl(character) ? ' ' : character).ToArray());
        var causes = new List<string>();
        for (var cause = error.Status.DebugException ?? error.InnerException; cause is not null && causes.Count < 6; cause = cause.InnerException)
        {
            causes.Add(FormattableString.Invariant($"{cause.GetType().Name}:0x{cause.HResult:X8}"));
        }
        return evidence.WriteLineAsync(FormattableString.Invariant(
            $"FAIL RPC operation={operation}; utc={DateTimeOffset.UtcNow:O}; status={error.StatusCode}; budgetExpired={budgetExpired}; detail={detail}; causes={string.Join(',', causes)}"));
    }

    private static readonly string[] Protocols = ["tcp4", "udp4", "tcp6", "udp6"];

    private static async Task<int> DeniedAsync(TextWriter output, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(5));
        using var pipe = new NamedPipeClientStream(".", PipeAddress.Production, PipeAccessRights.ReadWrite | PipeAccessRights.Synchronize,
            PipeOptions.Asynchronous, TokenImpersonationLevel.Identification, HandleInheritability.None);
        try
        {
            await pipe.ConnectAsync(timeout.Token);
            await output.WriteLineAsync("FAIL Standard account outside the Readers group opened the production pipe.");
            return 1;
        }
        catch (UnauthorizedAccessException)
        {
            await output.WriteLineAsync("PASS Windows denied the non-member at the production pipe ACL.");
            return 0;
        }
    }

    private static async Task<int> HealthAsync(TextWriter output, CancellationToken cancellationToken)
    {
        using var client = new LocalHealthClient(PipeAddress.Production);
        var health = await client.GetAsync(cancellationToken);
        await output.WriteLineAsync($"Production health={health.State}; protocol={health.ProtocolMajor}.{health.ProtocolMinor}");
        return health.State == "ready" ? 0 : 1;
    }

    private static async Task<int> TrafficAsync(TextWriter output, CancellationToken cancellationToken)
    {
        using var client = new LocalHealthClient(PipeAddress.Production);
        var ready = await client.GetTelemetryAsync(cancellationToken, includeEtwDiagnostics: true);
        await output.WriteLineAsync($"Before workload: ETW={ready.AttributionStatus}; adapters={ready.AdapterStatus}; connections={ready.ConnectionStatus}");
        var passed = await WriteTraceAsync(output, "before traffic", ready);
        var proved = new HashSet<(int EventId, int ProcessId, long CreationFileTime, long SendTicks, long Bytes)>();
        TelemetrySnapshot? lastFrame = ready;
        foreach (var mode in Protocols.Concat(Enumerable.Range(1, BurstRuns).Select(run => $"burst-{run}")))
        {
            var burst = mode.StartsWith("burst-", StringComparison.Ordinal);
            var frames = new Dictionary<long, TelemetrySnapshot>();
            using var workload = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            workload.CancelAfter(TimeSpan.FromSeconds(20));
            using var sampler = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            var collection = CollectAsync(client, frames, sampler.Token);
            var samplerFailed = false;
            (long Bytes, int Sender, long CreationFileTime)[] transfers;
            try
            {
                transfers = burst
                    ? await TransferBurstAsync(workload.Token)
                    : [await TransferAsync(mode, workload.Token)];
                await Task.Delay(5000, workload.Token);
            }
            catch (Exception ex) when (ex is IOException or SocketException or System.ComponentModel.Win32Exception)
            {
                await output.WriteLineAsync($"FAIL {mode}; socket/program error={ex.GetType().Name}; code=0x{ex.HResult:X8}");
                passed = false;
                continue;
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                await output.WriteLineAsync($"FAIL {mode}; workload exceeded the 20 second case deadline.");
                passed = false;
                continue;
            }
            finally
            {
                sampler.Cancel();
                try { await collection; }
                catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested) { }
                catch (RpcException ex) when (ex.StatusCode == StatusCode.Cancelled && !cancellationToken.IsCancellationRequested) { }
                catch (RpcException ex) when (!cancellationToken.IsCancellationRequested)
                {
                    samplerFailed = true;
                    await output.WriteLineAsync($"FAIL {mode}; Named Pipe telemetry read={ex.StatusCode}.");
                }
                lastFrame = frames.Values.LastOrDefault() ?? lastFrame;
            }

            var allApplications = frames.Values.SelectMany(frame => frame.Applications).ToArray();
            var observations = allApplications.Where(app => app.Name.Equals(ImageName, StringComparison.OrdinalIgnoreCase)).ToArray();
            var senders = transfers.Select(transfer => transfer.Sender).ToHashSet();
            var delivered = transfers.Sum(transfer => transfer.Bytes);
            var sentByPid = observations.Where(app => senders.Contains(app.ProcessId)).GroupBy(app => app.ProcessId)
                .ToDictionary(group => group.Key, group => group.Sum(app => long.Parse(app.UploadBytes, CultureInfo.InvariantCulture)));
            var sent = sentByPid.Values.Sum();
            var received = observations.Where(app => app.ProcessId == Environment.ProcessId)
                .Sum(app => long.Parse(app.DownloadBytes, CultureInfo.InvariantCulture));
            var status = frames.Values.LastOrDefault();
            var diagnosticsPresent = await WriteTraceAsync(output, mode, status);
            var mismatch = Math.Max(Math.Abs(sent - delivered), Math.Abs(received - delivered)) / (double)delivered;
            var otherNames = allApplications.Count(app => (senders.Contains(app.ProcessId) || app.ProcessId == Environment.ProcessId) &&
                !app.Name.Equals(ImageName, StringComparison.OrdinalIgnoreCase));
            var correct = !samplerFailed && diagnosticsPresent && sent > 0 && received > 0 && mismatch <= 0.1 && otherNames == 0 &&
                senders.All(pid => sentByPid.GetValueOrDefault(pid) > 0) && status is { AttributionStatus: "ready", LostEvents: 0 };
            var unknownSent = allApplications.Where(app => app.ProcessId == 0).Sum(app => long.Parse(app.UploadBytes, CultureInfo.InvariantCulture));
            var unknownReceived = allApplications.Where(app => app.ProcessId == 0).Sum(app => long.Parse(app.DownloadBytes, CultureInfo.InvariantCulture));
            await output.WriteLineAsync(FormattableString.Invariant(
                $"{(correct ? "PASS" : "FAIL")} {mode}; senders={string.Join(',', senders)}; receiver={Environment.ProcessId}; socket bytes={delivered}; ETW sent={sent}; ETW received={received}; maximum difference={mismatch:P2}; ETW state={status?.AttributionStatus}; ETW lost={status?.EtwLostEvents}; queue lost={status?.QueueLostEvents}; frames={frames.Count}; otherNameRows={otherNames}; unknownSent={unknownSent}; unknownReceived={unknownReceived}"));
            if (burst || !correct)
            {
                foreach (var transfer in transfers)
                {
                    var pidBytes = sentByPid.GetValueOrDefault(transfer.Sender);
                    await output.WriteLineAsync($"  pid={transfer.Sender}; socketBytes={transfer.Bytes}; attributedSent={pidBytes}; senderExit=0");
                }
            }
            if (!correct)
            {
                senders.Add(Environment.ProcessId);
                await WriteDecisionsAsync(output, frames.Values.SelectMany(frame => frame.EtwDiagnostics?.Rejections ?? [])
                    .Where(row => senders.Contains(row.ProcessId)).ToArray(), "rejected");
            }
            var recoveries = frames.Values.SelectMany(frame => frame.EtwDiagnostics?.Recoveries ?? [])
                .Where(row => sentByPid.ContainsKey(row.ProcessId)).ToArray();
            await WriteDecisionsAsync(output, recoveries, "recovered");
            if (correct)
            {
                var generations = transfers.ToDictionary(transfer => transfer.Sender, transfer => transfer.CreationFileTime);
                foreach (var row in recoveries.Where(IsVerifiedRecovery))
                {
                    if (generations[row.ProcessId] == row.ProcessCreationFileTime && sentByPid[row.ProcessId] >= row.Bytes)
                        proved.Add((row.EventId, row.ProcessId, row.ProcessCreationFileTime, row.NetworkHeaderUtcTicks, row.Bytes));
                }
            }
            passed &= correct;
        }
        await output.WriteLineAsync("ETW actual network event shapes (aggregated descriptors, no event values).");
        foreach (var row in lastFrame?.EtwDiagnostics?.NetworkSchema ?? [])
            await output.WriteLineAsync($"  {row}");
        foreach (var (id, family) in new[] { (10, "IPv4"), (26, "IPv6") })
        {
            var count = proved.Count(recovery => recovery.EventId == id);
            var exercised = count > 0;
            await output.WriteLineAsync($"Late TCP {family} {(exercised ? "PASS verified fixture recovery" : "BLOCKED no verified after-stop fixture recovery")}; distinct events={count}.");
            passed &= exercised;
        }
        var sufficientEvidence = proved.Count >= RequiredLateTcpRecoveries;
        await output.WriteLineAsync($"Late TCP combined {(sufficientEvidence ? "PASS" : "BLOCKED")}; distinct verified events={proved.Count}; required={RequiredLateTcpRecoveries}.");
        passed &= sufficientEvidence;
        return passed ? 0 : 1;
    }

    private static bool IsVerifiedRecovery(EtwAttributionRejectionSnapshot row) =>
        row is
        {
            EventId: 10 or 26, Upload: true, Bytes: > 0, Reason: "recovered-after-stop",
            Witness: "endpoint-tuple" or "connection-id", HasProcessCreationFileTime: true, ProcessCreationFileTime: > 0,
            HasProcessStartHeaderUtcTicks: true, HasProcessStopHeaderUtcTicks: true,
            HasTcpOpenHeaderUtcTicks: true, HasTcpCloseHeaderUtcTicks: true
        } &&
        row.ProcessStartHeaderUtcTicks <= row.TcpOpenHeaderUtcTicks && row.TcpOpenHeaderUtcTicks <= row.ProcessStopHeaderUtcTicks &&
        row.ProcessStopHeaderUtcTicks < row.NetworkHeaderUtcTicks && row.NetworkHeaderUtcTicks < row.TcpCloseHeaderUtcTicks;

    private static async Task<int> TraceReadyAsync(TextWriter output, CancellationToken token)
    {
        using var client = new LocalHealthClient(PipeAddress.Production);
        var snapshot = await client.GetTelemetryAsync(token, includeEtwDiagnostics: true);
        for (var attempt = 0; snapshot.EtwDiagnostics is not { Subscribed: true } && attempt < 20; attempt++)
        {
            await Task.Delay(250, token);
            snapshot = await client.GetTelemetryAsync(token, includeEtwDiagnostics: true);
        }
        return await WriteTraceAsync(output, "subscription before fixture launch", snapshot) ? 0 : 1;
    }

    private static async Task<bool> WriteTraceAsync(TextWriter output, string stage, TelemetrySnapshot? snapshot)
    {
        if (snapshot?.EtwDiagnostics is not { Counters.Length: > 0 and <= 2048 } diagnostics)
        {
            await output.WriteLineAsync($"ETW diagnostics FAIL {stage}; no collector counters returned over the production pipe.");
            return false;
        }
        await output.WriteLineAsync($"ETW diagnostics {stage}; capture={snapshot.AttributionStatus}; subscribed={diagnostics.Subscribed}; etwLost={snapshot.EtwLostEvents}; queueLost={snapshot.QueueLostEvents}; failure={diagnostics.Failure}");
        await output.WriteLineAsync($"  counters: {diagnostics.Counters}");
        return diagnostics.Subscribed;
    }

    private static async Task WriteDecisionsAsync(TextWriter output, IReadOnlyList<EtwAttributionRejectionSnapshot> rows, string decision)
    {
        await output.WriteLineAsync($"ETW fixture {decision} samples={rows.Count}; header source=TraceEvent UTC; unit=100ns; header epoch=0001-01-01; generation source=Windows creation FILETIME (epoch=1601-01-01)");
        foreach (var row in rows)
        {
            long? start = row.HasProcessStartHeaderUtcTicks ? row.ProcessStartHeaderUtcTicks : null;
            long? stop = row.HasProcessStopHeaderUtcTicks ? row.ProcessStopHeaderUtcTicks : null;
            long? generation = row.HasProcessCreationFileTime ? row.ProcessCreationFileTime : null;
            var candidateStart = start ?? (generation is { } created ? DateTime.FromFileTimeUtc(created).Ticks : (long?)null);
            var startSource = start.HasValue ? "ETW-header" : generation.HasValue ? "creation-FILETIME" : "none";
            long? tcpOpen = row.HasTcpOpenHeaderUtcTicks ? row.TcpOpenHeaderUtcTicks : null;
            long? tcpClose = row.HasTcpCloseHeaderUtcTicks ? row.TcpCloseHeaderUtcTicks : null;
            await output.WriteLineAsync(FormattableString.Invariant(
                $"  {decision} pid={row.ProcessId}; event={row.EventId}; upload={row.Upload}; bytes={row.Bytes}; reason={row.Reason}; witness={row.Witness}; networkHeaderTicks={row.NetworkHeaderUtcTicks}; candidateStartTicks={candidateStart}; candidateStartSource={startSource}; processStopHeaderTicks={stop}; networkMinusStartTicks={row.NetworkHeaderUtcTicks - candidateStart}; networkMinusStopTicks={row.NetworkHeaderUtcTicks - stop}; generationFileTime={generation}; tcpOpenHeaderTicks={tcpOpen}; tcpCloseHeaderTicks={tcpClose}"));
        }
    }

    private static async Task CollectAsync(LocalHealthClient client, Dictionary<long, TelemetrySnapshot> frames, CancellationToken token)
    {
        using var clock = new PeriodicTimer(TimeSpan.FromMilliseconds(100));
        do
        {
            var frame = await client.GetTelemetryAsync(token, includeEtwDiagnostics: true);
            if (frame.ObservedUtcMs > 0) frames.TryAdd(frame.ObservedUtcMs, frame);
        } while (await clock.WaitForNextTickAsync(token));
    }

    private static Task<(long Bytes, int Sender, long CreationFileTime)[]> TransferBurstAsync(CancellationToken token) =>
        Task.WhenAll(Enumerable.Range(0, 12).Select(index => TransferAsync(Protocols[index % Protocols.Length], token)));

    private static async Task<(long Bytes, int Sender, long CreationFileTime)> TransferAsync(string protocol, CancellationToken cancellationToken)
    {
        var address = Address(protocol);
        var tcp = protocol.StartsWith("tcp", StringComparison.Ordinal);
        using var target = new Socket(address.AddressFamily, tcp ? SocketType.Stream : SocketType.Dgram,
            tcp ? ProtocolType.Tcp : ProtocolType.Udp);
        target.Bind(new IPEndPoint(address, 0));
        if (tcp) target.Listen(1);
        var port = ((IPEndPoint)target.LocalEndPoint!).Port;
        var executable = Environment.ProcessPath ?? throw new InvalidOperationException("Published probe executable is required.");
        using var sender = Process.Start(new ProcessStartInfo(executable, ["--send", protocol, port.ToString(CultureInfo.InvariantCulture)])
        { UseShellExecute = false, CreateNoWindow = true }) ?? throw new InvalidOperationException("Sender process did not start.");
        try
        {
            var creationFileTime = sender.StartTime.ToUniversalTime().ToFileTimeUtc();
            long total = 0;
            if (tcp)
            {
                using var channel = await target.AcceptAsync(cancellationToken);
                var buffer = new byte[4096];
                int read;
                while ((read = await channel.ReceiveAsync(buffer, cancellationToken)) > 0) total += read;
            }
            else
            {
                var buffer = new byte[DatagramBytes];
                while (total < DatagramBytes * Datagrams)
                {
                    var datagram = await target.ReceiveFromAsync(buffer, new IPEndPoint(address, 0), cancellationToken);
                    total += datagram.ReceivedBytes;
                }
            }
            await sender.WaitForExitAsync(cancellationToken);
            var expected = tcp ? TcpBytes : DatagramBytes * Datagrams;
            if (sender.ExitCode != 0 || total != expected) throw new IOException($"Unexpected socket payload for {protocol}.");
            return (total, sender.Id, creationFileTime);
        }
        finally
        {
            if (!sender.HasExited) sender.Kill();
        }
    }

    private static async Task<int> FirewallCandidateAsync(TextWriter output, int pid, CancellationToken token)
    {
        using var client = new LocalHealthClient(PipeAddress.Production);
        var firewall = client.FirewallCommands;
        for (var attempt = 0; attempt < 12; attempt++)
        {
            var snapshot = await firewall.GetAsync(new FirewallRequest(), cancellationToken: token);
            if (!snapshot.CanModify)
            {
                await output.WriteLineAsync($"Firewall cannot modify local rules; status={snapshot.Status}.");
                return 1;
            }

            var image = FirewallPolicy.ReadRunningImage(pid, out var result);
            var server = snapshot.CandidateDiagnostics.SingleOrDefault(item => item.StartsWith($"{pid}=", StringComparison.Ordinal)) ?? "not-observed";
            FirewallCandidates.Resolve(snapshot, FirewallPolicy.ReadRunningImage);
            var app = snapshot.Applications.SingleOrDefault(item => item.ProcessId == pid && item.Name == "WvVmTraffic");
            await output.WriteLineAsync($"Fixture candidate: backend={server}; caller-image={result}; resolved={app is not null}");
            if (app is not null)
            {
                var ticket = await firewall.PrepareAsync(new FirewallPrepare
                {
                    ProcessId = app.ProcessId,
                    CreatedFileTime = app.CreatedFileTime,
                    CallerImage = image?.Path ?? "",
                    Enable = true
                }, cancellationToken: token);
                var cancelled = await firewall.CancelAsync(new FirewallId { Id = ticket.Id }, cancellationToken: token);
                await output.WriteLineAsync($"Observed firewall executable matched PID; pre-approval cancellation={cancelled.Outcome}.");
                return cancelled.Outcome == "cancelled" ? 0 : 1;
            }
            await Task.Delay(500, token);
        }
        var frame = await client.GetTelemetryAsync(token);
        await output.WriteLineAsync($"Fixture missing from eligible firewall targets; IP Helper observed PID={frame.Connections.Any(row => row.ProcessId == pid)}; ETW={frame.AttributionStatus}.");
        return 1;
    }

    private static async Task<int> VerifyImageAsync(TextWriter output, int pid)
    {
        var image = FirewallPolicy.ReadRunningImage(pid, out var result);
        var matched = image is { } found &&
            Path.GetFileNameWithoutExtension(found.Path) == "WvVmTraffic";
        await output.WriteLineAsync($"Elevated cross-account PID image={result}; fixture-name-matched={matched}");
        return matched ? 0 : 1;
    }

    private static async Task SendAsync(string protocol, int port, CancellationToken token)
    {
        await Task.Delay(500, token);
        var endpoint = new IPEndPoint(Address(protocol), port);
        if (protocol.StartsWith("tcp", StringComparison.Ordinal))
        {
            using var client = new TcpClient(endpoint.AddressFamily);
            await client.ConnectAsync(endpoint, token);
            await client.GetStream().WriteAsync(new byte[TcpBytes], token);
            client.Client.Shutdown(SocketShutdown.Send);
            return;
        }
        using var udp = new UdpClient(endpoint.AddressFamily);
        var payload = new byte[DatagramBytes];
        for (var index = 0; index < Datagrams; index++)
        {
            await udp.SendAsync(payload, endpoint, token);
            await Task.Delay(8, token);
        }
    }

    private static IPAddress Address(string protocol) => protocol.EndsWith('6') ? IPAddress.IPv6Loopback : IPAddress.Loopback;

    private static async Task<int> KeepProcessActiveAsync(TextWriter output, string stopFile, CancellationToken token)
    {
        using var socket = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
        // The coordinator owns the process lifetime. The persistent bound socket is a real
        // IP Helper owner and remains present through rule approval without creating TIME_WAIT rows.
        await output.WriteLineAsync($"Workload process PID={Environment.ProcessId}; stable UDP loopback binding.");
        while (!File.Exists(stopFile))
            await Task.Delay(250, token);
        return 0;
    }

    private static async Task<int> AuditAsync(TextWriter output, string fixturePath, string requesterSid, string adminSid,
        CancellationToken token)
    {
        var data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "WireVanta", "Data", "wirevanta.sqlite");
        await using var db = new SqliteConnection(new SqliteConnectionStringBuilder
        { DataSource = data, Mode = SqliteOpenMode.ReadOnly, Pooling = false }.ToString());
        await db.OpenAsync(token);
        await using var query = db.CreateCommand();
        query.CommandText = """
            SELECT Target, RequesterSid, ApproverSid, RequestedEnabled, Outcome
            FROM FirewallAudits ORDER BY CreatedUtcMs
            """;
        await using var rows = await query.ExecuteReaderAsync(token);
        var fixtureId = new Guid(SHA256.HashData(Encoding.UTF8.GetBytes(fixturePath.ToUpperInvariant())).AsSpan(0, 16));
        var outcomes = new List<bool>();
        while (await rows.ReadAsync(token))
        {
            if (Guid.TryParse(rows.GetString(0), out var rule) && rule == fixtureId && rows.GetString(1) == requesterSid &&
                rows.GetString(2) == adminSid && rows.GetString(4) == "verified")
            {
                outcomes.Add(rows.GetBoolean(3));
            }
        }
        var paired = requesterSid != adminSid && outcomes is [true, .., false];
        await output.WriteLineAsync($"{(paired ? "PASS" : "FAIL")} Firewall independent readback for the fixture and exact requester/administrator SIDs; verified records={outcomes.Count}");
        return paired ? 0 : 1;
    }
}
