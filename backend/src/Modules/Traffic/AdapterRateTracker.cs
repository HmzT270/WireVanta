using WireVanta.Abstractions;

namespace WireVanta.Modules.Traffic;

public sealed class AdapterRateTracker
{
    private Dictionary<string, InterfaceCounters> previous = new(StringComparer.Ordinal);
    private long? priorTimestamp;

    public (IReadOnlyList<AdapterTraffic> Adapters, IReadOnlyList<UsageDelta> Usage) Observe(
        IReadOnlyList<InterfaceCounters> current, long timestamp, TimeProvider clock)
    {
        var seconds = priorTimestamp is { } prior ? clock.GetElapsedTime(prior, timestamp).TotalSeconds : 0;
        var rates = new List<AdapterTraffic>(current.Count);
        var usage = new List<UsageDelta>(current.Count);
        foreach (var adapter in current)
        {
            double? receiveRate = null;
            double? sendRate = null;
            if (seconds is > 0 and <= 5 && adapter.Up && previous.TryGetValue(adapter.Id, out var last) &&
                last.Up && adapter.Received >= last.Received && adapter.Sent >= last.Sent)
            {
                var received = adapter.Received - last.Received;
                var sent = adapter.Sent - last.Sent;
                receiveRate = received / seconds;
                sendRate = sent / seconds;
                if (received != 0 || sent != 0)
                {
                    usage.Add(new UsageDelta("adapter", adapter.Id, adapter.Name, received, sent));
                }
            }
            rates.Add(new AdapterTraffic(adapter, receiveRate, sendRate));
        }

        priorTimestamp = timestamp;
        previous = current.ToDictionary(item => item.Id, StringComparer.Ordinal);
        return (rates, usage);
    }

    public void Reset()
    {
        previous.Clear();
        priorTimestamp = null;
    }
}

public sealed class TrafficState : ITrafficReader
{
    private volatile TrafficFrame current = TrafficFrame.Empty;
    public TrafficFrame Current => current;
    public void Publish(TrafficFrame frame) => current = frame;
}
