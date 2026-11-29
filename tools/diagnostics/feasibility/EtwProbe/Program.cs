using System.Collections.Concurrent;
using System.ComponentModel;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Security.Principal;
using Microsoft.Diagnostics.Tracing.Parsers;
using Microsoft.Diagnostics.Tracing.Session;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.WindowsServices;
using Microsoft.Extensions.Logging;

namespace WireVanta.Feasibility;

internal static class Program
{
    private const int DatagramSize = 512;
    private const int DatagramCount = 32;
    private const int TcpBytes = 64 * 1024;
    private const string TracePrefix = "WireVanta.Feasibility.ETW.";

    private static async Task<int> Main(string[] args)
    {
        if (args is ["--workload", var protocol, var portText, var sizeText] &&
            int.TryParse(portText, out var port) && int.TryParse(sizeText, out var size))
        {
            await RunWorkloadAsync(protocol, port, size);
            return 0;
        }

        if (args.SequenceEqual(["--fixture"]))
        {
            var fixture = new Observation();
            fixture.WorkloadPids.TryAdd(11, 0);
            fixture.Add(11, "tcp", 4096);
            fixture.Add(12, "tcp", 4096);
            fixture.Starts.TryAdd(11, DateTime.UnixEpoch);
            if (fixture.Bytes.GetValueOrDefault((11, "tcp")) != 4096 ||
                fixture.Bytes.ContainsKey((12, "tcp")) || fixture.Starts.ContainsKey(12) ||
                IsComplete(1, 1) || IsComplete(0, 0) || !IsComplete(0, 1))
            {
                return 1;
            }

            Console.WriteLine("Synthetic process attribution/unknown and loss-state fixture verified.");
            return 0;
        }

        if (args.SequenceEqual(["--workload-only"]))
        {
            using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            var runs = await RunTransfersAsync(new ConcurrentDictionary<int, byte>(), deadline.Token);
            Console.WriteLine($"Synthetic loopback transfer references verified: {runs.Count} runs, " +
                $"TCP={runs.Where(run => run.Protocol == "tcp").Sum(run => run.Bytes)} bytes, " +
                $"UDP={runs.Where(run => run.Protocol == "udp").Sum(run => run.Bytes)} bytes.");
            return 0;
        }

        if (args is ["--service", var outputPath, var traceName] && WindowsServiceHelpers.IsWindowsService())
        {
            using var identity = WindowsIdentity.GetCurrent();
            if (identity.User?.IsWellKnown(WellKnownSidType.LocalServiceSid) != true)
            {
                throw new InvalidOperationException("Expected the approved VM's LocalService identity.");
            }

            if (!traceName.StartsWith(TracePrefix, StringComparison.Ordinal) ||
                !Guid.TryParseExact(traceName[TracePrefix.Length..], "N", out _))
            {
                throw new ArgumentException("Expected a unique WireVanta feasibility trace name.");
            }

            var builder = Host.CreateApplicationBuilder();
            builder.Services.AddWindowsService(options => options.ServiceName = "WireVantaFeasibilityEtw");
            builder.Logging.ClearProviders();
            builder.Services.AddHostedService(provider =>
                new ProbeWorker(provider.GetRequiredService<IHostApplicationLifetime>(), outputPath, traceName));
            await builder.Build().RunAsync();
            return Environment.ExitCode;
        }

        if (args.Length != 0)
        {
            Console.Error.WriteLine("Run the console probe with no arguments, --fixture, or --workload-only.");
            return 1;
        }

        return await RunProbeAsync(Console.Out, CancellationToken.None);
    }

