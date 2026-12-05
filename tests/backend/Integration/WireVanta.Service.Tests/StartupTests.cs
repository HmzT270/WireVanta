using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using WireVanta.Abstractions;
using WireVanta.Contracts;
using WireVanta.IPC.Client;
using WireVanta.Modules.Traffic;
using WireVanta.Persistence;
using WireVanta.Service;
using Xunit;

namespace WireVanta.Service.Tests;

public sealed class StartupTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "WireVanta test " + Guid.NewGuid().ToString("N"));

    [Fact]
    public async Task HealthWorksOverTheNamedPipeAndTheDatabaseClosesOnShutdown()
    {
        using (var host = ServiceHost.Build(["--data-dir", root]))
        {
            var readiness = host.Services.GetRequiredService<ServiceReadiness>();
            Assert.Equal("starting", readiness.State);
            await host.StartAsync(TestContextToken);
            Assert.Equal("ready", readiness.State);
            using var client = new LocalHealthClient(PipeAddress.ForDevelopment(root));
            Assert.Equal("ready", (await client.GetAsync(TestContextToken)).State);
            using var sampleTimeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            var sample = await client.GetTelemetryAsync(sampleTimeout.Token);
            using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(100));
            while (sample.ObservedUtcMs == 0 && await timer.WaitForNextTickAsync(sampleTimeout.Token))
            {
                sample = await client.GetTelemetryAsync(sampleTimeout.Token);
            }
            Assert.Equal("ready", sample.AdapterStatus);
            Assert.Equal("unavailable", sample.AttributionStatus);
            Assert.NotEmpty(sample.Adapters);
            var network = await client.GetNetworkAsync(TestContextToken);
            while (network.Quality.Status == "starting" && await timer.WaitForNextTickAsync(sampleTimeout.Token))
            {
                network = await client.GetNetworkAsync(sampleTimeout.Token);
            }
            Assert.NotEmpty(network.Adapters);
            Assert.Contains(network.Quality.Status, new[] { "unavailable", "ready" });
            if (network.Quality.Status == "ready")
            {
                Assert.Single(network.Quality.Samples);
                Assert.True(network.Quality.HasTimeoutPercent);
            }
            var excluded = await Assert.ThrowsAsync<Grpc.Core.RpcException>(() =>
                client.GetNeighborsAsync("missing-adapter", TestContextToken));
            Assert.Equal(Grpc.Core.StatusCode.PermissionDenied, excluded.StatusCode);
            var firewall = await client.FirewallCommands.GetAsync(new WireVanta.Contracts.V1.FirewallRequest(),
                cancellationToken: TestContextToken);
            Assert.False(firewall.CanModify);
            Assert.Contains(firewall.Status, new[] { "ready", "policy-restricted" });
            var timeline = await client.FirewallCommands.SecurityAsync(new WireVanta.Contracts.V1.FirewallRequest(),
                cancellationToken: TestContextToken);
            Assert.Empty(timeline.Events);
            var deniedApproval = await Assert.ThrowsAsync<Grpc.Core.RpcException>(() =>
                client.FirewallCommands.ApproveAsync(new WireVanta.Contracts.V1.FirewallId { Id = Guid.NewGuid().ToString("N") },
                    cancellationToken: TestContextToken).ResponseAsync);
            Assert.Equal(Grpc.Core.StatusCode.PermissionDenied, deniedApproval.StatusCode);
            await using (var stream = client.WatchAsync(TestContextToken).GetAsyncEnumerator())
            {
                Assert.True(await stream.MoveNextAsync());
                Assert.Equal(1u, stream.Current.ProtocolMajor);
            }
            Assert.Equal(30, (await host.Services.GetRequiredService<IMachineSettingsStore>().ReadAsync(TestContextToken)).RetentionDays);
            await host.StopAsync(TestContextToken);
            Assert.Equal("stopped", readiness.State);
        }

        using var reopened = new SqliteStore(root);
        await reopened.InitializeAsync(TestContextToken);
        Assert.True(File.Exists(reopened.DatabasePath));
    }

    [Theory]
    [InlineData("--urls")]
    [InlineData("--http-port")]
    public void UnsupportedArgumentsAreRejectedBeforeWriting(string flag)
    {
        Assert.Throws<ArgumentException>(() => ServiceHost.Build(["--data-dir", root, flag, "http://localhost:5000"]));
        Assert.False(Directory.Exists(root));
    }

    [Fact]
    public async Task DisabledTrafficStartsWithoutSamplesAndReenableEstablishesANewBaseline()
    {
        using (var seeded = new SqliteStore(root))
        {
            await seeded.InitializeAsync(TestContextToken);
            var initial = await seeded.ReadAsync(TestContextToken);
            Assert.True(await seeded.TryUpdateAsync(initial with { CaptureEnabled = false }, TestContextToken));
        }

        using var host = ServiceHost.Build(["--data-dir", root]);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        await host.StartAsync(timeout.Token);
        try
        {
            using var client = new LocalHealthClient(PipeAddress.ForDevelopment(root));
            using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(50));
            var sample = await client.GetTelemetryAsync(timeout.Token);
            while (sample.AdapterStatus != "disabled" && await timer.WaitForNextTickAsync(timeout.Token))
                sample = await client.GetTelemetryAsync(timeout.Token);
            Assert.Equal("disabled", sample.AttributionStatus);
            Assert.Equal("disabled", sample.ConnectionStatus);
            Assert.Empty(sample.Adapters);
            Assert.Equal(0, sample.PersistenceLostBuckets);

            var store = host.Services.GetRequiredService<IMachineSettingsStore>();
            var disabled = await store.ReadAsync(timeout.Token);
            Assert.True(await store.TryUpdateAsync(disabled with { CaptureEnabled = true }, timeout.Token));
            while (sample.AdapterStatus != "ready" && await timer.WaitForNextTickAsync(timeout.Token))
                sample = await client.GetTelemetryAsync(timeout.Token);
            Assert.NotEmpty(sample.Adapters);
            Assert.All(sample.Adapters, adapter => Assert.False(adapter.HasDownloadPerSecond || adapter.HasUploadPerSecond));
            var baseline = sample.ObservedUtcMs;
            while (sample.ObservedUtcMs <= baseline && await timer.WaitForNextTickAsync(timeout.Token))
                sample = await client.GetTelemetryAsync(timeout.Token);
            Assert.Contains(sample.Adapters, adapter => adapter.HasDownloadPerSecond && adapter.HasUploadPerSecond);
            Assert.Equal(0, sample.EtwLostEvents);
            Assert.Equal(0, sample.QueueLostEvents);
        }
        finally { await host.StopAsync(TestContextToken); }
    }

    [Fact]
    public async Task NamedPipeTelemetryReturnsEtwDiagnosticsOnlyWhenRequested()
    {
        using var host = ServiceHost.Build(["--data-dir", root, "--check"]);
        var state = host.Services.GetRequiredService<TrafficState>();
        var start = DateTime.UnixEpoch.AddSeconds(1);
        state.Publish(TrafficFrame.Empty with
        {
            ObservedUtcMs = 120000,
            AttributionStatus = "unavailable",
            EtwLost = 2,
            QueueLost = 3,
            PersistenceLostBuckets = 17,
            Etw = new(false, "networkRaw=0; processParsed=0", "process-provider:Win32Exception:0x00000005",
            [
                new(91, 10, true, 262144, start.AddSeconds(3), start, start.AddSeconds(2),
                    start.AddTicks(-1), start.AddSeconds(1), null, "after-stop", "connection-close-missing"),
                new(12, 10, false, 64, start, null, null, null, null, null, "no-identity")
            ],
            [
                new(92, 26, true, 262144, start.AddSeconds(3), start, start.AddSeconds(2),
                    start.AddTicks(-1), start.AddSeconds(1), start.AddSeconds(4), "recovered-after-stop", "endpoint-tuple")
            ],
            ["id=26; version=0; opcode=10; length=60; connid=Zero; endpoints=True"]),
        });
        await host.StartAsync(TestContextToken);
        using var client = new LocalHealthClient(PipeAddress.ForDevelopment(root));
        Assert.Null((await client.GetTelemetryAsync(TestContextToken)).EtwDiagnostics);
        var sample = await client.GetTelemetryAsync(TestContextToken, includeEtwDiagnostics: true);
        Assert.Equal(120000, sample.ObservedUtcMs);
        Assert.Equal("unavailable", sample.AttributionStatus);
        Assert.Equal(2, sample.EtwLostEvents);
        Assert.Equal(3, sample.QueueLostEvents);
        Assert.Equal(5, sample.LostEvents);
        Assert.Equal(17, sample.PersistenceLostBuckets);
        Assert.NotNull(sample.EtwDiagnostics);
        Assert.False(sample.EtwDiagnostics.Subscribed);
        Assert.Equal("networkRaw=0; processParsed=0", sample.EtwDiagnostics.Counters);
        Assert.Equal("process-provider:Win32Exception:0x00000005", sample.EtwDiagnostics.Failure);
        Assert.Equal(2, sample.EtwDiagnostics.Rejections.Count);
        var rejected = sample.EtwDiagnostics.Rejections[0];
        Assert.Equal(91, rejected.ProcessId);
        Assert.Equal(10, rejected.EventId);
        Assert.True(rejected.Upload);
        Assert.Equal(262144u, rejected.Bytes);
        Assert.Equal("after-stop", rejected.Reason);
        Assert.Equal("connection-close-missing", rejected.Witness);
        Assert.Equal(start.AddSeconds(3).Ticks, rejected.NetworkHeaderUtcTicks);
        Assert.True(rejected.HasProcessCreationFileTime);
        Assert.Equal(start.AddTicks(-1).ToFileTimeUtc(), rejected.ProcessCreationFileTime);
        Assert.Equal(start.Ticks, rejected.ProcessStartHeaderUtcTicks);
        Assert.Equal(start.AddSeconds(2).Ticks, rejected.ProcessStopHeaderUtcTicks);
        Assert.Equal(start.AddSeconds(1).Ticks, rejected.TcpOpenHeaderUtcTicks);
        Assert.False(rejected.HasTcpCloseHeaderUtcTicks);
        var recovered = Assert.Single(sample.EtwDiagnostics.Recoveries);
        Assert.Equal(92, recovered.ProcessId);
        Assert.Equal("endpoint-tuple", recovered.Witness);
        Assert.Equal(start.AddSeconds(4).Ticks, recovered.TcpCloseHeaderUtcTicks);
        var unproven = sample.EtwDiagnostics.Rejections[1];
        Assert.False(unproven.HasProcessStartHeaderUtcTicks);
        Assert.False(unproven.HasProcessStopHeaderUtcTicks);
        Assert.False(unproven.HasProcessCreationFileTime);
        Assert.False(unproven.HasTcpOpenHeaderUtcTicks);
        Assert.False(unproven.HasTcpCloseHeaderUtcTicks);
        Assert.Empty(unproven.Witness);
        Assert.Contains("connid=Zero", Assert.Single(sample.EtwDiagnostics.NetworkSchema));
        await host.StopAsync(TestContextToken);
    }

    [Fact]
    public async Task StartsWithWalAndPersistsOnlyTheWinningRevision()
    {
        using (var store = new SqliteStore(root))
        {
            await store.InitializeAsync(TestContextToken);
            var initial = await store.ReadAsync(TestContextToken);
            Assert.True(await store.TryUpdateAsync(initial with { RetentionDays = 14 }, TestContextToken));
            Assert.False(await store.TryUpdateAsync(initial with { CaptureEnabled = false }, TestContextToken));
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
                store.TryUpdateAsync(initial with { RetentionDays = int.MaxValue }, TestContextToken));
            Assert.Equal("wal", await ScalarAsync(store.DatabasePath, "PRAGMA journal_mode"));
            Assert.Equal("3.53.3", await ScalarAsync(store.DatabasePath, "SELECT sqlite_version()"));
            Assert.Equal(8L, await ScalarAsync(store.DatabasePath, "SELECT count(*) FROM __EFMigrationsHistory"));
            Assert.Equal("20261205003000_ApplicationIdentityKey", await ScalarAsync(store.DatabasePath,
                "SELECT MigrationId FROM __EFMigrationsHistory ORDER BY MigrationId DESC LIMIT 1"));
        }

        using var reopened = new SqliteStore(root);
        await reopened.InitializeAsync(TestContextToken);
        Assert.Equal(new MachineSettings(true, 14, 1), await reopened.ReadAsync(TestContextToken));
    }

    [Fact]
    public async Task OnlineBackupIsReadableAndRetainsOnlyThreeBackups()
    {
        using var store = new SqliteStore(root);
        await store.InitializeAsync(TestContextToken);
        var initial = await store.ReadAsync(TestContextToken);
        Assert.True(await store.TryUpdateAsync(initial with { RetentionDays = 7 }, TestContextToken));

        var first = await store.BackupAsync(TestContextToken);
        Assert.Equal(7L, await ScalarAsync(first, "SELECT RetentionDays FROM MachineSettings"));
        await store.BackupAsync(TestContextToken);
        await store.BackupAsync(TestContextToken);
        await store.BackupAsync(TestContextToken);
        Assert.Equal(3, Directory.GetFiles(Path.GetDirectoryName(first)!, "*.sqlite").Length);
        Assert.False(File.Exists(first));
    }

    [Fact]
    public async Task AddsEachBucketDeltaWithoutOverwritingEarlierSamples()
    {
        using var store = new SqliteStore(root);
        await store.InitializeAsync(TestContextToken);
        var delta = new UsageDelta("adapter", "id", "Ethernet", 90, 10);
        await store.AddUsageAsync([(60000, delta), (120000, delta)], TestContextToken);
        await store.AddUsageAsync([(60000, delta with { Download = 60 })], TestContextToken);
        Assert.Equal(150L, await ScalarAsync(store.DatabasePath, "SELECT Download FROM UsageBuckets WHERE BucketStartUtcMs = 60000"));
        Assert.Equal(20L, await ScalarAsync(store.DatabasePath, "SELECT Upload FROM UsageBuckets WHERE BucketStartUtcMs = 60000"));
        Assert.Equal(2L, await ScalarAsync(store.DatabasePath, "SELECT count(*) FROM UsageBuckets"));
    }

    [Fact]
    public async Task PersistsFirstAndLastSightingsAndClosesTheMatchingOutage()
    {
        using var store = new SqliteStore(root);
        await store.InitializeAsync(TestContextToken);
        var observed = new NeighborObservation("device", "192.0.2.1", "00:11:22:33:44:55", "Reachable");
        await store.RecordSightingsAsync([observed], 100, TestContextToken);
        var result = Assert.Single(await store.RecordSightingsAsync([observed], 200, TestContextToken));
        Assert.Equal(100, result.FirstSeenUtcMs);
        Assert.Equal(200, result.LastSeenUtcMs);

        var outage = new QualityState("ready", "nic0", "192.0.2.1", null, null, 100, 90000, []);
        await store.StoreQualityAsync(QualityState.Empty("starting"), outage, 90000, TestContextToken);
        await store.StoreQualityAsync(outage, outage with
        {
            RoundTripMs = 4,
            OutageSinceUtcMs = null,
            RecoveryConfirmed = true
        }, 150000, TestContextToken);
        Assert.Equal("recovered", await ScalarAsync(store.DatabasePath, "SELECT CloseReason FROM Outages"));
        Assert.Equal(150000L, await ScalarAsync(store.DatabasePath, "SELECT ClosedUtcMs FROM Outages"));
        Assert.Equal(2L, await ScalarAsync(store.DatabasePath, "SELECT count(*) FROM QualitySamples"));
    }

    [Fact]
    public async Task RecordsFirewallOutcomeOnceAndScopesAuditByRequester()
    {
        using var store = new SqliteStore(root);
        await store.InitializeAsync(TestContextToken);
        var record = new FirewallAuditRecord("op", "requester", "approver", 3, Guid.NewGuid(),
            true, false, false, 150000, "needs-reconciliation");
        await store.RecordClaimAsync(record, TestContextToken);
        Assert.Equal(record, await store.FindAsync(record.OperationId, TestContextToken));
        Assert.False(await store.KnowsTargetAsync(record.Target, TestContextToken));
        Assert.True(await store.CompleteAsync(record.OperationId, "verified", TestContextToken));
        Assert.False(await store.CompleteAsync(record.OperationId, "conflict", TestContextToken));
        Assert.True(await store.KnowsTargetAsync(record.Target, TestContextToken));
        var authorized = Assert.Single(await store.ReadObservationsAsync("requester", 1, TestContextToken));
        Assert.Equal("verified", authorized.Label);
        Assert.Empty(await store.ReadObservationsAsync("other", 1, TestContextToken));
    }

    [Fact]
    public async Task ReadsUsageAndStoresOnlyTheCurrentCallersQuotaOverTheNamedPipe()
    {
        using var host = ServiceHost.Build(["--data-dir", root]);
        await host.StartAsync(TestContextToken);
        using var client = new LocalHealthClient(PipeAddress.ForDevelopment(root));
        var pipes = client.UsageQueries;
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var from = now / 900_000 * 900_000;
        var store = host.Services.GetRequiredService<SqliteStore>();
        await store.AddUsageAsync([(from, new UsageDelta("adapter", "history-test", "Fixture", 250, 50))], TestContextToken);
        var window = await pipes.QueryAsync(new WireVanta.Contracts.V1.UsageWindowRequest
        {
            Category = "adapter",
            Key = "history-test",
            FromUtcMs = from,
            ToUtcMs = from + 900_000,
            GrainMinutes = 15
        }, cancellationToken: TestContextToken);
        Assert.Equal(250, window.Download);
        Assert.Equal(50, window.Upload);
        Assert.Equal(1, window.RecordedMinutes);
        Assert.Null((await pipes.ReadQuotaAsync(new WireVanta.Contracts.V1.QuotaRequest(), cancellationToken: TestContextToken)).Policy);
        var adapters = (await client.GetNetworkAsync(TestContextToken)).Adapters;
        var adapter = adapters.FirstOrDefault(row => row.Kind != "Loopback");
        if (adapter is not null)
        {
            var policy = new WireVanta.Contracts.V1.QuotaPolicyInput
            {
                AdapterId = adapter.Id,
                BillDay = 1,
                LimitBytes = 1024,
                Schedule = "daily",
                TimeZone = "UTC"
            };
            var saved = await pipes.SaveQuotaAsync(policy, cancellationToken: TestContextToken);
            Assert.Equal(1, saved.Policy.Revision);
            Assert.Equal(adapter.Id, saved.Policy.AdapterId);
            var conflict = await Assert.ThrowsAsync<Grpc.Core.RpcException>(() =>
                pipes.SaveQuotaAsync(policy, cancellationToken: TestContextToken).ResponseAsync);
            Assert.Equal(Grpc.Core.StatusCode.FailedPrecondition, conflict.StatusCode);
        }
        await host.StopAsync(TestContextToken);
    }

    [Fact]
    public async Task DiagnosticDefaultsToLocalAndUsageExportStreamsRedactedData()
    {
        using var host = ServiceHost.Build(["--data-dir", root]);
        await host.StartAsync(TestContextToken);
        using var client = new LocalHealthClient(PipeAddress.ForDevelopment(root));
        var operations = client.OperationCommands;
        var local = await operations.RunDiagnosticsAsync(new WireVanta.Contracts.V1.DiagnosticInput());
        Assert.Equal("skipped", local.Dns);
        Assert.Contains(local.Gateway, new[] { "ready", "missing", "timeout", "unavailable", "unreachable" });
        Assert.Equal(local.Id, Assert.Single((await operations.ListDiagnosticsAsync(new WireVanta.Contracts.V1.OperationsRequest())).Runs).Id);
        var forbidden = await Assert.ThrowsAsync<Grpc.Core.RpcException>(() =>
            operations.RunDiagnosticsAsync(new WireVanta.Contracts.V1.DiagnosticInput
            { ExternalHost = "example.invalid" }).ResponseAsync);
        Assert.Equal(Grpc.Core.StatusCode.InvalidArgument, forbidden.StatusCode);

        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 900_000 * 900_000;
        var store = host.Services.GetRequiredService<SqliteStore>();
        await store.AddUsageAsync([(now, new UsageDelta("adapter", "test", "Private label", 3, 4))], TestContextToken);
        using var stream = operations.Export(new WireVanta.Contracts.V1.ReportInput
        {
            Format = "json",
            Window = new WireVanta.Contracts.V1.UsageWindowRequest
            { Category = "adapter", Key = "test", FromUtcMs = now, ToUtcMs = now + 900_000, GrainMinutes = 15 }
        });
        using var bytes = new MemoryStream();
        while (await stream.ResponseStream.MoveNext(TestContextToken))
        {
            Assert.InRange(stream.ResponseStream.Current.Content.Length, 1, 65536);
            bytes.Write(stream.ResponseStream.Current.Content.Span);
        }
        using var result = System.Text.Json.JsonDocument.Parse(bytes.ToArray());
        Assert.Equal("adapter", result.RootElement.GetProperty("source").GetString());
        Assert.Equal("3", result.RootElement.GetProperty("points")[0].GetProperty("downloadBytes").GetString());
        Assert.DoesNotContain("Private label", result.RootElement.GetRawText());
        await host.StopAsync(TestContextToken);
    }

    [Fact]
    public async Task ReportsAnomalyExplanationsAndAppliesFeedbackOverTheNamedPipe()
    {
        using var host = ServiceHost.Build(["--data-dir", root]);
        await host.StartAsync(TestContextToken);
        using var client = new LocalHealthClient(PipeAddress.ForDevelopment(root));
        var now = DateTimeOffset.UtcNow.AddMinutes(-2).ToUnixTimeMilliseconds();
        var anomaly = new UsageAnomaly(new string('B', 64), "nic", "Ethernet", now, 512_000, 56_000, 2000, 50, 5);
        await host.Services.GetRequiredService<IAnomalyStore>().RecordAnomalyAsync(anomaly, TestContextToken);
        var request = new WireVanta.Contracts.V1.AnomalyRequest { Sensitivity = "normal" };
        var list = await client.AnalyticsQueries.AnomaliesAsync(request, cancellationToken: TestContextToken);
        var item = Assert.Single(list.Events);
        Assert.Equal(50, item.BaselineMinutes);
        Assert.Equal(56_000, item.AverageBytes);
        Assert.Equal("dismissed", (await client.AnalyticsQueries.FeedbackAsync(
            new WireVanta.Contracts.V1.AnomalyFeedback { Id = item.Id, Dismissed = true },
            cancellationToken: TestContextToken)).Outcome);
        var updated = await client.AnalyticsQueries.AnomaliesAsync(request, cancellationToken: TestContextToken);
        Assert.True(Assert.Single(updated.Events).Dismissed);
        await host.StopAsync(TestContextToken);
    }

    [Fact]
    public async Task RejectsASecondOwnerAndReleasesAFailedLease()
    {
        using (var store = new SqliteStore(root))
        {
            await store.InitializeAsync(TestContextToken);
            using var other = new SqliteStore(root);
            await Assert.ThrowsAsync<IOException>(() => other.InitializeAsync(TestContextToken));
        }

        using var reopened = new SqliteStore(root);
        await reopened.InitializeAsync(TestContextToken);
    }

    [Fact]
    public async Task MigrationBacksUpExistingDataBeforeChangingTheSchema()
    {
        using var store = new SqliteStore(root);
        Directory.CreateDirectory(Path.GetDirectoryName(store.DatabasePath)!);
        await using (var legacy = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = store.DatabasePath,
            Pooling = false
        }.ToString()))
        {
            await legacy.OpenAsync();
            await using var command = legacy.CreateCommand();
            command.CommandText = "CREATE TABLE LegacyMarker (Value INTEGER NOT NULL); INSERT INTO LegacyMarker VALUES (42);";
            await command.ExecuteNonQueryAsync();
        }

        await store.InitializeAsync(TestContextToken);
        var backup = Assert.Single(Directory.EnumerateFiles(Path.Combine(root, "Backups"), "*.sqlite"));
        Assert.Equal(42L, await ScalarAsync(backup, "SELECT Value FROM LegacyMarker"));
        Assert.Equal(0L, await ScalarAsync(backup, "SELECT count(*) FROM sqlite_schema WHERE name = 'MachineSettings'"));
        Assert.Equal(42L, await ScalarAsync(store.DatabasePath, "SELECT Value FROM LegacyMarker"));
    }

    [Fact]
    public async Task InvalidDatabaseDoesNotBecomeReady()
    {
        using var store = new SqliteStore(root);
        Directory.CreateDirectory(Path.GetDirectoryName(store.DatabasePath)!);
        await File.WriteAllTextAsync(store.DatabasePath, "Not a SQLite database.");
        using (var host = ServiceHost.Build(["--data-dir", root]))
        {
            await Assert.ThrowsAsync<SqliteException>(() => host.StartAsync(TestContextToken));
            Assert.Equal("degraded", host.Services.GetRequiredService<ServiceReadiness>().State);
        }

        Assert.Equal("Not a SQLite database.", await File.ReadAllTextAsync(store.DatabasePath));
    }

    private static CancellationToken TestContextToken => CancellationToken.None;

    private static async Task<object?> ScalarAsync(string database, string sql)
    {
        await using var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = database,
            Mode = SqliteOpenMode.ReadOnly,
            Pooling = false
        }.ToString());
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        return await command.ExecuteScalarAsync();
    }

    public void Dispose()
    {
        if (Directory.Exists(root))
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
