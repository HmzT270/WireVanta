using WireVanta.Abstractions;

namespace WireVanta.Platform.Windows;

public sealed class WindowsConnectionObservations : IConnectionObservationSource
{
    private readonly object gate = new();
    private ConnectionObservation? last;
    private long captured;

    public ConnectionObservation Read()
    {
        lock (gate)
        {
            var clock = TimeProvider.System;
            if (last is not null && clock.GetElapsedTime(captured) < TimeSpan.FromSeconds(1))
                return last;
            var started = clock.GetUtcNow().UtcDateTime.ToFileTimeUtc();
            var rows = WindowsNetwork.ReadConnections(out _, out var truncated, 16_384);
            captured = clock.GetTimestamp();
            return last = new(clock.GetUtcNow().ToUnixTimeMilliseconds(), rows, truncated, started);
        }
    }

    public ConnectionOwner? ReadOwner(int processId, long observedFromFileTime) =>
        observedFromFileTime > 0 && FirewallPolicy.ReadLiveProcessImage(processId, out _) is { } image &&
        image.Created < observedFromFileTime
            ? new(Path.GetFileNameWithoutExtension(image.Path), image.Created)
            : null;
}