    private static async Task<int> RunProbeAsync(TextWriter output, CancellationToken cancellationToken, string? traceName = null)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(TimeSpan.FromSeconds(45));
        var token = deadline.Token;
        var name = traceName ?? $"{TracePrefix}{Guid.NewGuid():N}";
        var result = new Observation();
        var sessionStarted = false;
        var allMatched = true;
        var eventsLost = 0;
        try
        {
            using (var session = new TraceEventSession(name) { StopOnDispose = true })
            {
                await output.WriteLineAsync($"Trace session: {name}");
                session.EnableKernelProvider(KernelTraceEventParser.Keywords.Process | KernelTraceEventParser.Keywords.NetworkTCPIP);
                sessionStarted = true;
                using var source = session.Source;
                source.Kernel.TcpIpSend += data => result.Add(data.ProcessID, "tcp", data.size);
                source.Kernel.UdpIpSend += data => result.Add(data.ProcessID, "udp", data.size);
                source.Kernel.ProcessStart += data =>
                {
                    if (IsWorkload(data.ImageFileName))
                    {
                        result.Starts.TryAdd(data.ProcessID, data.TimeStamp);
                    }
                };
                source.Kernel.ProcessStop += data =>
                {
                    if (IsWorkload(data.ImageFileName))
                    {
                        result.Stops.TryAdd(data.ProcessID, data.TimeStamp);
                    }
                };

                var processing = Task.Run(() => source.Process(), CancellationToken.None);
                IReadOnlyList<Transfer> runs;
                try
                {
                    // Small transfers expose per-packet overhead hidden by the 10% workload threshold.
                    var tcpBasis = await TransferTcpAsync(0, result.WorkloadPids, token, bytes: 1);
                    var udpBasis = await TransferUdpAsync(0, result.WorkloadPids, token, datagramSize: 1);
                    runs = [tcpBasis, udpBasis, .. await RunTransfersAsync(result.WorkloadPids, token)];
                    session.Flush();
                    await Task.WhenAny(processing, Task.Delay(TimeSpan.FromSeconds(2), token));
                    token.ThrowIfCancellationRequested();
                }
                finally
                {
                    session.Stop();
                    await processing.WaitAsync(TimeSpan.FromSeconds(8));
                }

                eventsLost = source.EventsLost;
                foreach (var run in runs)
                {
                    var observed = result.Bytes.GetValueOrDefault((run.Pid, run.Protocol));
                    var hasStart = result.Starts.TryGetValue(run.Pid, out var start);
                    var hasStop = result.Stops.TryGetValue(run.Pid, out var stop);
                    var matchingLifecycle = hasStart && hasStop && stop >= start &&
                        Math.Abs((start.ToUniversalTime() - run.ProcessStartUtc).TotalSeconds) <= 2;
                    var relativeError = MeasureRelativeError(run.Bytes, observed);
                    var withinTolerance = run.Repetition == 0 ? observed == run.Bytes : relativeError <= 0.10;
                    allMatched &= matchingLifecycle && withinTolerance;
                    await output.WriteLineAsync(
                        $"{run.Protocol} #{run.Repetition} PID {run.Pid}: socket bytes={run.Bytes}, ETW send bytes={observed}, " +
                        $"difference={relativeError:P1}, lifecycle={matchingLifecycle}, " +
                        $"{(run.Repetition == 0 ? "byte basis" : "tolerance")}={(withinTolerance ? "PASS" : "FAIL")}");
                }
            }

            var cleanedUp = !TraceEventSession.GetActiveSessionNames().Contains(name, StringComparer.Ordinal);
            await output.WriteLineAsync($"ETW EventsLost={eventsLost}; owned session removed={cleanedUp}.");
            await output.WriteLineAsync("Run #0 checks whether ETW send sizes match socket bytes in the small-transfer basis tests. No header adjustment is applied.");
            return IsComplete(eventsLost, allMatched && cleanedUp ? 1 : 0) ? 0 : 1;
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException ||
            ex is Win32Exception { NativeErrorCode: 5 } ||
            ex.HResult == unchecked((int)0x80070005))
        {
            await output.WriteLineAsync($"ETW access denied (0x{ex.HResult:X8}): {ex.Message}");
            return 2;
        }
        finally
        {
            await output.WriteLineAsync($"ETW kernel session started={sessionStarted}.");
        }
    }

    private static bool IsComplete(int eventsLost, int validatedRuns) => eventsLost == 0 && validatedRuns > 0;

    private static bool IsWorkload(string path) =>
        "EtwProbe".Equals(Path.GetFileNameWithoutExtension(path), StringComparison.OrdinalIgnoreCase);

    private static double MeasureRelativeError(long expected, long observed) => Math.Abs(expected - observed) / (double)expected;

    private static async Task<IReadOnlyList<Transfer>> RunTransfersAsync(
        ConcurrentDictionary<int, byte> workloadPids, CancellationToken token)
    {
        var runs = new List<Transfer>(6);
        for (var repetition = 1; repetition <= 3; repetition++)
        {
            runs.Add(await TransferTcpAsync(repetition, workloadPids, token));
            runs.Add(await TransferUdpAsync(repetition, workloadPids, token));
        }

        return runs;
    }

    private static async Task<Transfer> TransferTcpAsync(
        int repetition, ConcurrentDictionary<int, byte> workloadPids, CancellationToken token, int bytes = TcpBytes)
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        using var child = StartWorkload("tcp", ((IPEndPoint)listener.LocalEndpoint).Port, bytes, workloadPids);
        var processStartUtc = child.StartTime.ToUniversalTime();
        using var connection = await listener.AcceptTcpClientAsync(token);
        await using var stream = connection.GetStream();
        var buffer = new byte[4096];
        var received = 0;
        int length;
        while ((length = await stream.ReadAsync(buffer, token)) != 0)
        {
            received += length;
        }

        await child.WaitForExitAsync(token);
        if (child.ExitCode != 0 || received != bytes)
        {
            throw new InvalidOperationException("Unexpected synthetic TCP transfer.");
        }

        return new Transfer(repetition, child.Id, processStartUtc, "tcp", received);
    }

    private static async Task<Transfer> TransferUdpAsync(
        int repetition, ConcurrentDictionary<int, byte> workloadPids, CancellationToken token, int datagramSize = DatagramSize)
    {
        using var receiver = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
        using var child = StartWorkload("udp", ((IPEndPoint)receiver.Client.LocalEndPoint!).Port, datagramSize, workloadPids);
        var processStartUtc = child.StartTime.ToUniversalTime();
        var received = 0;
        for (var packet = 0; packet < DatagramCount; packet++)
        {
            var datagram = await receiver.ReceiveAsync(token);
            received += datagram.Buffer.Length;
            await receiver.SendAsync(new byte[] { 1 }, datagram.RemoteEndPoint, token);
        }

        await child.WaitForExitAsync(token);
        if (child.ExitCode != 0 || received != datagramSize * DatagramCount)
        {
            throw new InvalidOperationException("Unexpected synthetic UDP transfer.");
        }

        return new Transfer(repetition, child.Id, processStartUtc, "udp", received);
    }

    private static Process StartWorkload(string protocol, int port, int size, ConcurrentDictionary<int, byte> workloadPids)
    {
        var start = new ProcessStartInfo
        {
            FileName = Environment.ProcessPath ?? throw new InvalidOperationException("Use the built apphost executable."),
            UseShellExecute = false,
            RedirectStandardInput = true,
            CreateNoWindow = true,
            ArgumentList = { "--workload", protocol, FormattableString.Invariant($"{port}"), FormattableString.Invariant($"{size}") }
        };
        var child = Process.Start(start) ?? throw new InvalidOperationException("Could not start the synthetic workload.");
        if (!workloadPids.TryAdd(child.Id, 0))
        {
            child.Dispose();
            throw new InvalidOperationException("A workload PID was reused during this short probe. Repeat the run.");
        }
        child.StandardInput.Close();
        return child;
    }

    private static async Task RunWorkloadAsync(string protocol, int port, int size)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(8));
        var token = timeout.Token;
        _ = await Console.In.ReadToEndAsync(token);
        if (protocol == "tcp" && size is 1 or TcpBytes)
        {
            using var client = new TcpClient(AddressFamily.InterNetwork);
            await client.ConnectAsync(IPAddress.Loopback, port, token);
            await client.GetStream().WriteAsync(new byte[size], token);
            client.Client.Shutdown(SocketShutdown.Send);
        }
        else if (protocol == "udp" && size is 1 or DatagramSize)
        {
            using var client = new UdpClient(AddressFamily.InterNetwork);
            client.Connect(IPAddress.Loopback, port);
            var packet = new byte[size];
            for (var index = 0; index < DatagramCount; index++)
            {
                await client.SendAsync(packet, token);
                await client.ReceiveAsync(token);
            }
        }
        else
        {
            throw new ArgumentException("Invalid synthetic workload protocol or size.", nameof(protocol));
        }
    }

    private sealed record Transfer(int Repetition, int Pid, DateTime ProcessStartUtc, string Protocol, int Bytes);

    private sealed class Observation
    {
        public ConcurrentDictionary<int, byte> WorkloadPids { get; } = new();
        public ConcurrentDictionary<(int Pid, string Protocol), long> Bytes { get; } = new();
        public ConcurrentDictionary<int, DateTime> Starts { get; } = new();
        public ConcurrentDictionary<int, DateTime> Stops { get; } = new();

        public void Add(int pid, string protocol, int bytes)
        {
            if (WorkloadPids.ContainsKey(pid))
            {
                Bytes.AddOrUpdate((pid, protocol), bytes, (_, existing) => existing + bytes);
            }
        }
    }

    private sealed class ProbeWorker(IHostApplicationLifetime lifetime, string outputPath, string traceName) : BackgroundService
    {
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            try
            {
                await using var writer = new StreamWriter(outputPath) { AutoFlush = true };
                using var identity = WindowsIdentity.GetCurrent();
                await writer.WriteLineAsync($"Service SID: {identity.User?.Value}");
                try
                {
                    Environment.ExitCode = await RunProbeAsync(writer, stoppingToken, traceName);
                }
                catch (Exception ex)
                {
                    Environment.ExitCode = 1;
                    await writer.WriteLineAsync($"{ex.GetType().Name}: {ex.Message}");
                }

                await writer.WriteLineAsync($"ETW_RESULT={Environment.ExitCode}");
            }
            finally
            {
                lifetime.StopApplication();
            }
        }
    }
}
