using System.Buffers.Binary;
using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using Microsoft.Diagnostics.Tracing;
using Microsoft.Diagnostics.Tracing.Session;
using WireVanta.Abstractions;

namespace WireVanta.Platform.Windows;

public sealed class ApplicationMeter : IDisposable
{
    internal static readonly Guid NetworkProvider = new("7dd42a49-5329-4832-8dfd-43d979153a88");
    internal static readonly Guid ProcessProvider = new("22fb2cd6-0e7b-422b-a0c7-2fad1fd0e716");
    private const ulong NetworkKeywords = 0x30;
    private const ulong ProcessKeywords = 0x10;
    private static readonly int[] TrafficEvents = [10, 11, 26, 27, 42, 43, 58, 59];
    // Byte events plus the TCP Connect/Disconnect boundaries the attribution reads. Nothing else in
    // the network keywords is consumed; on a busy receive path the rest (for example TCP copy
    // records) outnumbers these by ~30x and only fills real-time buffers in this process.
    internal static readonly int[] NetworkEvents = [10, 11, 12, 13, 26, 27, 28, 29, 42, 43, 58, 59];
    private readonly ApplicationAttribution attribution = new(ReadLifetime);
    private readonly long[] eventCounts = new long[TrafficEvents.Length];
    private readonly Func<string, ITraceSession> startSession;
    private readonly bool continuous;
    private readonly object frames = new();
    private readonly Dictionary<(int Pid, string Name, long Created), AppProcessTraffic> accumulated = [];
    public IReadOnlyList<AppProcessTraffic> ObservedProcesses { get; private set; } = [];
    private readonly List<EtwAttributionRejection> rejections = [];
    private readonly List<EtwAttributionRejection> recoveries = [];
    private IReadOnlyList<EtwAttributionRejection> frameRejections = [];
    private IReadOnlyList<EtwAttributionRejection> frameRecoveries = [];
    private const int FrameIdentityLimit = 16384;
    private long frameIdentityOverflow;
    private long etwLost, queueLost;
    private long networkRaw, unsupportedId, unsupportedSchema, invalidMeasurement, uploadBytes, downloadBytes;
    private long tcpOpens, tcpCloses, tcpSendsWithConnection, tcpSendsWithEndpoints, tcpReceivesWithIdentity;
    private readonly NetworkEventDiagnostics networkDetails = new();
    private long processRaw, processParsed, processRejected, processStarts, processStops, processRundowns;
    private long startSkewTicks, stopSkewTicks, missingExit, stopNames;
    private long rundownRequests, observedResets;
    private volatile string? rundownFailure;
    private volatile string networkFilter = "none";
    private ITraceSession? session;
    private Task? worker;
    private Task? processor;
    private readonly CancellationTokenSource stopProcessing = new();
    private volatile bool subscribed;
    private bool measured;
    private volatile string? failure;
    private volatile bool stopping;

    public ApplicationMeter() : this(name => new WindowsTraceSession(name), continuous: true) { }

    internal ApplicationMeter(Func<string, ITraceSession> startSession, bool continuous = false)
    {
        this.startSession = startSession;
        this.continuous = continuous;
    }

    public string? Failure => failure;
    public bool IsSubscribed => subscribed;
    public IReadOnlyList<EtwAttributionRejection> Rejections => processor is null ? attribution.Rejections : frameRejections;
    public IReadOnlyList<EtwAttributionRejection> Recoveries => processor is null ? attribution.Recoveries : frameRecoveries;
    public IReadOnlyList<string> NetworkSchema => networkDetails.Snapshot();

