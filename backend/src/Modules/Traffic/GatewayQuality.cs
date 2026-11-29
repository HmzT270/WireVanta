using WireVanta.Abstractions;

namespace WireVanta.Modules.Traffic;

public sealed class GatewayQuality
{
    private readonly Queue<QualitySample> samples = new(20);
    private string adapter = "";
    private string target = "";
    private int failureRun;
    private int successRun;
    private long? opened;
    private long lastSample;

    public QualityState Reset(string status)
    {
        samples.Clear();
        adapter = "";
        target = "";
        failureRun = 0;
        successRun = 0;
        opened = null;
        lastSample = 0;
        return QualityState.Empty(status);
    }

    public QualityState Observe(string adapterId, string address, long now, double? roundTripMs)
    {
        if (adapter != adapterId || target != address || now - lastSample is < 0 or > 60_000)
        {
            Reset("starting");
            adapter = adapterId;
            target = address;
        }
        lastSample = now;
        if (samples.Count == 20)
        {
            samples.Dequeue();
        }
        samples.Enqueue(new QualitySample(now, roundTripMs));

        failureRun = roundTripMs is null ? Math.Min(failureRun + 1, 3) : 0;
        successRun = roundTripMs is null ? 0 : Math.Min(successRun + 1, 2);
        if (failureRun == 3) opened ??= now;
        var recovered = successRun == 2 && opened is not null;
        if (recovered) opened = null;

        var previous = (double?)null;
        var differences = new List<double>(19);
        var timeouts = 0;
        foreach (var sample in samples)
        {
            if (sample.RoundTripMs is null) timeouts++;
            if (previous is { } left && sample.RoundTripMs is { } right) differences.Add(Math.Abs(right - left));
            previous = sample.RoundTripMs;
        }
        return new QualityState("ready", adapter, target, roundTripMs,
            differences.Count == 0 ? null : differences.Average(),
            100d * timeouts / samples.Count, opened, samples.ToArray(), recovered);
    }
}
