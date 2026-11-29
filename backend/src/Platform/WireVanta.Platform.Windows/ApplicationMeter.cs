using System.Threading.Channels;
using Microsoft.Diagnostics.Tracing;
using Microsoft.Diagnostics.Tracing.Parsers;
using Microsoft.Diagnostics.Tracing.Session;
using WireVanta.Abstractions;

namespace WireVanta.Platform.Windows;

public sealed class ApplicationMeter : IDisposable
{
    private const int Capacity = 16384;
    private readonly Channel<Observation> queue = Channel.CreateBounded<Observation>(
        new BoundedChannelOptions(Capacity) { SingleReader = true, FullMode = BoundedChannelFullMode.Wait });
    private readonly Dictionary<int, Lifetime> processes = [];
    private TraceEventSession? session;
    private ETWTraceEventSource? source;
    private Task? worker;
    private long lost;
    private long lastDropped;
    private volatile string status = "unavailable";

    public void Start()
    {
        try
        {
            session = new TraceEventSession("WireVanta.Traffic." + Guid.NewGuid().ToString("N"))
            {
                StopOnDispose = true,
                BufferSizeMB = 8
            };
            session.EnableKernelProvider(KernelTraceEventParser.Keywords.NetworkTCPIP | KernelTraceEventParser.Keywords.Process);
            source = session.Source;
            var kernel = source.Kernel;
            kernel.ProcessStart += e => Post(new Observation(e.ProcessID, e.TimeStamp, e.ImageFileName, 0, Signal.Start));
            kernel.ProcessDCStart += e => Post(new Observation(e.ProcessID, e.TimeStamp, e.ImageFileName, 0, Signal.Start));
            kernel.ProcessStop += e => Post(new Observation(e.ProcessID, e.TimeStamp, null, 0, Signal.Stop));
            kernel.TcpIpSend += e => Measure(e.ProcessID, e.TimeStamp, e.size, Signal.Send);
            kernel.TcpIpRecv += e => Measure(e.ProcessID, e.TimeStamp, e.size, Signal.Receive);
            kernel.UdpIpSend += e => Measure(e.ProcessID, e.TimeStamp, e.size, Signal.Send);
            kernel.UdpIpRecv += e => Measure(e.ProcessID, e.TimeStamp, e.size, Signal.Receive);
            kernel.TcpIpSendIPV6 += e => Measure(e.ProcessID, e.TimeStamp, e.size, Signal.Send);
            kernel.TcpIpRecvIPV6 += e => Measure(e.ProcessID, e.TimeStamp, e.size, Signal.Receive);
            kernel.UdpIpSendIPV6 += e => Measure(e.ProcessID, e.TimeStamp, e.size, Signal.Send);
            kernel.UdpIpRecvIPV6 += e => Measure(e.ProcessID, e.TimeStamp, e.size, Signal.Receive);
            status = "ready";
            worker = Task.Factory.StartNew(Consume, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or InvalidOperationException or System.ComponentModel.Win32Exception ||
            ex.HResult == unchecked((int)0x80070005))
        {
            session?.Dispose();
            session = null;
            source = null;
            status = "unavailable";
        }
    }

    private void Consume()
    {
        try
        {
            source?.Process();
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            // A trace can end independently of the consumer.
        }
        finally
        {
            status = "unavailable";
        }
    }

    private void Measure(int pid, DateTime timestamp, int bytes, Signal signal)
    {
        if (bytes > 0)
        {
            Post(new Observation(pid, timestamp, null, bytes, signal));
        }
    }

    private void Post(Observation item)
    {
        if (!queue.Writer.TryWrite(item))
        {
            Interlocked.Increment(ref lost);
        }
    }

    public (IReadOnlyList<AppTraffic> Applications, string Status, long EtwLost, long QueueLost) Drain()
    {
        var totals = new Dictionary<(int Pid, string Name), (long Download, long Upload)>();
        for (var index = 0; index < Capacity && queue.Reader.TryRead(out var item); index++)
        {
            if (item.Kind == Signal.Start)
            {
                var name = Path.GetFileNameWithoutExtension(item.Image);
                if (!string.IsNullOrWhiteSpace(name) && processes.Count < Capacity)
                {
                    processes[item.Pid] = new Lifetime(name, item.Time);
                }
            }
            else if (item.Kind == Signal.Stop)
            {
                if (processes.TryGetValue(item.Pid, out var ending) && ending.Start <= item.Time)
                {
                    processes.Remove(item.Pid);
                }
            }
            else
            {
                var attributed = processes.TryGetValue(item.Pid, out var process) && process.Start <= item.Time;
                var key = attributed ? (item.Pid, process!.Name) : (0, "Unknown");
                totals.TryGetValue(key, out var prior);
                totals[key] = item.Kind == Signal.Send ? (prior.Download, prior.Upload + item.Bytes)
                    : (prior.Download + item.Bytes, prior.Upload);
            }
        }

        var queueLost = Interlocked.Read(ref lost);
        var etwLost = source?.EventsLost ?? 0;
        var dropped = queueLost + etwLost;
        if (dropped != lastDropped)
        {
            processes.Clear();
            lastDropped = dropped;
            var unknown = (totals.Values.Sum(value => value.Download), totals.Values.Sum(value => value.Upload));
            totals.Clear();
            if (unknown != (0L, 0L))
            {
                totals.Add((0, "Unknown"), unknown);
            }
        }
        var apps = totals.Select(item => new AppTraffic(item.Key.Pid, item.Key.Name, item.Value.Download, item.Value.Upload))
            .OrderByDescending(item => item.Download + item.Upload).ToArray();
        return (apps, status == "ready" && dropped > 0 ? "degraded" : status, etwLost, queueLost);
    }

    public void Dispose()
    {
        try
        {
            session?.Stop();
            worker?.Wait(TimeSpan.FromSeconds(3));
        }
        finally
        {
            source?.Dispose();
            session?.Dispose();
        }
    }

    private enum Signal { Start, Stop, Send, Receive }
    private sealed record Lifetime(string Name, DateTime Start);
    private sealed record Observation(int Pid, DateTime Time, string? Image, int Bytes, Signal Kind);
}
