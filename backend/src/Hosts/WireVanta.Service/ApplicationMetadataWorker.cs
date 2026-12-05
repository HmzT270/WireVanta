using System.Security.Cryptography;
using System.Text;
using System.Threading.Channels;
using WireVanta.Abstractions;
using WireVanta.Persistence;
using WireVanta.Platform.Windows;

namespace WireVanta.Service;

internal sealed class ApplicationMetadataWorker(SqliteStore store, ILogger<ApplicationMetadataWorker> logger)
    : BackgroundService, IApplicationMetadata
{
    private const int CacheLimit = 2048;
    private readonly object gate = new();
    private readonly Dictionary<(int Pid, long Created), ApplicationMetadata?> cache = [];
    private readonly Queue<(int Pid, long Created)> order = [];
    private readonly HashSet<(int Pid, long Created)> queued = [];
    private readonly Dictionary<string, string?> icons = new(StringComparer.Ordinal);
    private readonly Queue<string> iconOrder = [];
    private readonly HashSet<string> iconReads = new(StringComparer.Ordinal);
    private readonly Channel<(int Pid, long Created)> work =
        Channel.CreateBounded<(int, long)>(new BoundedChannelOptions(256) { FullMode = BoundedChannelFullMode.Wait });

    public ApplicationMetadata? FindOrSchedule(AppProcessTraffic process)
    {
        if (process.ProcessId <= 0 || process.CreatedFileTime <= 0) return null;
        var key = (process.ProcessId, process.CreatedFileTime);
        lock (gate)
        {
            if (cache.TryGetValue(key, out var cached)) return cached;
            if (queued.Count < 256 && !queued.Contains(key) && work.Writer.TryWrite(key)) queued.Add(key);
            return null;
        }
    }

    public string? ReadIcon(string identity)
    {
        lock (gate) return icons.GetValueOrDefault(identity);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var secret = await store.ReadApplicationIdentityKeyAsync(stoppingToken);
        try
        {
            await Task.WhenAll(Consume(secret, stoppingToken), Consume(secret, stoppingToken));
        }
        finally
        {
            CryptographicOperations.ZeroMemory(secret);
        }
    }

    private async Task Consume(byte[] secret, CancellationToken token)
    {
        await foreach (var owner in work.Reader.ReadAllAsync(token))
        {
            ApplicationMetadata? result = null;
            try
            {
                var executable = FirewallPolicy.ReadLiveProcessImage(owner.Pid, out _);
                if (executable is { } image && image.Created == owner.Created &&
                    Path.GetPathRoot(image.Path) is { Length: > 0 } root && new DriveInfo(root).DriveType == DriveType.Fixed)
                {
                    var id = Convert.ToHexString(HMACSHA256.HashData(secret, Encoding.UTF8.GetBytes(image.Path)));
                    result = new ApplicationMetadata(id, Path.GetFileNameWithoutExtension(image.Path));
                    PopulateIcon(id, image.Path);
                }
            }
            catch (Exception ex) when (ex is IOException or System.ComponentModel.Win32Exception or ArgumentException)
            {
                logger.LogDebug("Application metadata could not be read ({Failure}).", ex.GetType().Name);
            }
            lock (gate)
            {
                queued.Remove(owner);
                if (cache.Count >= CacheLimit) cache.Remove(order.Dequeue());
                cache.Add(owner, result);
                order.Enqueue(owner);
            }
        }
    }

    private void PopulateIcon(string id, string path)
    {
        lock (gate)
        {
            if (icons.ContainsKey(id) || !iconReads.Add(id)) return;
        }
        string? icon = null;
        try
        {
            icon = WindowsExecutableIcon.Read(path);
        }
        finally
        {
            lock (gate)
            {
                iconReads.Remove(id);
                if (icons.Count >= 256) icons.Remove(iconOrder.Dequeue());
                icons.Add(id, icon);
                iconOrder.Enqueue(id);
            }
        }
    }
}
