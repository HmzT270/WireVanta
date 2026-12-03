using System.Threading.Channels;
using WireVanta.Abstractions;

namespace WireVanta.Platform.Windows;

internal sealed record ProcessLifetime(DateTime StartedUtc, string Name);

internal sealed class ApplicationAttribution(Func<int, ProcessLifetime?> readProcess, int capacity = 16384, TimeProvider? clock = null)
{
    private static readonly TimeSpan ClosedRetention = TimeSpan.FromSeconds(10);
    private const int RejectionLimit = 32;
    private readonly Channel<Observation> queue = Channel.CreateBounded<Observation>(
        new BoundedChannelOptions(capacity) { SingleReader = true, SingleWriter = true, FullMode = BoundedChannelFullMode.Wait });
    private readonly Dictionary<int, List<Lifetime>> processes = [];
    private readonly Dictionary<(int Pid, bool Ipv6, TcpEndpoints Endpoints, uint Id), TcpLifetime> tcp = [];
    private readonly List<EtwAttributionRejection> rejections = [];
    private readonly List<EtwAttributionRejection> recoveries = [];
    private readonly HashSet<(int Pid, int EventId, string Reason)> rejectionKeys = [];
    private readonly List<Observation> batch = [];
    private readonly List<Observation> waiting = [];
    private int lifetimeCount;
    private long queueLost;
    private long previousQueueLost;
    private long previousEtwLost;
    private long retiredMatches, lateMatches, noPidBytes, noIdentityBytes, outsideLifetimeBytes, lossBytes;
    private long tcpLifetimeMatches, rejectionOmissions;

    public string Diagnostics => FormattableString.Invariant(
        $"retiredMatches={retiredMatches}; lateMatches={lateMatches}; noPidBytes={noPidBytes}; noIdentityBytes={noIdentityBytes}; outsideLifetimeBytes={outsideLifetimeBytes}; tcpLifetimeMatches={tcpLifetimeMatches}; rejectionOmissions={rejectionOmissions}; lossBytes={lossBytes}; waiting={waiting.Count}");

