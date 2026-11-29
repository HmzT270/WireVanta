using System.Text;
using System.Text.Json;
using WireVanta.Abstractions;
using WireVanta.IPC.Server;
using WireVanta.Persistence;
using WireVanta.Platform.Windows;
using Xunit;

namespace WireVanta.Service.Tests;

public sealed class OperationsTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "WireVanta operations " + Guid.NewGuid().ToString("N"));

    [Fact]
    public void ReportQuotesUnsafeCsvCellsAndPreservesExactJsonBytes()
    {
        var usage = new UsageWindow([new UsagePoint(900_000, 9007199254740993, 4, 1)], 9007199254740993, 4, 1);
        var label = " \t=1+\"2\"\n3";
        var csv = Encoding.UTF8.GetString(UsageReport.Render(usage, "csv", label));
        Assert.Contains("\"' \t=1+\"\"2\"\" 3\"", csv);
        Assert.Contains(",9007199254740993,4,1", csv);
        using var json = JsonDocument.Parse(UsageReport.Render(usage, "json", "adapter"));
        Assert.Equal("adapter", json.RootElement.GetProperty("source").GetString());
        Assert.Equal("9007199254740993", json.RootElement.GetProperty("points")[0].GetProperty("downloadBytes").GetString());
    }

    [Fact]
    public async Task CancelAndDiskErrorsPreserveExistingExport()
    {
        Directory.CreateDirectory(root);
        var file = Path.Combine(root, "usage.csv");
        await File.WriteAllTextAsync(file, "existing");
        using var cancel = new CancellationTokenSource();
        cancel.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => AtomicReportFile.SaveAsync(file, Chunks(), cancel.Token));
        await Assert.ThrowsAsync<DirectoryNotFoundException>(() =>
            AtomicReportFile.SaveAsync(Path.Combine(root, "missing", "usage.csv"), Chunks(), CancellationToken.None));
        Assert.Equal("existing", await File.ReadAllTextAsync(file));
        Assert.Single(Directory.EnumerateFiles(root));
        await AtomicReportFile.SaveAsync(file, Chunks(), CancellationToken.None);
        Assert.Equal("report", await File.ReadAllTextAsync(file));
    }

    [Fact]
    public async Task DiagnosticHistoryAndNotificationReceiptsAreUserScoped()
    {
        using var store = new SqliteStore(root);
        await store.InitializeAsync(CancellationToken.None);
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var diagnostic = new DiagnosticRecord("run", now, "ready", "timeout", "skipped", null);
        await store.SaveDiagnosticAsync("reader", diagnostic, CancellationToken.None);
        Assert.Equal(diagnostic, Assert.Single(await store.ReadDiagnosticsAsync("reader", CancellationToken.None)));
        Assert.Empty(await store.ReadDiagnosticsAsync("other", CancellationToken.None));

        var policy = new QuotaPolicy("nic", 100, "daily", 1, "UTC", 0, 0, 1);
        await store.RecordThresholdsAsync("reader", policy, new QuotaPeriod(now - 60_000, now + 60_000, 100, "UTC"), 77, now, CancellationToken.None);
        var notice = Assert.Single(await store.ReadNotificationsAsync("reader", CancellationToken.None));
        Assert.Equal("75", notice.Code);
        Assert.False(notice.Read);
        Assert.Empty(await store.ReadNotificationsAsync("other", CancellationToken.None));
        await store.MarkReadAsync("reader", notice.Id, CancellationToken.None);
        await store.MarkReadAsync("reader", notice.Id, CancellationToken.None);
        Assert.True(Assert.Single(await store.ReadNotificationsAsync("reader", CancellationToken.None)).Read);
    }

    private static async IAsyncEnumerable<ReadOnlyMemory<byte>> Chunks()
    {
        await Task.Yield();
        yield return "report"u8.ToArray();
    }

    public void Dispose()
    {
        if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
    }
}
