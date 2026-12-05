using Grpc.Core;
using System.Buffers.Binary;
using System.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using WireVanta.Abstractions;
using WireVanta.Contracts.V1;
using WireVanta.IPC.Server;
using WireVanta.Modules.Traffic;
using WireVanta.Persistence;
using WireVanta.Platform.Windows;
using Xunit;

namespace WireVanta.Service.Tests;

public sealed class ObservationPagesTests
{
    [Fact]
    public async Task LiveMetadataRequiresTheExactProcessGenerationAndDoesNotExposeItsImagePath()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(8));
        var token = timeout.Token;
        var data = Path.Combine(Path.GetTempPath(), "WireVanta-Metadata-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(data);
        try
        {
            using var store = new SqliteStore(data);
            await store.InitializeAsync(token);
            using var worker = new ApplicationMetadataWorker(store, NullLogger<ApplicationMetadataWorker>.Instance);
            await worker.StartAsync(token);
            using var process = Process.GetCurrentProcess();
            var creation = process.StartTime.ToUniversalTime().ToFileTimeUtc();
            var exact = new AppProcessTraffic(process.Id, "event-label", creation, 0, 1);
            Assert.Null(worker.FindOrSchedule(exact with { CreatedFileTime = 0 }));
            Assert.Null(worker.FindOrSchedule(exact with { CreatedFileTime = creation + 1 }));
            ApplicationMetadata? verified;
            while ((verified = worker.FindOrSchedule(exact)) is null) await Task.Delay(10, token);
            Assert.Matches("^[0-9A-F]{64}$", verified.Id);
            Assert.Equal(Path.GetFileNameWithoutExtension(Environment.ProcessPath), verified.DisplayName, ignoreCase: true);
            Assert.Equal(verified, worker.FindOrSchedule(exact));
            Assert.Null(worker.FindOrSchedule(exact with { CreatedFileTime = creation + 1 }));
            Assert.Null(worker.ReadIcon("unknown-identity"));
            await worker.StopAsync(token);
        }
        finally { Directory.Delete(data, recursive: true); }
    }

    [Fact]
    public void WindowsIconIsABoundedBitmapAndRejectsNetworkPathsBeforeFileAccess()
    {
        const string media = "data:image/bmp;base64,";
        var image = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");
        var icon = Assert.IsType<string>(WindowsExecutableIcon.Read(image));
        Assert.StartsWith(media, icon, StringComparison.Ordinal);
        var bytes = Convert.FromBase64String(icon[media.Length..]);
        Assert.Equal(122 + 32 * 32 * 4, bytes.Length);
        Assert.Equal(32, BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(18)));
        Assert.Equal(-32, BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(22)));
        Assert.Equal(bytes.Length, BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(2)));
        Assert.Null(WindowsExecutableIcon.Read(@"\\invalid\share\fixture.exe"));
        Assert.Null(WindowsExecutableIcon.Read(@"\\a"));
        Assert.Null(WindowsExecutableIcon.Read("fixture.exe"));
        var windowsRoot = Path.GetPathRoot(image)!;
        var junction = Path.Combine(windowsRoot, "Documents and Settings");
        if (Directory.Exists(junction) && (File.GetAttributes(junction) & FileAttributes.ReparsePoint) != 0)
            Assert.Null(WindowsExecutableIcon.Read(Path.Combine(junction, "unread-file.exe")));
        var mounted = DriveInfo.GetDrives().Select(drive => char.ToUpperInvariant(drive.Name[0])).ToHashSet();
        var missingDrive = "ABCDEFGHIJKLMNOPQRSTUVWXYZ".FirstOrDefault(letter => !mounted.Contains(letter));
        if (missingDrive != default) Assert.Null(WindowsExecutableIcon.Read($@"{missingDrive}:\unread-file.exe"));
        var noIcon = Path.GetTempFileName();
        try { Assert.Null(WindowsExecutableIcon.Read(noIcon)); }
        finally { File.Delete(noIcon); }
    }

    [Fact]
    public void WindowsOnlySuppliesAConnectionOwnerWhenItsProcessPredatesTheSnapshot()
    {
        var source = new WindowsConnectionObservations();
        var current = Environment.ProcessId;
        var owner = source.ReadOwner(current, DateTime.UtcNow.ToFileTimeUtc());
        Assert.NotNull(owner);
        Assert.False(string.IsNullOrWhiteSpace(owner.Name));
        Assert.Null(source.ReadOwner(current, owner.CreatedFileTime));
        Assert.Null(source.ReadOwner(current, 0));
    }

    [Fact]
    public void GroupsOnlyVerifiedImageIdentitiesAndKeepsSameNameProcessesSeparate()
    {
        var traffic = new TrafficState();
        traffic.Publish(TrafficFrame.Empty with
        {
            ObservedUtcMs = 500,
            AttributionStatus = "ready",
            ObservedProcesses =
            [
                new(41, "browser", 100, 4, 2),
                new(42, "browser", 101, 5, 3),
                new(43, "browser", 102, 1, 0),
                new(41, "browser", 103, 8, 0)
            ]
        });
        var queries = new ObservationQueries(new ManualClock());
        var page = queries.Applications(new ObservationQuery { Search = "browser" }, "reader", traffic, new SampleMetadata());
        Assert.Equal(3u, page.Info.ObservedCount);
        var verified = Assert.Single(page.Items, row => row.ProcessCount == 2);
        Assert.True(verified.MetadataVerified);
        Assert.Equal("9", verified.Application.DownloadBytes);
        Assert.Equal(new[] { 41, 42 }, verified.Processes.Select(row => row.ProcessId));
        Assert.Contains(page.Items, row => row.Processes.SingleOrDefault(item => item.CreatedFileTime == 103) is not null &&
            !row.MetadataVerified && row.Id != verified.Id);
    }

    private sealed class SampleMetadata : IApplicationMetadata
    {
        public ApplicationMetadata? FindOrSchedule(AppProcessTraffic process) => process.CreatedFileTime switch
        {
            100 or 101 => new("verified-first", "browser"),
            102 => new("verified-second", "browser"),
            _ => null
        };
    }

    [Fact]
    public void ConnectionQueriesDistinguishPartialUnavailableAndVerifiedOwnerEvidence()
    {
        var traffic = new TrafficState();
        var query = new ObservationQueries(new ManualClock());
        var connection = new NetworkConnection(4, "TCP", "::1", 443, "::1", 50000, "Established");
        var source = new ConnectionFixture(new(75, [connection, connection with { State = "TimeWait" }], true, 9));
        Assert.Equal("starting", query.Connections(new(), "reader", traffic, source).Info.SourceState);
        traffic.Publish(TrafficFrame.Empty with { ConnectionStatus = "ready" });
        Assert.Equal("unavailable", query.Connections(new(), "reader", traffic, null).Info.SourceState);
        var listed = query.Connections(new ObservationQuery { Family = "6", Protocol = "TCP", Search = "::1" }, "reader", traffic, source);
        Assert.True(listed.Info.Truncated);
        Assert.Equal(75, listed.Info.ObservedUtcMs);
        Assert.Equal(2u, listed.Info.MatchedCount);
        Assert.Equal("fixture", Assert.Single(listed.Items, row => row.HasOwnerName).OwnerName);
        Assert.False(Assert.Single(listed.Items, row => row.Connection.State == "TimeWait").HasOwnerName);
        Assert.Empty(query.Connections(new ObservationQuery { Family = "4" }, "reader", traffic, source).Items);
        Assert.Empty(query.Connections(new ObservationQuery { Protocol = "UDP" }, "reader", traffic, source).Items);
        Assert.Empty(query.Connections(new ObservationQuery { ListenersOnly = true }, "reader", traffic, source).Items);
        Assert.Equal(StatusCode.InvalidArgument,
            Assert.Throws<RpcException>(() => query.Connections(new ObservationQuery { Sort = "name" }, "reader", traffic, source)).StatusCode);
        Assert.Equal(StatusCode.InvalidArgument,
            Assert.Throws<RpcException>(() => query.Applications(new ObservationQuery { Protocol = "TCP" }, "reader", traffic, null)).StatusCode);
    }

    private sealed class ConnectionFixture(ConnectionObservation observation) : IConnectionObservationSource
    {
        public ConnectionObservation Read() => observation;
        public ConnectionOwner? ReadOwner(int processId, long observedFromFileTime) =>
            (processId, observedFromFileTime) == (4, 9) ? new("fixture", 8) : null;
    }

    [Fact]
    public void CursorsBindReaderFiltersAndOriginalPageAndExpireByMonotonicTime()
    {
        var clock = new ManualClock();
        var pages = new ObservationPages<int>(clock, 500);
        var result = pages.Read("reader-a", "all", 2, "", Capture);
        Assert.Equal([1, 2], result.Rows);
        Assert.Empty(result.PreviousCursor);
        var next = pages.Read("reader-a", "all", 2, result.NextCursor, NeverCapture);
        Assert.Equal([3, 4], next.Rows);
        Assert.Equal([1, 2], pages.Read("reader-a", "all", 2, next.PreviousCursor, NeverCapture).Rows);
        Assert.Equal(StatusCode.FailedPrecondition,
            Assert.Throws<RpcException>(() => pages.Read("reader-b", "all", 2, result.NextCursor, NeverCapture)).StatusCode);
        Assert.Equal(StatusCode.FailedPrecondition,
            Assert.Throws<RpcException>(() => pages.Read("reader-a", "other", 2, result.NextCursor, NeverCapture)).StatusCode);
        Assert.Equal(StatusCode.InvalidArgument,
            Assert.Throws<RpcException>(() => pages.Read("reader-a", "all", 2, "bad", NeverCapture)).StatusCode);
        clock.Now += TimeSpan.FromSeconds(15).Ticks;
        Assert.Equal("OBSERVATION_EXPIRED",
            Assert.Throws<RpcException>(() => pages.Read("reader-a", "all", 2, result.NextCursor, NeverCapture)).Status.Detail);
    }

    [Fact]
    public void NewWindowsEvictOldPagesWithinTheByteBudget()
    {
        var pages = new ObservationPages<int>(new ManualClock(), 250);
        var first = pages.Read("reader", "first", 2, "", Capture);
        var second = pages.Read("reader", "second", 2, "", Capture);
        pages.Read("reader", "short", 2, "", () => new(0, 1, [1], false, "ready", 200));
        Assert.Equal([3, 4], pages.Read("reader", "first", 2, first.NextCursor, NeverCapture).Rows);
        var third = pages.Read("reader", "third", 2, "", () => Capture() with { EstimatedBytes = 180 });
        Assert.Equal("OBSERVATION_EXPIRED",
            Assert.Throws<RpcException>(() => pages.Read("reader", "second", 2, second.NextCursor, NeverCapture)).Status.Detail);
        Assert.Equal([3, 4], pages.Read("reader", "third", 2, third.NextCursor, NeverCapture).Rows);
        Assert.Equal(StatusCode.ResourceExhausted,
            Assert.Throws<RpcException>(() => pages.Read("reader", "large", 2, "", () => Capture() with { EstimatedBytes = 251 })).StatusCode);
    }

    private static ObservationWindow<int> Capture() => new(10, 6, [1, 2, 3, 4, 5, 6], false, "ready", 100);
    private static ObservationWindow<int> NeverCapture() => throw new InvalidOperationException("Paging must reuse the observed window.");

    private sealed class ManualClock : TimeProvider
    {
        public long Now { get; set; }
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;
        public override long GetTimestamp() => Now;
    }
}
