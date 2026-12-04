using System.Threading.Channels;
using WireVanta.Abstractions;

namespace WireVanta.Service;

internal sealed class TrafficUsageWriter
{
    internal const int BucketLimit = 500;
    private readonly Channel<(long Minute, UsageDelta Delta)[]> batches =
        Channel.CreateBounded<(long, UsageDelta)[]>(new BoundedChannelOptions(4)
        {
            SingleReader = true,
            SingleWriter = true,
            FullMode = BoundedChannelFullMode.Wait
        });
    private long lostBuckets;

    internal long LostBuckets => Interlocked.Read(ref lostBuckets);
    internal void RecordLoss(int count) => Interlocked.Add(ref lostBuckets, count);
    internal void Complete() => batches.Writer.TryComplete();
    internal bool TryEnqueue((long Minute, UsageDelta Delta)[] batch) => batches.Writer.TryWrite(batch);
    internal ValueTask EnqueueAsync((long Minute, UsageDelta Delta)[] batch, CancellationToken token) =>
        batches.Writer.WriteAsync(batch, token);

    internal async Task RunAsync(Func<IReadOnlyList<(long Minute, UsageDelta Delta)>, CancellationToken, Task> write,
        Action<Exception> failed, CancellationToken cancellationToken)
    {
        await foreach (var batch in batches.Reader.ReadAllAsync(CancellationToken.None))
        {
            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                await write(batch, cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException || cancellationToken.IsCancellationRequested)
            {
                RecordLoss(batch.Length);
                if (ex is not OperationCanceledException) failed(ex);
            }
        }
    }
}