    public string Diagnostics => FormattableString.Invariant(
        $"subscribed={subscribed}; networkProvider={NetworkProvider}; networkKeywords=0x{NetworkKeywords:X}; networkEventFilter={networkFilter}; processProvider={ProcessProvider}; processKeywords=0x{ProcessKeywords:X}; level=4; networkRaw={Interlocked.Read(ref networkRaw)}; {EventTotals()}; unsupportedId={Interlocked.Read(ref unsupportedId)}; unsupportedSchema={Interlocked.Read(ref unsupportedSchema)}; invalidMeasurement={Interlocked.Read(ref invalidMeasurement)}; sentBytes={Interlocked.Read(ref uploadBytes)}; receivedBytes={Interlocked.Read(ref downloadBytes)}; tcpOpens={Interlocked.Read(ref tcpOpens)}; tcpCloses={Interlocked.Read(ref tcpCloses)}; tcpSendsWithConnection={Interlocked.Read(ref tcpSendsWithConnection)}; tcpSendsWithEndpoints={Interlocked.Read(ref tcpSendsWithEndpoints)}; tcpReceivesWithIdentity={Interlocked.Read(ref tcpReceivesWithIdentity)}; processRaw={Interlocked.Read(ref processRaw)}; processParsed={Interlocked.Read(ref processParsed)}; processRejected={Interlocked.Read(ref processRejected)}; processStarts={Interlocked.Read(ref processStarts)}; processStops={Interlocked.Read(ref processStops)}; processRundowns={Interlocked.Read(ref processRundowns)}; processRundownRequests={Interlocked.Read(ref rundownRequests)}; processRundownFailure={rundownFailure ?? "none"}; startSkewTicks={Interlocked.Read(ref startSkewTicks)}; stopSkewTicks={Interlocked.Read(ref stopSkewTicks)}; missingExit={Interlocked.Read(ref missingExit)}; stopNames={Interlocked.Read(ref stopNames)}; frameIdentityOverflow={Interlocked.Read(ref frameIdentityOverflow)}; {attribution.Diagnostics}");

    private string EventTotals()
    {
        var counts = new string[TrafficEvents.Length];
        for (var index = 0; index < counts.Length; index++)
            counts[index] = FormattableString.Invariant($"id{TrafficEvents[index]}={Interlocked.Read(ref eventCounts[index])}");
        return string.Join("; ", counts);
    }

