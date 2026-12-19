using System.Diagnostics;
using System.Threading.Channels;
using WireVanta.Abstractions;

namespace WireVanta.Platform.Windows;

internal sealed record ProcessLifetime(DateTime StartedUtc, string Name);

internal sealed class ApplicationAttribution(Func<int, ProcessLifetime?> readProcess, int capacity = 16384, TimeProvider? clock = null,
    TimeSpan? idleRecheck = null)
{
    private static readonly TimeSpan ClosedRetention = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan LateEvidenceLimit = TimeSpan.FromSeconds(2);
    private const int RejectionLimit = 32;
    private const int LateEvidenceCapacity = 2048;
    // A blocked real-time ETW callback leaves later events in the session's kernel buffers, where
    // overflow is still counted as EventsLost. Bound the wait so a stalled consumer cannot hold the
    // trace thread, then fall back to immediate byte-accounted drops until the queue recovers.
    internal static readonly TimeSpan BackpressureLimit = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan BackpressureSlice = TimeSpan.FromMilliseconds(10);
    private const int BackpressureStallSlices = 100;
    private readonly TimeSpan idleRecheck = idleRecheck ?? TimeSpan.FromMilliseconds(100);
    private static readonly int[] DelayBoundsMs = [1, 5, 10, 20, 50, 100, 150, 250, 500, 1000, 2000, 5000];
    private readonly int trafficLimit = capacity - capacity / 16;
    private readonly Channel<Observation> queue = Channel.CreateBounded<Observation>(
        new BoundedChannelOptions(capacity) { SingleReader = true, SingleWriter = true, FullMode = BoundedChannelFullMode.Wait });
    private readonly Dictionary<int, List<Lifetime>> processes = [];
    private readonly Dictionary<(int Pid, bool Ipv6, TcpEndpoints Endpoints, uint Id), TcpLifetime> tcp = [];
    private readonly List<EtwAttributionRejection> rejections = [];
    private readonly List<EtwAttributionRejection> recoveries = [];
    private readonly HashSet<(int Pid, int EventId, string Reason)> rejectionKeys = [];
    private readonly List<Observation> batch = [];
    private readonly List<Observation> waiting = [];
    private readonly List<Observation> retrying = [];
    private readonly long[] delays = new long[DelayBoundsMs.Length + 1];
    private int lifetimeCount;
    private int queued, highWater;
    private readonly object wake = new();
    private int sleeping;
    private bool completed;
    private long? lastPrune;
    private long? lastRetry;
    private long queueLost;
    private long lastDrain;
    private string? firstOverflow;
    private long accepted, processed, droppedUpload, droppedDownload, droppedLifecycle;
    private long lateEvidenceRejected, maximumDelayMs, lifetimeRejected, connectionRejected, shutdownDiscarded;
    private long previousQueueLost;
    private long previousEtwLost;
    private long retiredMatches, lateMatches, noPidBytes, noIdentityBytes, outsideLifetimeBytes, lossBytes;
    private long tcpLifetimeMatches, rejectionOmissions;
    private long identityResets;
    private readonly object space = new();
    private volatile bool backpressure;
    private int producerWaiting;
    private bool overloaded;
    private long backpressureWaits, backpressureTimeouts, backpressureWaitUs, backpressureMaxWaitUs;

    public string Diagnostics => QueueDiagnostics + BackpressureDiagnostics + Volatile.Read(ref firstOverflow);

    /// <summary>Number of times a loss discarded every known process generation.</summary>
    internal long IdentityResets => Interlocked.Read(ref identityResets);

    private string BackpressureDiagnostics => FormattableString.Invariant(
        $"; backpressureWaits={Interlocked.Read(ref backpressureWaits)}; backpressureTimeouts={Interlocked.Read(ref backpressureTimeouts)}; backpressureWaitUs={Interlocked.Read(ref backpressureWaitUs)}; backpressureMaxWaitUs={Interlocked.Read(ref backpressureMaxWaitUs)}");

    private string QueueDiagnostics => FormattableString.Invariant(
        $"retiredMatches={retiredMatches}; lateMatches={lateMatches}; noPidBytes={noPidBytes}; noIdentityBytes={noIdentityBytes}; outsideLifetimeBytes={outsideLifetimeBytes}; tcpLifetimeMatches={tcpLifetimeMatches}; rejectionOmissions={rejectionOmissions}; lossBytes={lossBytes}; queueDepth={Volatile.Read(ref queued)}; queueHighWater={Volatile.Read(ref highWater)}; accepted={Interlocked.Read(ref accepted)}; processed={Interlocked.Read(ref processed)}; droppedUploadBytes={Interlocked.Read(ref droppedUpload)}; droppedDownloadBytes={Interlocked.Read(ref droppedDownload)}; droppedLifecycle={Interlocked.Read(ref droppedLifecycle)}; maximumQueueDelayMs={Interlocked.Read(ref maximumDelayMs)}; queueDelayHistogram={DelayHistogram()}; lateEvidenceRejected={lateEvidenceRejected}; lifetimeRejected={lifetimeRejected}; connectionRejected={connectionRejected}; shutdownDiscarded={Interlocked.Read(ref shutdownDiscarded)}");

    private string DelayHistogram() => string.Join(",", Enumerable.Range(0, delays.Length).Select(index =>
        FormattableString.Invariant($"{(index < DelayBoundsMs.Length ? DelayBoundsMs[index] : -1)}:{Volatile.Read(ref delays[index])}")));

    public IReadOnlyList<EtwAttributionRejection> Rejections { get; private set; } = [];
    public IReadOnlyList<EtwAttributionRejection> Recoveries { get; private set; } = [];
    public IReadOnlyList<AppProcessTraffic> ObservedProcesses { get; private set; } = [];
    internal bool HasWaitingEvidence => waiting.Count != 0;
    internal bool HasQueuedEvents => queue.Reader.TryPeek(out _);
    internal long QueueLost => Interlocked.Read(ref queueLost);
    /// <summary>Lets the single producer wait for a running dedicated consumer instead of dropping at once.</summary>
    internal void EnableBackpressure() => backpressure = true;

    internal void DisableBackpressure()
    {
        backpressure = false;
        lock (space) Monitor.PulseAll(space);
    }

    internal void Complete()
    {
        DisableBackpressure();
        queue.Writer.TryComplete();
        lock (wake)
        {
            completed = true;
            Monitor.Pulse(wake);
        }
    }

    internal bool WaitForWork()
    {
        if (HasQueuedEvents) return true;
        lock (wake)
        {
            try
            {
                while (true)
                {
                    // Publish before every recheck. A writer can read the flag in one wait round and
                    // clear it in the next, so its pulse may wake this reader for an event that was
                    // already drained. Waiting again without republishing would miss every later write.
                    Interlocked.Exchange(ref sleeping, 1);
                    if (HasQueuedEvents) return true;
                    if (!HasWaitingEvidence && completed) return false;
                    // The idle recheck bounds any missed signal. Late evidence keeps its 20 ms retry.
                    if (HasWaitingEvidence) { if (!Monitor.Wait(wake, 20)) return true; }
                    else Monitor.Wait(wake, idleRecheck);
                }
            }
            finally { Volatile.Write(ref sleeping, 0); }
        }
    }

    internal void DiscardAfterStop()
    {
        foreach (var item in waiting) RejectAtShutdown(item);
        waiting.Clear();
        while (queue.Reader.TryRead(out var item))
        {
            Interlocked.Decrement(ref queued);
            RejectAtShutdown(item);
        }
    }

    private void RejectAtShutdown(Observation item)
    {
        Interlocked.Increment(ref shutdownDiscarded);
        RecordDrop(item);
    }

    public void StartProcess(int pid, DateTime createdUtc, string name, DateTime? traceStartUtc = null) =>
        Post(new(pid, traceStartUtc ?? createdUtc, createdUtc, name, 0, false,
            traceStartUtc.HasValue ? Lifecycle.Start : Lifecycle.Rundown));

    public void StopProcess(int pid, DateTime createdUtc, DateTime traceStopUtc, string? name = null) =>
        Post(new(pid, traceStopUtc, createdUtc, name, 0, false, Lifecycle.Stop));

    public void Measure(int pid, DateTime utc, uint bytes, bool upload, int eventId = 0, TcpEventIdentity connection = default) =>
        Post(new(pid, utc, default, null, bytes, upload, default, eventId, connection));

    public void ObserveTcp(int pid, DateTime utc, int eventId, TcpEventIdentity connection, bool opened) =>
        Post(new(pid, utc, default, null, 0, false, opened ? Lifecycle.TcpOpen : Lifecycle.TcpClose, eventId, connection));

    private void Post(Observation observation)
    {
        var depth = Interlocked.Increment(ref queued);
        var limit = observation.Bytes > 0 ? trafficLimit : capacity;
        var time = clock ?? TimeProvider.System;
        // The reservation stays counted while waiting. Only the consumer lowers the depth, so a
        // successful wait keeps this single writer within the limit until it writes.
        if (depth > limit && WaitForSpace(limit)) depth = Volatile.Read(ref queued);
        if (depth <= limit && queue.Writer.TryWrite(observation with { Enqueued = time.GetTimestamp() }))
        {
            Interlocked.Increment(ref accepted);
            if (overloaded && depth <= trafficLimit / 2) overloaded = false;
            if (depth > highWater) Volatile.Write(ref highWater, depth);
            WakeReader();
            return;
        }
        Interlocked.Decrement(ref queued);
        if (depth > limit && firstOverflow is null)
        {
            var timestamp = time.GetTimestamp();
            var previous = Interlocked.Read(ref lastDrain);
            var gap = previous == 0 ? -1L : (long)time.GetElapsedTime(previous, timestamp).TotalMicroseconds;
            Volatile.Write(ref firstOverflow, FormattableString.Invariant(
                $"; overflowUtcMs={time.GetUtcNow().ToUnixTimeMilliseconds()}; overflowDepth={depth}; overflowAccepted={Interlocked.Read(ref accepted)}; overflowProcessed={Interlocked.Read(ref processed)}; overflowDrainGapUs={gap}"));
        }
        RecordDrop(observation);
    }

    /// <summary>Writer side of the reader handshake: claim the published flag, then pulse once.</summary>
    internal void WakeReader()
    {
        if (Volatile.Read(ref sleeping) != 0 && Interlocked.Exchange(ref sleeping, 0) != 0)
        {
            lock (wake) Monitor.Pulse(wake);
        }
    }

    internal bool ReaderPublished => Volatile.Read(ref sleeping) != 0;

    private bool WaitForSpace(int limit)
    {
        // After a timed-out wait, drop immediately until the consumer has drained half the traffic
        // budget. Dropping here keeps byte accounting, while kernel-side ETW loss only has counts.
        if (!backpressure || overloaded) return false;
        var start = Stopwatch.GetTimestamp();
        lock (space)
        {
            // Publish with a full fence before rereading the depth that the consumer lowers first.
            Interlocked.Exchange(ref producerWaiting, 1);
            try
            {
                // Count only slices in which the reader made no progress. A process-wide pause, such
                // as a blocking GC, suspends both threads and must not read as a stalled reader.
                var progress = Interlocked.Read(ref processed);
                var stalledSince = start;
                var stalledSlices = 0;
                while (Volatile.Read(ref queued) > limit)
                {
                    if (!backpressure) return false;
                    var current = Interlocked.Read(ref processed);
                    if (current != progress)
                    {
                        progress = current;
                        stalledSince = Stopwatch.GetTimestamp();
                        stalledSlices = 0;
                    }
                    else if (stalledSlices >= BackpressureStallSlices &&
                             Stopwatch.GetElapsedTime(stalledSince) >= BackpressureLimit)
                    {
                        overloaded = true;
                        Interlocked.Increment(ref backpressureTimeouts);
                        return false;
                    }
                    Monitor.Wait(space, BackpressureSlice);
                    stalledSlices++;
                }
                return true;
            }
            finally
            {
                Interlocked.Exchange(ref producerWaiting, 0);
                var waitedUs = (long)Stopwatch.GetElapsedTime(start).TotalMicroseconds;
                Interlocked.Increment(ref backpressureWaits);
                Interlocked.Add(ref backpressureWaitUs, waitedUs);
                if (waitedUs > Interlocked.Read(ref backpressureMaxWaitUs)) Interlocked.Exchange(ref backpressureMaxWaitUs, waitedUs);
            }
        }
    }

    private void RecordDrop(Observation observation)
    {
        if (observation.Bytes == 0) Interlocked.Increment(ref droppedLifecycle);
        else if (observation.Upload) Interlocked.Add(ref droppedUpload, observation.Bytes);
        else Interlocked.Add(ref droppedDownload, observation.Bytes);
        Interlocked.Increment(ref queueLost);
    }

    public (IReadOnlyList<AppTraffic> Applications, string Status, long EtwLost, long QueueLost) Drain(
        string status, long etwLost, bool continuous = false, bool includeLegacyTotals = true)
    {
        var time = clock ?? TimeProvider.System;
        var now = time.GetTimestamp();
        if (!continuous || lastPrune is null || time.GetElapsedTime(lastPrune.Value, now) >= TimeSpan.FromSeconds(1))
        {
            lastPrune = now;
            foreach (var (pid, history) in processes)
            {
                var latest = history.MaxBy(item => item.BeginUtc)!;
                foreach (var item in history)
                {
                    // Keep the expiration clock independent of the trace and wall clocks.
                    if (item != latest) item.RetiredAt ??= now;
                }
                lifetimeCount -= history.RemoveAll(item =>
                    item.RetiredAt is { } retired && time.GetElapsedTime(retired, now) >= ClosedRetention);
                if (history.Count == 0) processes.Remove(pid);
            }
            foreach (var (key, connection) in tcp)
            {
                if (time.GetElapsedTime(connection.ObservedAt, now) >= ClosedRetention) tcp.Remove(key);
            }
        }

        var totals = new Dictionary<(int Pid, string Name, long Created), (long Download, long Upload)>();
        var lookups = new Dictionary<int, ProcessLifetime?>();
        rejections.Clear();
        recoveries.Clear();
        rejectionKeys.Clear();
        batch.Clear();
        var limit = continuous ? 512 : capacity;
        for (var index = 0; index < limit && queue.Reader.TryRead(out var row); index++)
        {
            Interlocked.Decrement(ref queued);
            var delay = (long)Math.Ceiling(time.GetElapsedTime(row.Enqueued).TotalMilliseconds);
            maximumDelayMs = Math.Max(maximumDelayMs, delay);
            var bucket = Array.BinarySearch(DelayBoundsMs, (int)Math.Min(delay, int.MaxValue));
            delays[bucket < 0 ? ~bucket : bucket]++;
            batch.Add(row);
        }
        // Release a waiting producer before attributing the batch so ingestion overlaps processing.
        if (batch.Count != 0 && Volatile.Read(ref producerWaiting) != 0)
        {
            lock (space) Monitor.Pulse(space);
        }
        Interlocked.Add(ref processed, batch.Count);
        Interlocked.Exchange(ref lastDrain, time.GetTimestamp());

        var lost = Interlocked.Read(ref queueLost);
        var newLoss = lost != previousQueueLost || etwLost != previousEtwLost;
        if (!newLoss)
        {
            // Lifecycle and network callbacks can arrive in different order. Apply all available
            // Windows timestamps before attributing a batch, including stop-before-start delivery.
            foreach (var item in batch)
            {
                if (item.Kind is Lifecycle.TcpOpen or Lifecycle.TcpClose) RecordTcp(item, now);
                else if (item.Bytes == 0) RecordLifetime(item, now);
            }
        }

        if (!continuous || newLoss || lastRetry is null || batch.Exists(item => item.Bytes == 0) ||
            time.GetElapsedTime(lastRetry.Value, now) >= TimeSpan.FromMilliseconds(20))
        {
            lastRetry = now;
            retrying.AddRange(waiting);
            waiting.Clear();
            foreach (var item in retrying) Account(item, retry: false);
            retrying.Clear();
        }
        foreach (var item in batch)
        {
            if (item.Bytes > 0) Account(item, retry: true);
        }

        lost = Interlocked.Read(ref queueLost);
        if (lost != previousQueueLost || etwLost != previousEtwLost)
        {
            // Lifecycle records may be among the lost events, so every known generation is
            // discarded. The meter requests a new process rundown after observing this reset.
            Interlocked.Increment(ref identityResets);
            processes.Clear();
            tcp.Clear();
            rejections.Clear();
            recoveries.Clear();
            lifetimeCount = 0;
            var sent = totals.Values.Sum(item => item.Upload) + waiting.Where(item => item.Upload).Sum(item => (long)item.Bytes);
            var received = totals.Values.Sum(item => item.Download) + waiting.Where(item => !item.Upload).Sum(item => (long)item.Bytes);
            totals.Clear();
            waiting.Clear();
            if (sent != 0 || received != 0) totals.Add((0, "Unknown", 0), (received, sent));
            if (!newLoss) lossBytes += sent + received;
            previousQueueLost = lost;
            previousEtwLost = etwLost;
        }

        ObservedProcesses = totals.Select(item => new AppProcessTraffic(item.Key.Pid, item.Key.Name,
            item.Key.Created, item.Value.Download, item.Value.Upload)).ToArray();
        Rejections = rejections.Count == 0 ? [] : rejections.ToArray();
        Recoveries = recoveries.Count == 0 ? [] : recoveries.ToArray();
        var apps = includeLegacyTotals ? LegacyTotals(ObservedProcesses) : [];
        return (apps, status == "ready" && (etwLost > 0 || lost > 0) ? "degraded" : status, etwLost, lost);

        void Account(Observation item, bool retry)
        {
            var key = (Pid: 0, Name: "Unknown", Created: 0L);
            if (newLoss) lossBytes += item.Bytes;
            else if (item.Pid <= 0) noPidBytes += item.Bytes;
            else
            {
                var name = Resolve(item, lookups, out var creation, out var rejection);
                if (name is not null)
                {
                    key = (item.Pid, name, creation.ToFileTimeUtc());
                    if (!retry) lateMatches++;
                    if (rejection.Reason == "recovered-after-stop" && recoveries.Count < RejectionLimit)
                        recoveries.Add(Describe(item, rejection));
                }
                else if ((retry || continuous) && (!continuous || time.GetElapsedTime(item.Enqueued) < LateEvidenceLimit) &&
                         waiting.Count < LateEvidenceCapacity)
                {
                    // Allow the next buffer delivery to supply the missing lifecycle record.
                    waiting.Add(item);
                    return;
                }
                else
                {
                    if (waiting.Count >= LateEvidenceCapacity) lateEvidenceRejected++;
                    if (rejection.Reason == "no-identity") noIdentityBytes += item.Bytes;
                    else outsideLifetimeBytes += item.Bytes;
                    if (rejections.Count < RejectionLimit && rejectionKeys.Add((item.Pid, item.EventId, rejection.Reason)))
                    {
                        rejections.Add(Describe(item, rejection));
                    }
                    else rejectionOmissions++;
                }
            }
            totals.TryGetValue(key, out var prior);
            totals[key] = item.Upload ? (prior.Download, prior.Upload + item.Bytes) : (prior.Download + item.Bytes, prior.Upload);
        }
    }

    internal static AppTraffic[] LegacyTotals(IReadOnlyList<AppProcessTraffic> rows) =>
        rows.GroupBy(item => (item.ProcessId, item.Name))
            .Select(group => new AppTraffic(group.Key.ProcessId, group.Key.Name, group.Sum(row => row.Download), group.Sum(row => row.Upload)))
            .OrderByDescending(item => item.Download + item.Upload).ToArray();

    private static EtwAttributionRejection Describe(Observation item, Rejection decision) =>
        new(item.Pid, item.EventId, item.Upload, item.Bytes, item.Utc,
            decision.Lifetime?.TraceStartUtc, decision.Lifetime?.StopUtc,
            decision.Lifetime?.CreatedUtc ?? decision.LiveCreation,
            decision.Connection?.Open?.Utc, decision.Connection?.Close?.Utc, decision.Reason, decision.Witness);

    private void RecordLifetime(Observation item, long now)
    {
        if (!processes.TryGetValue(item.Pid, out var history))
        {
            if (lifetimeCount >= capacity) { lifetimeRejected++; return; }
            processes.Add(item.Pid, history = []);
        }
        var lifetime = history.Find(sample => sample.CreatedUtc == item.CreatedUtc);
        if (lifetime is null)
        {
            if (lifetimeCount >= capacity) { lifetimeRejected++; return; }
            lifetime = new Lifetime(item.CreatedUtc);
            history.Add(lifetime);
            lifetimeCount++;
        }
        if (item.Kind == Lifecycle.Stop)
        {
            lifetime.StopUtc = item.Utc;
            lifetime.RetiredAt ??= now;
            lifetime.Name ??= item.Name;
        }
        else if (item.Kind == Lifecycle.Start && lifetime.TraceStartUtc is null)
        {
            lifetime.TraceStartUtc = item.Utc;
            lifetime.Name = item.Name;
        }
        else lifetime.Name ??= item.Name;
    }

    private void RecordTcp(Observation item, long now)
    {
        var key = item.ConnectionKey;
        if (!tcp.TryGetValue(key, out var connection))
        {
            if (tcp.Count >= capacity) { connectionRejected++; return; }
            tcp.Add(key, connection = new TcpLifetime());
        }
        var boundary = new TcpBoundary(item.Utc, item.Connection.Id);
        if (item.Kind == Lifecycle.TcpOpen)
        {
            if (connection.Open is { } prior)
            {
                if (boundary == prior) return;
                connection.Ambiguous = true;
                if (item.Utc < prior.Utc)
                {
                    if (connection.FirstOpenUtc > item.Utc) connection.FirstOpenUtc = item.Utc;
                    return;
                }
            }
            connection.FirstOpenUtc ??= item.Utc;
            connection.Open = boundary;
            connection.Closes.RemoveAll(close => close.Utc < item.Utc);
        }
        else if ((connection.Open is null || connection.Open.Value.Utc <= item.Utc) && !connection.Closes.Contains(boundary))
        {
            if (connection.Closes.Count < 4 && !connection.Closes.Any(close => close.Utc == item.Utc))
                connection.Closes.Add(boundary);
            else connection.Ambiguous = true;
        }
        connection.ObservedAt = now;
    }

    private string? Resolve(Observation item, Dictionary<int, ProcessLifetime?> lookups, out DateTime creation, out Rejection rejection)
    {
        rejection = default;
        creation = default;
        Lifetime? known = null;
        Lifetime? future = null;
        var connection = item.Connection.IsKnown ? tcp.GetValueOrDefault(item.ConnectionKey) : null;
        if (processes.TryGetValue(item.Pid, out var history))
        {
            foreach (var lifetime in history)
            {
                if (lifetime.BeginUtc > item.Utc)
                {
                    if (future is null || lifetime.BeginUtc < future.BeginUtc) future = lifetime;
                }
                else if (known is null || known.BeginUtc < lifetime.BeginUtc) known = lifetime;
            }
            if (known is not null && history.Count > 1 && Ambiguous(history, known))
            {
                rejection = new("ambiguous-generation", known, connection);
                return null;
            }
            if (known is not null && connection?.FirstOpenUtc is { } opened && opened < known.BeginUtc &&
                history.Count > 1 && EarlierOwner(history, known, opened))
            {
                rejection = new("connection-before-generation", known, connection);
                return null;
            }
            if (known?.StopUtc is { } exited && item.Utc > exited)
            {
                var witness = TcpWitness(item, connection, known, exited, history);
                if (witness is "endpoint-tuple" or "connection-id")
                {
                    tcpLifetimeMatches++;
                    rejection = new("recovered-after-stop", known, connection, Witness: witness);
                    creation = known.CreatedUtc;
                    return known.Name!;
                }
                rejection = new("after-stop", known, connection, Witness: witness);
                return null;
            }
            if (known?.Name is { } name)
            {
                if (known.StopUtc.HasValue) retiredMatches++;
                creation = known.CreatedUtc;
                return name;
            }
        }
        if (!lookups.TryGetValue(item.Pid, out var live))
        {
            live = readProcess(item.Pid);
            lookups.Add(item.Pid, live);
        }
        if (live is { } active && active.StartedUtc <= item.Utc && (known is null || known.CreatedUtc == active.StartedUtc))
        {
            creation = active.StartedUtc;
            return active.Name;
        }
        if (known is null && future is not null) rejection = new("before-start", future, connection);
        else if (live is not null)
            rejection = new(live.StartedUtc > item.Utc ? "before-creation" : "live-generation-conflict", known, connection, live.StartedUtc);
        else rejection = new(known is null ? "no-identity" : "lifetime-without-identity", known, connection);
        return null;
    }

    private static bool Ambiguous(List<Lifetime> history, Lifetime known) =>
        history.Any(other => other != known && other.BeginUtc == known.BeginUtc);

    private static bool EarlierOwner(List<Lifetime> history, Lifetime known, DateTime opened) =>
        history.Any(other => other != known && other.TraceStartUtc <= opened && opened <= other.StopUtc);

    private static string TcpWitness(Observation measurement, TcpLifetime? connection, Lifetime owner, DateTime exited, List<Lifetime> history)
    {
        // Data delivered to or sent from a socket after its process stopped belongs to that generation only when
        // the same connection opened inside the generation and the data precedes the disconnect.
        if (measurement.EventId is not (10 or 11 or 26 or 27)) return "not-tcp-data";
        if (!measurement.Connection.IsKnown) return "data-identity-missing";
        if (connection?.Ambiguous == true) return "connection-key-reused-or-ambiguous";
        if (connection?.Open is not { } open) return "connection-open-missing";
        if (connection.Close is not { } close) return "connection-close-missing";
        if (owner.TraceStartUtc is not { } start || owner.Name is null) return "process-generation-unverified";
        if (open.Utc < start || open.Utc > exited) return "open-outside-process-lifetime";
        if (measurement.Utc >= close.Utc) return "data-at-or-after-disconnect";
        if (IdConflict(open.Id, measurement.Connection.Id) || connection.Closes.Any(end =>
            IdConflict(open.Id, end.Id) || IdConflict(close.Id, end.Id) || IdConflict(measurement.Connection.Id, end.Id)))
            return "conflicting-connection-id";
        if (history.Any(other => other != owner && !(other.StopUtc < open.Utc || other.BeginUtc > measurement.Utc)))
            return "conflicting-process-generation";
        return measurement.Connection.Endpoints.IsComplete ? "endpoint-tuple" : "connection-id";
    }

    private static bool IdConflict(uint first, uint second) => first != 0 && second != 0 && first != second;

    private sealed class Lifetime(DateTime createdUtc)
    {
        public DateTime CreatedUtc { get; } = createdUtc;
        public DateTime? TraceStartUtc { get; set; }
        public DateTime BeginUtc => TraceStartUtc ?? CreatedUtc;
        public DateTime? StopUtc { get; set; }
        public long? RetiredAt { get; set; }
        public string? Name { get; set; }
    }

    private sealed class TcpLifetime
    {
        public DateTime? FirstOpenUtc { get; set; }
        public TcpBoundary? Open { get; set; }
        public List<TcpBoundary> Closes { get; } = [];
        public TcpBoundary? Close => Closes.Count == 0 ? null : Closes.MinBy(close => close.Utc);
        public bool Ambiguous { get; set; }
        public long ObservedAt { get; set; }
    }

    private readonly record struct TcpBoundary(DateTime Utc, uint Id);
    private readonly record struct Rejection(string Reason, Lifetime? Lifetime, TcpLifetime? Connection, DateTime? LiveCreation = null,
        string? Witness = null);
    private enum Lifecycle { Start, Rundown, Stop, TcpOpen, TcpClose }
    private readonly record struct Observation(int Pid, DateTime Utc, DateTime CreatedUtc, string? Name, uint Bytes,
        bool Upload, Lifecycle Kind, int EventId = 0, TcpEventIdentity Connection = default, long Enqueued = 0)
    {
        public (int Pid, bool Ipv6, TcpEndpoints Endpoints, uint Id) ConnectionKey =>
            (Pid, EventId is >= 26 and <= 29, Connection.Endpoints, Connection.Endpoints.IsComplete ? 0 : Connection.Id);
    }
}
