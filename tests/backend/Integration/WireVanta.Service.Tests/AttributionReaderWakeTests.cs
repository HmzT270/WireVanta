using WireVanta.Platform.Windows;
using Xunit;

namespace WireVanta.Service.Tests;

public sealed class AttributionReaderWakeTests
{
    [Fact]
    public void StalePulseLeavesTheReaderPublishedForTheNextWrite()
    {
        // A writer can read the reader's flag in one wait round and clear it in the next. Its pulse
        // then wakes the reader for an event that was already drained. Before the fix the reader
        // waited again without republishing, so every later write skipped the pulse. The idle
        // recheck is disabled to isolate the handshake from the bounded fallback.
        var now = DateTime.UnixEpoch.AddMinutes(1);
        var queue = new ApplicationAttribution(_ => new ProcessLifetime(DateTime.UnixEpoch, "fixture"), capacity: 64,
            idleRecheck: Timeout.InfiniteTimeSpan);
        long drained = 0;
        var reader = new Thread(() =>
        {
            while (queue.WaitForWork())
            {
                queue.Drain("ready", 0, continuous: true);
                Interlocked.Increment(ref drained);
            }
        })
        { IsBackground = true };
        reader.Start();

        Assert.True(SpinWait.SpinUntil(() => queue.ReaderPublished, TimeSpan.FromSeconds(5)));
        queue.WakeReader();
        Assert.True(SpinWait.SpinUntil(() => queue.ReaderPublished, TimeSpan.FromSeconds(5)));
        Assert.Equal(0, Interlocked.Read(ref drained));

        queue.Measure(7, now, 1_400, upload: true);
        Assert.True(SpinWait.SpinUntil(() => Interlocked.Read(ref drained) == 1 && !queue.HasQueuedEvents, TimeSpan.FromSeconds(5)));

        queue.Complete();
        Assert.True(reader.Join(TimeSpan.FromSeconds(5)));
        Assert.Equal(0, queue.QueueLost);
    }
}