    public void Start()
    {
        ObjectDisposedException.ThrowIf(stopping, this);
        if (session is not null) throw new InvalidOperationException("An ETW session is already attached.");
        failure = null;
        var stage = "session";
        try
        {
            // These are manifest providers in a regular real-time session, not a system logger.
            session = startSession("WireVanta.Traffic." + Guid.NewGuid().ToString("N"));
            stage = "network-provider";
            EnableNetwork(session);
            stage = "process-provider";
            session.Enable(ProcessProvider, ProcessKeywords, null);
            stage = "consumer-open";
            session.Subscribe(ReadEvent);
            subscribed = true;
            var trace = session;
            if (continuous)
            {
                // Waiting is only safe while a dedicated reader exists to free space.
                attribution.EnableBackpressure();
                processor = Task.Factory.StartNew(() => ProcessAttribution(trace, stopProcessing.Token),
                    CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
            }
            worker = Task.Factory.StartNew(() => Consume(trace), CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
            // Processes that started before this session never raise a start event, and LocalService
            // usually cannot open another user's process to read its creation time. A rundown supplies
            // their PID, creation FILETIME and image name, so their traffic is not left Unknown.
            RequestRundown(trace);
        }
        catch (Exception ex) when (IsTraceFailure(ex))
        {
            failure = Describe(stage, ex);
            attribution.DisableBackpressure();
            session?.Dispose();
            session = null;
            subscribed = false;
        }
    }

    private void EnableNetwork(ITraceSession trace)
    {
        // The kernel drops unused network event IDs before they reach a buffer. Real-time buffers
        // are delivered into this process, so every unused record would otherwise count against
        // the service working set until the consumer reaches it. The consumer still checks ID,
        // opcode, version and payload length of what arrives.
        try
        {
            trace.Enable(NetworkProvider, NetworkKeywords, NetworkEvents);
            networkFilter = "kernel-event-id";
        }
        catch (Exception ex) when (IsTraceFailure(ex))
        {
            // Without the filter the meter is still correct, only heavier. Measure, and report why.
            networkFilter = "unfiltered:" + Describe("network-event-filter", ex);
            trace.Enable(NetworkProvider, NetworkKeywords, null);
        }
    }

    private void RequestRundown(ITraceSession trace)
    {
        if (stopping) return;
        try
        {
            trace.CaptureState(ProcessProvider, ProcessKeywords);
            Interlocked.Increment(ref rundownRequests);
            rundownFailure = null;
        }
        catch (Exception ex) when (IsTraceFailure(ex))
        {
            // Without a rundown, earlier processes stay Unknown. Report it, but keep measuring.
            rundownFailure = Describe("process-rundown", ex);
        }
    }

    private void ReadEvent(Guid provider, int id, int opcode, int version, DateTime utc, ReadOnlySpan<byte> payload, NetworkHeader header)
    {
        if (provider == ProcessProvider) ObserveProcess(id, opcode, version, payload, utc);
        else if (provider == NetworkProvider) ObserveNetwork(id, opcode, version, payload, utc, header);
    }

    internal void ObserveNetwork(int id, int opcode, int version, ReadOnlySpan<byte> data, DateTime utc, NetworkHeader header = default)
    {
        Interlocked.Increment(ref networkRaw);
        if (header.Length == 0) header = header with { Length = data.Length };
        var tcpBoundary = id is 12 or 13 or 28 or 29;
        var index = Array.IndexOf(TrafficEvents, id);
        if (index < 0 && !tcpBoundary)
        {
            Interlocked.Increment(ref unsupportedId);
            networkDetails.Add(id, version, opcode, header, "untracked-id", default);
            return;
        }
        // IPv6 has separate event IDs but retains the IPv4 direction opcodes.
        var expectedOpcode = id is >= 26 and <= 29 or 58 or 59 ? id - 16 : id;
        var schemaError = opcode != expectedOpcode ? "opcode-mismatch" : version != 0 ? "version-unsupported" :
            data.Length < 8 ? "prefix-truncated" : null;
        if (schemaError is not null)
        {
            Interlocked.Increment(ref unsupportedSchema);
            networkDetails.Add(id, version, opcode, header, schemaError, default);
            return;
        }
        var identity = TcpEventIdentity.Read(id, data);
        if (tcpBoundary)
        {
            var owner = BinaryPrimitives.ReadInt32LittleEndian(data);
            var outcome = owner <= 0 ? "boundary-no-pid" : !identity.IsKnown ? "boundary-no-identity" : "boundary-accepted";
            networkDetails.Add(id, version, opcode, header, outcome, identity);
            if (owner <= 0 || !identity.IsKnown) return;
            var opened = id is 12 or 28;
            if (opened) Interlocked.Increment(ref tcpOpens);
            else Interlocked.Increment(ref tcpCloses);
            attribution.ObserveTcp(owner, utc, id, identity, opened);
            return;
        }
        if (!TryReadNetwork(id, version, data, out var pid, out var bytes, out var upload))
        {
            Interlocked.Increment(ref invalidMeasurement);
            networkDetails.Add(id, version, opcode, header, pid < 0 ? "invalid-measurement-pid" : "zero-byte-measurement", identity);
            return;
        }

        Interlocked.Increment(ref eventCounts[index]);
        if (upload) Interlocked.Add(ref uploadBytes, bytes);
        else Interlocked.Add(ref downloadBytes, bytes);
        if (id is 10 or 26)
        {
            if (pid > 0 && identity.Id != 0) Interlocked.Increment(ref tcpSendsWithConnection);
            if (pid > 0 && identity.Endpoints.IsComplete) Interlocked.Increment(ref tcpSendsWithEndpoints);
            networkDetails.Add(id, version, opcode, header, identity.IsKnown ? "send-with-identity" : "send-bytes-only", identity);
        }
        else if (id is 11 or 27 && pid > 0 && identity.IsKnown) Interlocked.Increment(ref tcpReceivesWithIdentity);
        attribution.Measure(pid, utc, bytes, upload, id, identity);
    }

    internal static bool TryReadNetwork(int id, int version, ReadOnlySpan<byte> data, out int pid, out uint bytes, out bool upload)
    {
        pid = 0;
        bytes = 0;
        upload = id is 10 or 26 or 42 or 58;
        if (version != 0 || data.Length < 8 || (!upload && id is not (11 or 27 or 43 or 59)))
            return false;

        pid = BinaryPrimitives.ReadInt32LittleEndian(data);
        bytes = BinaryPrimitives.ReadUInt32LittleEndian(data[4..]);
        return pid >= 0 && bytes > 0;
    }

    internal void ObserveProcess(int id, int opcode, int version, ReadOnlySpan<byte> data, DateTime traceUtc)
    {
        Interlocked.Increment(ref processRaw);
        if (!TryReadProcess(id, opcode, version, data, out var pid, out var start, out var exit, out var name))
        {
            Interlocked.Increment(ref processRejected);
            return;
        }
        if (id == 2)
        {
            // FILETIME identifies the lifetime. Event headers share the network event's clock.
            attribution.StopProcess(pid, start, traceUtc, name);
            if (exit is { } payloadExit) RecordSkew(ref stopSkewTicks, payloadExit, traceUtc);
            else Interlocked.Increment(ref missingExit);
            if (name is not null) Interlocked.Increment(ref stopNames);
            Interlocked.Increment(ref processStops);
        }
        else
        {
            attribution.StartProcess(pid, start, name!, id == 1 ? traceUtc : null);
            if (id == 15) Interlocked.Increment(ref processRundowns);
            else
            {
                RecordSkew(ref startSkewTicks, start, traceUtc);
                Interlocked.Increment(ref processStarts);
            }
        }
        Interlocked.Increment(ref processParsed);
    }

    private static void RecordSkew(ref long maximum, DateTime payloadUtc, DateTime traceUtc) =>
        Interlocked.Exchange(ref maximum, Math.Max(Interlocked.Read(ref maximum), Math.Abs(payloadUtc.Ticks - traceUtc.Ticks)));

    private static bool TryReadProcess(int id, int opcode, int version, ReadOnlySpan<byte> data,
        out int pid, out DateTime started, out DateTime? exited, out string? name)
    {
        pid = 0;
        started = default;
        exited = default;
        name = null;
        var numbered = id switch
        {
            1 when opcode == 1 && version is >= 0 and <= 4 => version >= 3,
            2 when opcode == 2 && version is >= 0 and <= 2 => version >= 2,
            15 when opcode == 0 && version is >= 0 and <= 2 => version >= 1,
            _ => (bool?)null
        };
        if (numbered is null) return false;
        var timeOffset = numbered.Value ? 12 : 4;
        if (data.Length < timeOffset + 8) return false;
        pid = BinaryPrimitives.ReadInt32LittleEndian(data);
        var created = BinaryPrimitives.ReadInt64LittleEndian(data[timeOffset..]);
        if (pid <= 0 || created is <= 0 or > 2650467743999999999L) return false;
        started = DateTime.FromFileTimeUtc(created);
        if (id == 2)
        {
            if (data.Length >= timeOffset + 16)
            {
                var stopped = BinaryPrimitives.ReadInt64LittleEndian(data[(timeOffset + 8)..]);
                if (stopped >= created && stopped <= 2650467743999999999L) exited = DateTime.FromFileTimeUtc(stopped);
            }
            // The stop schema's ANSI name can supply identity when the matching start was
            // delivered late. Ignore truncated or ambiguous names rather than inventing labels.
            var imageOffset = version switch { 0 => 48, 1 => 76, _ => 84 };
            if (data.Length > imageOffset)
            {
                var image = data[imageOffset..];
                var end = image.IndexOf((byte)0);
                if (end > 4 && image[..end].IndexOfAnyExceptInRange((byte)0x20, (byte)0x7e) < 0)
                {
                    var path = Encoding.ASCII.GetString(image[..end]);
                    if (path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) name = Path.GetFileNameWithoutExtension(path);
                }
            }
            return true;
        }

        var nameOffset = id == 1 && version == 0 ? 20 : 24;
        if (numbered.Value)
        {
            // The variable-length integrity SID follows the fixed fields in these versions.
            const int sidOffset = 48;
            if (data.Length < sidOffset + 8 || data[sidOffset] != 1 || data[sidOffset + 1] > 15) return false;
            nameOffset = sidOffset + 8 + 4 * data[sidOffset + 1];
        }
        for (var end = nameOffset; end + 1 < data.Length; end += 2)
        {
            if (data[end] == 0 && data[end + 1] == 0)
            {
                name = Path.GetFileNameWithoutExtension(Encoding.Unicode.GetString(data[nameOffset..end]));
                return name.Length > 0;
            }
        }
        return false;
    }

    private static ProcessLifetime? ReadLifetime(int pid)
    {
        try
        {
            using var process = Process.GetProcessById(pid);
            var started = process.StartTime.ToUniversalTime();
            var name = process.ProcessName;
            return process.HasExited ? null : new(started, name);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or Win32Exception)
        {
            return null;
        }
    }

    private void Consume(ITraceSession trace)
    {
        try
        {
            trace.Process();
            if (!stopping) failure = "consumer-ended";
        }
        catch (Exception ex) when (IsTraceFailure(ex))
        {
            if (!stopping) failure = Describe("consumer", ex);
        }
        finally
        {
            subscribed = false;
        }
    }

    public (IReadOnlyList<WireVanta.Abstractions.AppTraffic> Applications, string Status, long EtwLost, long QueueLost) Drain()
    {
        if (processor is null)
        {
            var (sample, _, lostByEtw, lostByQueue) = attribution.Drain("starting", session?.EventsLost ?? 0);
            ObservedProcesses = attribution.ObservedProcesses;
            return WithStatus(sample, lostByEtw, lostByQueue);
        }
        long lostEtw, lostQueue;
        lock (frames)
        {
            ObservedProcesses = accumulated.Values.ToArray();
            accumulated.Clear();
            frameRejections = rejections.ToArray();
            frameRecoveries = recoveries.ToArray();
            rejections.Clear();
            recoveries.Clear();
            lostEtw = Math.Max(etwLost, session?.EventsLost ?? 0);
            lostQueue = Math.Max(queueLost, attribution.QueueLost);
        }
        var apps = ApplicationAttribution.LegacyTotals(ObservedProcesses);
        return WithStatus(apps, lostEtw, lostQueue);
    }

    private (IReadOnlyList<AppTraffic>, string, long, long) WithStatus(IReadOnlyList<AppTraffic> apps, long lostEtw, long lostQueue)
    {
        measured |= apps.Any(app => app.ProcessId > 0);
        var status = !subscribed ? "unavailable" : lostEtw > 0 || lostQueue > 0 || Interlocked.Read(ref frameIdentityOverflow) > 0
            ? "degraded" : measured ? "ready" : "starting";
        return (apps, status, lostEtw, lostQueue);
    }

    private void ProcessAttribution(ITraceSession trace, CancellationToken cancellationToken)
    {
        try
        {
            while (!cancellationToken.IsCancellationRequested && attribution.WaitForWork())
            {
                var sample = attribution.Drain("starting", trace.EventsLost, continuous: true, includeLegacyTotals: false);
                lock (frames)
                {
                    etwLost = sample.EtwLost;
                    queueLost = sample.QueueLost;
                    foreach (var app in attribution.ObservedProcesses)
                    {
                        var key = (app.ProcessId, app.Name, app.CreatedFileTime);
                        if (app.ProcessId != 0 && accumulated.Count >= FrameIdentityLimit - 1 && !accumulated.ContainsKey(key))
                        {
                            Interlocked.Increment(ref frameIdentityOverflow);
                            key = (0, "Unknown", 0);
                        }
                        var prior = accumulated.GetValueOrDefault(key);
                        accumulated[key] = new AppProcessTraffic(key.Item1, key.Item2, key.Item3,
                            (prior?.Download ?? 0) + app.Download, (prior?.Upload ?? 0) + app.Upload);
                    }
                    rejections.AddRange(attribution.Rejections.Take(32 - rejections.Count));
                    recoveries.AddRange(attribution.Recoveries.Take(32 - recoveries.Count));
                }
                // A loss discards the known generations, including those learned from the rundown.
                var resets = attribution.IdentityResets;
                if (resets != observedResets)
                {
                    observedResets = resets;
                    RequestRundown(trace);
                }
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { }
        catch (Exception ex) when (IsTraceFailure(ex))
        {
            failure = Describe("attribution", ex);
            subscribed = false;
        }
        finally
        {
            attribution.DisableBackpressure();
        }
    }

    public void Dispose()
    {
        if (stopping) return;
        stopping = true;
        try
        {
            session?.Stop();
            worker?.Wait(TimeSpan.FromSeconds(3));
        }
        finally
        {
            attribution.Complete();
            try
            {
                if (processor is not null && !processor.Wait(TimeSpan.FromSeconds(3)))
                {
                    stopProcessing.Cancel();
                    processor.Wait();
                }
                if (processor is not null) attribution.DiscardAfterStop();
            }
            finally
            {
                stopProcessing.Dispose();
                session?.Dispose();
                session = null;
            }
        }
    }

    private static bool IsTraceFailure(Exception ex) =>
        ex is UnauthorizedAccessException or InvalidOperationException or Win32Exception or System.Runtime.InteropServices.COMException;

    private static string Describe(string stage, Exception ex) =>
        $"{stage}:{ex.GetType().Name}:0x{(ex is Win32Exception native ? native.NativeErrorCode : ex.HResult):X8}";

    internal delegate void TraceObservation(Guid provider, int id, int opcode, int version, DateTime utc,
        ReadOnlySpan<byte> payload, NetworkHeader header = default);

    internal interface ITraceSession : IDisposable
    {
        int EventsLost { get; }
        /// <summary>Enables a provider. A non-null <paramref name="eventIds"/> keeps only those IDs in the kernel.</summary>
        void Enable(Guid provider, ulong keywords, IReadOnlyCollection<int>? eventIds);
        /// <summary>Asks an enabled provider to log its current state, such as one record per live process.</summary>
        void CaptureState(Guid provider, ulong keywords);
        void Subscribe(TraceObservation handler);
        void Process();
        void Stop();
    }

    internal static int PayloadLengthToCopy(Guid provider, int id, int eventLength)
    {
        if (provider == NetworkProvider) return Math.Min(eventLength, TcpEventIdentity.CaptureLength(id));
        return provider == ProcessProvider ? eventLength : -1;
    }

    private sealed class WindowsTraceSession(string name) : ITraceSession
    {
        private readonly TraceEventSession native = new(name, TraceEventSessionOptions.Create |
            TraceEventSessionOptions.NoRestartOnCreate)
        {
            BufferSizeMB = 8
        };
        private readonly byte[] payload = new byte[ushort.MaxValue];
        private ETWTraceEventSource? source;
        private int processingThread;
        public int EventsLost => source?.EventsLost ?? 0;

        public void Enable(Guid provider, ulong keywords, IReadOnlyCollection<int>? eventIds)
        {
            if (eventIds is null) native.EnableProvider(provider, TraceEventLevel.Informational, keywords);
            else native.EnableProvider(provider, TraceEventLevel.Informational, keywords,
                new TraceEventProviderOptions { EventIDsToEnable = [.. eventIds] });
        }
        public void CaptureState(Guid provider, ulong keywords) => native.CaptureState(provider, keywords, 0, null!);
        public void Subscribe(TraceObservation handler)
        {
            source = native.Source;
            source.AllEvents += trace =>
            {
                if (Environment.CurrentManagedThreadId != processingThread)
                    throw new InvalidOperationException("ETW callback ran outside the single ProcessTrace consumer.");
                var provider = trace.ProviderGuid;
                var length = PayloadLengthToCopy(provider, (int)trace.ID, trace.EventDataLength);
                if (length < 0) return;
                trace.EventData(payload, 0, 0, length);
                handler(provider, (int)trace.ID, (int)trace.Opcode, trace.Version, trace.TimeStamp.ToUniversalTime(), payload.AsSpan(0, length),
                    new((int)trace.Level, (ulong)trace.Keywords, trace.EventDataLength));
            };
        }

        public void Process()
        {
            processingThread = Environment.CurrentManagedThreadId;
            source!.Process();
        }
        public void Stop() => native.Stop();
        public void Dispose()
        {
            source?.Dispose();
            native.Dispose();
        }
    }
}