    public IReadOnlyList<EtwAttributionRejection> Rejections { get; private set; } = [];
    public IReadOnlyList<EtwAttributionRejection> Recoveries { get; private set; } = [];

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
        if (!queue.Writer.TryWrite(observation)) Interlocked.Increment(ref queueLost);
    }

    public (IReadOnlyList<AppTraffic> Applications, string Status, long EtwLost, long QueueLost) Drain(string status, long etwLost)
    {
        var time = clock ?? TimeProvider.System;
        var now = time.GetTimestamp();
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

        var totals = new Dictionary<(int Pid, string Name), (long Download, long Upload)>();
        var lookups = new Dictionary<int, ProcessLifetime?>();
        rejections.Clear();
        recoveries.Clear();
        rejectionKeys.Clear();
        batch.Clear();
        for (var index = 0; index < capacity && queue.Reader.TryRead(out var row); index++)
        {
            batch.Add(row);
        }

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

        foreach (var item in waiting) Account(item, retry: false);
        waiting.Clear();
        foreach (var item in batch)
        {
            if (item.Bytes > 0) Account(item, retry: true);
        }

        lost = Interlocked.Read(ref queueLost);
        if (lost != previousQueueLost || etwLost != previousEtwLost)
        {
            processes.Clear();
            tcp.Clear();
            rejections.Clear();
            recoveries.Clear();
            lifetimeCount = 0;
            var sent = totals.Values.Sum(item => item.Upload) + waiting.Where(item => item.Upload).Sum(item => (long)item.Bytes);
            var received = totals.Values.Sum(item => item.Download) + waiting.Where(item => !item.Upload).Sum(item => (long)item.Bytes);
            totals.Clear();
            waiting.Clear();
            if (sent != 0 || received != 0) totals.Add((0, "Unknown"), (received, sent));
            if (!newLoss) lossBytes += sent + received;
            previousQueueLost = lost;
            previousEtwLost = etwLost;
        }

        var apps = totals.Select(item => new AppTraffic(item.Key.Pid, item.Key.Name, item.Value.Download, item.Value.Upload))
            .OrderByDescending(item => item.Download + item.Upload).ToArray();
        Rejections = rejections.Count == 0 ? [] : rejections.ToArray();
        Recoveries = recoveries.Count == 0 ? [] : recoveries.ToArray();
        return (apps, status == "ready" && (etwLost > 0 || lost > 0) ? "degraded" : status, etwLost, lost);

        void Account(Observation item, bool retry)
        {
            var key = (Pid: 0, Name: "Unknown");
            if (newLoss) lossBytes += item.Bytes;
            else if (item.Pid <= 0) noPidBytes += item.Bytes;
            else
            {
                var name = Resolve(item, lookups, out var rejection);
                if (name is not null)
                {
                    key = (item.Pid, name);
                    if (!retry) lateMatches++;
                    if (rejection.Reason == "recovered-after-stop" && recoveries.Count < RejectionLimit)
                        recoveries.Add(Describe(item, rejection));
                }
                else if (retry)
                {
                    // Allow the next buffer delivery to supply the missing lifecycle record.
                    waiting.Add(item);
                    return;
                }
                else
                {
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

    private static EtwAttributionRejection Describe(Observation item, Rejection decision) =>
        new(item.Pid, item.EventId, item.Upload, item.Bytes, item.Utc,
            decision.Lifetime?.TraceStartUtc, decision.Lifetime?.StopUtc,
            decision.Lifetime?.CreatedUtc ?? decision.LiveCreation,
            decision.Connection?.Open?.Utc, decision.Connection?.Close?.Utc, decision.Reason, decision.Witness);

    private void RecordLifetime(Observation item, long now)
    {
        if (!processes.TryGetValue(item.Pid, out var history))
        {
            if (lifetimeCount >= capacity) return;
            processes.Add(item.Pid, history = []);
        }
        var lifetime = history.Find(sample => sample.CreatedUtc == item.CreatedUtc);
        if (lifetime is null)
        {
            if (lifetimeCount >= capacity) return;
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
            if (tcp.Count >= capacity) return;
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

    private string? Resolve(Observation item, Dictionary<int, ProcessLifetime?> lookups, out Rejection rejection)
    {
        rejection = default;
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
            if (known is not null && history.Any(lifetime => lifetime != known && lifetime.BeginUtc == known.BeginUtc))
            {
                rejection = new("ambiguous-generation", known, connection);
                return null;
            }
            if (known is not null && connection?.FirstOpenUtc is { } opened && opened < known.BeginUtc &&
                history.Any(prior => prior != known && prior.TraceStartUtc <= opened && opened <= prior.StopUtc))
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
                    return known.Name!;
                }
                rejection = new("after-stop", known, connection, Witness: witness);
                return null;
            }
            if (known?.Name is { } name)
            {
                if (known.StopUtc.HasValue) retiredMatches++;
                return name;
            }
        }
        if (!lookups.TryGetValue(item.Pid, out var live))
        {
            live = readProcess(item.Pid);
            lookups.Add(item.Pid, live);
        }
        if (live is { } active && active.StartedUtc <= item.Utc && (known is null || known.CreatedUtc == active.StartedUtc))
            return active.Name;
        if (known is null && future is not null) rejection = new("before-start", future, connection);
        else if (live is not null)
            rejection = new(live.StartedUtc > item.Utc ? "before-creation" : "live-generation-conflict", known, connection, live.StartedUtc);
        else rejection = new(known is null ? "no-identity" : "lifetime-without-identity", known, connection);
        return null;
    }

    private static string TcpWitness(Observation measurement, TcpLifetime? connection, Lifetime owner, DateTime exited, List<Lifetime> history)
    {
        if (measurement.EventId is not (10 or 26)) return "not-tcp-send";
        if (!measurement.Connection.IsKnown) return "send-identity-missing";
        if (connection?.Ambiguous == true) return "connection-key-reused-or-ambiguous";
        if (connection?.Open is not { } open) return "connection-open-missing";
        if (connection.Close is not { } close) return "connection-close-missing";
        if (owner.TraceStartUtc is not { } start || owner.Name is null) return "process-generation-unverified";
        if (open.Utc < start || open.Utc > exited) return "open-outside-process-lifetime";
        if (measurement.Utc >= close.Utc) return "send-at-or-after-disconnect";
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
        bool Upload, Lifecycle Kind, int EventId = 0, TcpEventIdentity Connection = default)
    {
        public (int Pid, bool Ipv6, TcpEndpoints Endpoints, uint Id) ConnectionKey =>
            (Pid, EventId is >= 26 and <= 29, Connection.Endpoints, Connection.Endpoints.IsComplete ? 0 : Connection.Id);
    }
}
