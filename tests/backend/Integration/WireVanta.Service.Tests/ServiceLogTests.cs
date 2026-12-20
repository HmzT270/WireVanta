using Serilog;
using WireVanta.Contracts;
using WireVanta.IPC.Client;
using Xunit;

namespace WireVanta.Service.Tests;

public sealed class ServiceLogTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "WireVanta log " + Guid.NewGuid().ToString("N"));

    [Fact]
    public async Task PollingOverTheNamedPipeDoesNotWriteARecordPerRequest()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        using (var host = ServiceHost.Build(["--data-dir", root]))
        {
            await host.StartAsync(timeout.Token);
            using var client = new LocalHealthClient(PipeAddress.ForDevelopment(root));
            for (var index = 0; index < 200; index++) await client.GetTelemetryAsync(timeout.Token);
            await host.StopAsync(timeout.Token);
        }
        var records = Directory.EnumerateFiles(Path.Combine(root, "Logs")).SelectMany(File.ReadAllLines).ToArray();
        Assert.Contains(records, record => record.Contains("WIREVANTA_READY", StringComparison.Ordinal));
        Assert.Contains(records, record => record.Contains("WIREVANTA_STOPPED", StringComparison.Ordinal));
        Assert.True(records.Length < 50, $"{records.Length} records for 200 requests.");
    }

    [Fact]
    public async Task HostsInOneProcessWriteAndCloseTheirOwnLog()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        var first = Path.Combine(root, "first");
        var second = Path.Combine(root, "second");
        using (var outer = ServiceHost.Build(["--data-dir", first]))
        {
            await outer.StartAsync(timeout.Token);
            using (var inner = ServiceHost.Build(["--data-dir", second]))
            {
                await inner.StartAsync(timeout.Token);
                await inner.StopAsync(timeout.Token);
            }
            await outer.StopAsync(timeout.Token);
        }
        foreach (var directory in new[] { first, second })
        {
            var records = File.ReadAllLines(Assert.Single(Directory.GetFiles(Path.Combine(directory, "Logs"))));
            Assert.Single(records, record => record.Contains("WIREVANTA_READY", StringComparison.Ordinal));
            Assert.Single(records, record => record.Contains("WIREVANTA_STOPPED", StringComparison.Ordinal));
        }
    }

    [Fact]
    public void RotationKeepsTheNewestRecordsWithinTheTotalBudgetAndLeavesOtherFiles()
    {
        Directory.CreateDirectory(root);
        var foreign = Path.Combine(root, "user-notes.log");
        File.WriteAllText(foreign, "keep");
        var old = Path.Combine(root, "wirevanta-20200101.log");
        File.WriteAllText(old, "old");
        var text = new string('x', 16 * 1024);
        var records = (int)(ServiceLog.TotalBudgetBytes * 13 / 10 / text.Length);
        using (var logger = ServiceLog.Configure(new LoggerConfiguration(), root).CreateLogger())
        {
            for (var index = 0; index < records; index++) logger.Warning("{Index} {Text}", index, text);
        }
        var files = new DirectoryInfo(root).GetFiles("wirevanta-*.log");
        Assert.Equal(ServiceLog.RetainedFiles, files.Length);
        Assert.InRange(files.Sum(file => file.Length), ServiceLog.TotalBudgetBytes / 2, ServiceLog.TotalBudgetBytes);
        Assert.False(File.Exists(old));
        Assert.Equal("keep", File.ReadAllText(foreign));
        Assert.Contains(files, file => File.ReadLines(file.FullName).Last().Contains($"[WRN] {records - 1} ", StringComparison.Ordinal));
    }

    [Fact]
    public void RestartAppendsAndALockedFileDoesNotStopLogging()
    {
        Write("first");
        Write("second");
        var file = Assert.Single(Directory.GetFiles(root));
        Assert.Equal(2, File.ReadAllLines(file).Length);

        using (new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.None)) Write("third");
        Assert.Equal(2, Directory.GetFiles(root).Length);
        Assert.Contains("third", File.ReadAllText(Directory.GetFiles(root).Single(path => path != file)), StringComparison.Ordinal);

        using var live = ServiceLog.Configure(new LoggerConfiguration(), root).CreateLogger();
        live.Information("fourth");
        using var reader = new StreamReader(new FileStream(Directory.GetFiles(root).Single(path => path != file),
            FileMode.Open, FileAccess.Read, FileShare.ReadWrite));
        Assert.Contains("fourth", reader.ReadToEnd(), StringComparison.Ordinal);
    }

    private void Write(string text)
    {
        using var logger = ServiceLog.Configure(new LoggerConfiguration(), root).CreateLogger();
        logger.Information("{Text}", text);
    }

    public void Dispose()
    {
        if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
    }
}
