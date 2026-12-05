using System.Globalization;
using System.Security.Cryptography;
using Grpc.Core;

namespace WireVanta.IPC.Server;

internal sealed record ObservationWindow<T>(
    long ObservedUtcMs, int ObservedCount, IReadOnlyList<T> Matched, bool Truncated, string SourceState, int EstimatedBytes);

internal sealed record ObservationPage<T>(ObservationWindow<T> Window, IReadOnlyList<T> Rows, string NextCursor, string PreviousCursor);

internal sealed class ObservationPages<T>(TimeProvider clock, int cacheBudget)
{
    private const int WindowLimit = 2;
    private static readonly TimeSpan Lifetime = TimeSpan.FromSeconds(15);
    private readonly object gate = new();
    private readonly List<CachedWindow> windows = [];

    internal ObservationPage<T> Read(string sid, string query, int pageSize, string cursor, Func<ObservationWindow<T>> capture)
    {
        if (pageSize is < 1 or > 100)
            throw new RpcException(new Status(StatusCode.InvalidArgument, "INVALID_ARGUMENT"));

        lock (gate)
        {
            var now = clock.GetTimestamp();
            windows.RemoveAll(item => clock.GetElapsedTime(item.Created, now) >= Lifetime);
            CachedWindow cached;
            var offset = 0;
            if (cursor.Length > 0)
            {
                cached = ReadCursor(sid, query, pageSize, cursor, out offset);
            }
            else
            {
                var window = capture();
                if (window.EstimatedBytes > cacheBudget)
                    throw new RpcException(new Status(StatusCode.ResourceExhausted, "OBSERVATION_BUDGET"));
                cached = new CachedWindow(Convert.ToHexString(RandomNumberGenerator.GetBytes(16)), sid, query, pageSize,
                    clock.GetTimestamp(), window);
                if (window.Matched.Count > pageSize)
                {
                    while (windows.Count >= WindowLimit || windows.Sum(item => item.Window.EstimatedBytes) + window.EstimatedBytes > cacheBudget)
                        windows.RemoveAt(0);
                    windows.Add(cached);
                }
            }

            var page = cached.Window.Matched.Skip(offset).Take(pageSize).ToArray();
            var nextOffset = offset + page.Length;
            var next = nextOffset < cached.Window.Matched.Count
                ? CursorAt(cached, nextOffset)
                : "";
            return new ObservationPage<T>(cached.Window, page, next, offset > 0 ? CursorAt(cached, offset - pageSize) : "");
        }
    }

    private CachedWindow ReadCursor(string sid, string query, int pageSize, string cursor, out int offset)
    {
        if (cursor.Length is < 34 or > 40 || cursor[32] != '.' ||
            !int.TryParse(cursor.AsSpan(33), NumberStyles.None, CultureInfo.InvariantCulture, out offset) ||
            offset < 0 || offset % pageSize != 0)
            throw new RpcException(new Status(StatusCode.InvalidArgument, "INVALID_CURSOR"));

        var id = cursor[..32];
        var window = windows.Find(item => item.Id == id && item.Sid == sid && item.Query == query && item.PageSize == pageSize);
        if (window is null || offset >= window.Window.Matched.Count)
            throw new RpcException(new Status(StatusCode.FailedPrecondition, "OBSERVATION_EXPIRED"));
        return window;
    }

    private static string CursorAt(CachedWindow window, int offset) =>
        string.Concat(window.Id, ".", offset.ToString(CultureInfo.InvariantCulture));

    private sealed record CachedWindow(string Id, string Sid, string Query, int PageSize, long Created, ObservationWindow<T> Window);
}
