using System.Buffers.Binary;
using System.Diagnostics;
using System.Diagnostics.Tracing;
using System.Net;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using System.Security.Principal;
using System.Text.Json;
using Microsoft.Diagnostics.Tracing;
using Microsoft.Diagnostics.Tracing.Session;
using Microsoft.Win32;
using WireVanta.Abstractions;
using WireVanta.Persistence;
using WireVanta.Platform.Windows;

namespace WireVanta.QueueLab;

internal static class Program
{
    private static readonly Guid NetworkProvider = new("7dd42a49-5329-4832-8dfd-43d979153a88");
    private static readonly Guid Peer = new("140ec208-7ac1-4239-9a20-bf35b532c5a5");
    private const int Packets = 16_000;
    private const int PacketBytes = 64;

    private static async Task<int> Main()
    {
        using var bios = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\BIOS");
        using var identity = WindowsIdentity.GetCurrent();
        // The launcher checks the VirtualBox guest UUID before running this executable.
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000) ||
            !string.Equals(bios?.GetValue("SystemProductName") as string, "VirtualBox", StringComparison.OrdinalIgnoreCase) ||
            !new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator) ||
            !Guid.TryParse(Environment.GetEnvironmentVariable("WIREVANTA_QUEUE_LAB_PEER"), out var id) || id != Peer)
            return 2;

        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(100));
        foreach (var mode in new[] { "A", "B", "C" })
        {
            foreach (var diagnostics in new[] { false, true })
            {
                var result = await RunAsync(mode, diagnostics, timeout.Token);
                Console.WriteLine(JsonSerializer.Serialize(result));
                if (result.Delivered == 0 || result.Accepted + result.Rejected != result.Delivered ||
                    result.Processed != result.Accepted || result.EtwLost != 0 ||
                    (mode == "C" && result.DelayTicks == 0))
                    return 3;
            }
        }
        return 0;
    }

    private static async Task<Result> RunAsync(string mode, bool diagnostics, CancellationToken token)
    {
        using var process = Process.GetCurrentProcess();
        var created = process.StartTime.ToUniversalTime();
        var pid = process.Id;
        var queue = new ApplicationAttribution(owner => owner == pid ? new(created, "fixture") : null);
        var origin = Stopwatch.GetTimestamp();
        var bins = diagnostics ? new Bin[12_000] : [];
        ref Bin Current(long ticks) => ref bins[Math.Clamp((int)Stopwatch.GetElapsedTime(origin, ticks).TotalMilliseconds, 0, bins.Length - 1)];
        using var runtime = diagnostics ? new GcEvents((ticks, suspend) =>
        {
            if (suspend) Interlocked.Increment(ref Current(ticks).GcSuspend);
            else Interlocked.Increment(ref Current(ticks).GcRestart);
        }) : null;
        using var session = new TraceEventSession("WireVanta.QueueLab." + Guid.NewGuid().ToString("N"),
            TraceEventSessionOptions.Create | TraceEventSessionOptions.NoRestartOnCreate)
        { BufferSizeMB = 8 };
        var trace = session.Source;
        var payload = new byte[8];
        long delivered = 0, delay = 0, lastFinish = 0;
        var readyForFixture = 0;
        var pauseRequested = 0;
        trace.AllEvents += data =>
        {
            if (Volatile.Read(ref readyForFixture) == 0 || data.ProviderGuid != NetworkProvider ||
                (int)data.ID != 42 || data.Version != 0 || (int)data.Opcode != 42 || data.EventDataLength < 8) return;
            data.EventData(payload, 0, 0, payload.Length);
            if (BinaryPrimitives.ReadInt32LittleEndian(payload) != pid) return;
            var bytes = BinaryPrimitives.ReadUInt32LittleEndian(payload.AsSpan(4));
            if (bytes == 0) return;
            var begin = diagnostics ? Stopwatch.GetTimestamp() : 0L;
            var lost = diagnostics ? queue.QueueLost : 0;
            queue.Measure(pid, data.TimeStamp.ToUniversalTime(), bytes, upload: true, eventId: 42);
            Interlocked.Increment(ref delivered);
            if (mode == "C" && delivered == 2_000) Volatile.Write(ref pauseRequested, 1);
            if (diagnostics)
            {
                ref var bin = ref Current(begin);
                bin.Callbacks++;
                bin.CallbackTicks = Math.Max(bin.CallbackTicks, Stopwatch.GetTimestamp() - begin);
                var rejected = queue.QueueLost != lost;
                if (rejected)
                {
                    bin.Rejected++;
                    if (bin.FirstReject == 0) bin.FirstReject = begin - origin;
                }
                else bin.Accepted++;
                bin.Peak = Math.Max(bin.Peak, Volatile.Read(ref QueueDepth(queue)));
            }
        };
        session.EnableProvider(NetworkProvider, TraceEventLevel.Informational, 0x30);
        var traceTask = Task.Factory.StartNew(() => trace.Process(), CancellationToken.None,
            TaskCreationOptions.LongRunning, TaskScheduler.Default);
        using var finished = new CancellationTokenSource();
        var consume = Task.Run(async () =>
        {
            long processedTotal = 0;
            while (!finished.IsCancellationRequested || queue.HasQueuedEvents)
            {
                var begin = diagnostics ? Stopwatch.GetTimestamp() : 0L;
                if (Interlocked.Exchange(ref pauseRequested, 0) != 0)
                {
                    var start = Stopwatch.GetTimestamp();
                    Thread.Sleep(10);
                    delay = Stopwatch.GetTimestamp() - start;
                }
                var before = Processed(queue);
                if (queue.HasQueuedEvents) queue.Drain("ready", 0, continuous: true, includeLegacyTotals: false);
                var count = Processed(queue) - before;
                processedTotal += count;
                if (diagnostics && count != 0)
                {
                    var end = Stopwatch.GetTimestamp();
                    ref var bin = ref Current(begin);
                    bin.Turns++;
                    bin.Processed += count;
                    bin.TurnTicks = Math.Max(bin.TurnTicks, end - begin);
                    if (lastFinish != 0) bin.TurnGapTicks = Math.Max(bin.TurnGapTicks, begin - lastFinish);
                    lastFinish = end;
                }
                if (!queue.HasQueuedEvents) await Task.Delay(1, token);
            }
            return processedTotal;
        }, token);

        using var receiver = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
        using var sender = new UdpClient(AddressFamily.InterNetwork);
        sender.Connect((IPEndPoint)receiver.Client.LocalEndPoint!);
        using var receiveStop = CancellationTokenSource.CreateLinkedTokenSource(token);
        var received = 0;
        var receive = Task.Run(async () =>
        {
            try { while (true) { await receiver.ReceiveAsync(receiveStop.Token); received++; } }
            catch (OperationCanceledException) when (receiveStop.IsCancellationRequested) { }
        }, token);
        var sqliteRoot = Path.Combine(Path.GetTempPath(), "WireVanta.QueueLab." + Guid.NewGuid().ToString("N"));
        var initialCpu = process.TotalProcessorTime;
        var pendingPeak = ThreadPool.PendingWorkItemCount;
        var workersPeak = ThreadPool.ThreadCount;
        long sqliteTicks = 0, threadPoolWait = 0;
        try
        {
            using var store = new SqliteStore(sqliteRoot);
            await store.InitializeAsync(token);
            await Task.Delay(300, token);
            Volatile.Write(ref readyForFixture, 1);
            var bytes = new byte[PacketBytes];
            var sent = Stopwatch.GetTimestamp();
            for (var index = 0; index < Packets; index++)
            {
                token.ThrowIfCancellationRequested();
                sender.Send(bytes);
                if (mode != "B" && (index + 1) % 128 == 0)
                    await Task.Delay(2, token);
                if ((index + 1) % 4_000 != 0) continue;
                var enqueued = Stopwatch.GetTimestamp();
                await Task.Run(() =>
                {
                    var begin = Stopwatch.GetTimestamp();
                    threadPoolWait = Math.Max(threadPoolWait, begin - enqueued);
                    if (diagnostics) Current(begin).PoolWaitTicks = Math.Max(Current(begin).PoolWaitTicks, begin - enqueued);
                }, token);
                pendingPeak = Math.Max(pendingPeak, ThreadPool.PendingWorkItemCount);
                workersPeak = Math.Max(workersPeak, ThreadPool.ThreadCount);
                var batchStart = Stopwatch.GetTimestamp();
                await store.AddUsageAsync([(0, new UsageDelta("adapter", "lab", "lab", 64, 64))], token);
                var batchEnd = Stopwatch.GetTimestamp();
                sqliteTicks = Math.Max(sqliteTicks, batchEnd - batchStart);
                if (diagnostics) Current(batchStart).SqliteTicks = Math.Max(Current(batchStart).SqliteTicks, batchEnd - batchStart);
            }
            var sendTicks = Stopwatch.GetTimestamp() - sent;
            await Task.Delay(2_500, token);
            Volatile.Write(ref readyForFixture, 0);
            session.Stop();
            await traceTask.WaitAsync(token);
            receiveStop.Cancel();
            await receive.WaitAsync(token);
            finished.Cancel();
            var count = await consume.WaitAsync(token);
            process.Refresh();
            runtime?.Dispose();
            if (diagnostics && Stopwatch.GetElapsedTime(origin).TotalMilliseconds >= bins.Length)
                throw new InvalidOperationException("The diagnostic time window was exhausted.");
            var active = diagnostics ? bins.Select((bin, ms) => new { ms, bin })
                .Where(row => row.bin.Callbacks != 0 || row.bin.Turns != 0 || row.bin.GcSuspend != 0 || row.bin.GcRestart != 0 ||
                    row.bin.SqliteTicks != 0 || row.bin.PoolWaitTicks != 0)
                .Select(row => new Sample(row.ms, row.bin)).ToArray() : [];
            return new(mode, diagnostics, Packets, received, delivered, Accepted(queue), count,
                queue.QueueLost, trace.EventsLost, QueuePeak(queue), delay, sendTicks, Stopwatch.Frequency, pendingPeak,
                workersPeak, threadPoolWait, sqliteTicks, (process.TotalProcessorTime - initialCpu).TotalMilliseconds,
                process.PeakWorkingSet64, active);
        }
        finally
        {
            Volatile.Write(ref readyForFixture, 0);
            finished.Cancel();
            receiveStop.Cancel();
            if (Directory.Exists(sqliteRoot)) Directory.Delete(sqliteRoot, recursive: true);
        }
    }

    [UnsafeAccessor(UnsafeAccessorKind.Field, Name = "queued")]
    private static extern ref int QueueDepth(ApplicationAttribution queue);
    [UnsafeAccessor(UnsafeAccessorKind.Field, Name = "highWater")]
    private static extern ref int QueuePeak(ApplicationAttribution queue);
    [UnsafeAccessor(UnsafeAccessorKind.Field, Name = "processed")]
    private static extern ref long Processed(ApplicationAttribution queue);
    [UnsafeAccessor(UnsafeAccessorKind.Field, Name = "accepted")]
    private static extern ref long Accepted(ApplicationAttribution queue);

    private sealed class GcEvents(Action<long, bool> observe) : EventListener
    {
        protected override void OnEventSourceCreated(EventSource source)
        {
            if (source.Name == "Microsoft-Windows-DotNETRuntime") EnableEvents(source, EventLevel.Informational, (EventKeywords)1);
        }

        protected override void OnEventWritten(EventWrittenEventArgs data)
        {
            if (data.EventId is 3 or 9) observe(Stopwatch.GetTimestamp(), data.EventId == 9);
        }
    }

    private record struct Bin
    {
        public int Callbacks { get; set; }
        public int Accepted { get; set; }
        public int Rejected { get; set; }
        public int Peak { get; set; }
        public int Turns { get; set; }
        public long Processed { get; set; }
        public long FirstReject { get; set; }
        public long CallbackTicks { get; set; }
        public long TurnTicks { get; set; }
        public long TurnGapTicks { get; set; }
        public long PoolWaitTicks { get; set; }
        public long SqliteTicks { get; set; }
        public long GcSuspend;
        public long GcRestart;
    }

    private sealed record Sample(int Ms, Bin Bin)
    {
        public long GcSuspend => Bin.GcSuspend;
        public long GcRestart => Bin.GcRestart;
    }
    private sealed record Result(string Mode, bool Diagnostics, int Sent, int Received, long Delivered, long Accepted,
        long Processed, long Rejected, int EtwLost, int Peak, long DelayTicks, long SendTicks, long Frequency,
        long PendingPeak, int WorkersPeak, long ThreadPoolWaitTicks, long SqliteTicks, double CpuMs, long PeakWorkingSetBytes,
        Sample[] Samples);
}
