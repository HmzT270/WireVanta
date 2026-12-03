using Microsoft.Data.Sqlite;
using WireVanta.Persistence;
using WireVanta.Platform.Windows;
using Xunit;

namespace WireVanta.Service.Tests;

public sealed class InstallerDatabaseBackupTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "WireVanta installer " + Guid.NewGuid().ToString("N"));
    private readonly Guid transaction = Guid.NewGuid();

    [Fact]
    public void RollbackRestoresRowsFromWalAndRemovesUpgradeSchema()
    {
        var backup = new InstallerDatabaseBackup(root, transaction);
        Execute("PRAGMA journal_mode=WAL; CREATE TABLE usage(bytes INTEGER); INSERT INTO usage VALUES (500);");
        backup.Capture();
        Execute("ALTER TABLE usage ADD COLUMN quality TEXT; UPDATE usage SET bytes = 700, quality = 'estimated';");
        backup.Restore();

        Assert.Equal(500L, Execute("SELECT bytes FROM usage;"));
        Assert.Equal(0L, Execute("SELECT COUNT(*) FROM pragma_table_info('usage') WHERE name = 'quality';"));
        Assert.Empty(Directory.EnumerateFiles(root, "upgrade-*.sqlite"));
    }

    [Fact]
    public void CommitPreservesNewDataAndAnotherTransactionsSnapshot()
    {
        Execute("CREATE TABLE usage(bytes INTEGER); INSERT INTO usage VALUES (20);");
        var first = new InstallerDatabaseBackup(root, transaction);
        var second = new InstallerDatabaseBackup(root, Guid.NewGuid());
        first.Capture();
        Execute("UPDATE usage SET bytes = 50;");
        second.Capture();
        second.Commit();
        second.Restore();

        Assert.Equal(50L, Execute("SELECT bytes FROM usage;"));
        Assert.Single(Directory.EnumerateFiles(root, "upgrade-*.sqlite"));
        first.Restore();
        Assert.Equal(20L, Execute("SELECT bytes FROM usage;"));
    }

    [Fact]
    public void CaptureAndRestoreRejectAnActiveDatabaseWriter()
    {
        Execute("CREATE TABLE usage(bytes INTEGER); INSERT INTO usage VALUES (20);");
        var backup = new InstallerDatabaseBackup(root, transaction);
        backup.Capture();
        using var running = File.Open(Path.Combine(root, "Data", "writer.lock"), FileMode.Open, FileAccess.ReadWrite, FileShare.None);

        Assert.Throws<IOException>(backup.Capture);
        Assert.Throws<IOException>(backup.Restore);
        Assert.Single(Directory.EnumerateFiles(root, "upgrade-*.sqlite"));
    }

    [Fact]
    public void CorruptSnapshotDoesNotReplaceCurrentData()
    {
        Execute("CREATE TABLE usage(bytes INTEGER); INSERT INTO usage VALUES (500);");
        var backup = new InstallerDatabaseBackup(root, transaction);
        backup.Capture();
        var snapshot = Assert.Single(Directory.EnumerateFiles(root, "upgrade-*.sqlite"));
        File.WriteAllText(snapshot, "not a SQLite database");

        Assert.Throws<SqliteException>(backup.Restore);
        Assert.Equal(500L, Execute("SELECT bytes FROM usage;"));
        Assert.True(File.Exists(snapshot));
    }

    [Fact]
    public void UninstallReadsOnlyTheVerifiedInitialCreations()
    {
        var owned = Guid.NewGuid();
        Execute($"""
            CREATE TABLE FirewallAudits(Target TEXT, OriginalExists INTEGER, OriginalEnabled INTEGER,
                RequestedEnabled INTEGER, Outcome TEXT, RequesterSid TEXT, ApproverSid TEXT);
            INSERT INTO FirewallAudits VALUES
                ('{owned:D}', 0, 0, 1, 'verified', 'requester', 'approver'),
                ('{owned:D}', 0, 0, 1, 'verified', 'requester', 'approver'),
                ('{Guid.NewGuid():D}', 1, 0, 1, 'verified', 'requester', 'approver'),
                ('{Guid.NewGuid():D}', 0, 0, 1, 'needs-reconciliation', 'requester', 'approver'),
                ('{Guid.NewGuid():D}', 0, 0, 1, 'verified', '', 'approver');
            """);
        Assert.Equal(owned, Assert.Single(InstallerDatabaseBackup.ReadCreatedFirewallRules(Path.Combine(root, "Data", "wirevanta.sqlite"))));
    }

    [Theory]
    [InlineData("Data", "wirevanta.sqlite", true)]
    [InlineData("Data", "wirevanta-notes.txt", false)]
    [InlineData("Logs", "wirevanta-20261203_001.log", true)]
    [InlineData("Logs", "wirevanta-20261203.log.bak", false)]
    [InlineData("Backups", "wirevanta-20261203T1020301234567-f1234567890123456789012345678901.sqlite", true)]
    [InlineData("Backups", "archive.sqlite", false)]
    [InlineData("Other", "wirevanta.sqlite", false)]
    public void PurgeWillOnlyConsiderExpectedNames(string folder, string name, bool expected) =>
        Assert.Equal(expected, InstallerData.IsManagedName(folder, name));

    private object? Execute(string sql)
    {
        var directory = Directory.CreateDirectory(Path.Combine(root, "Data"));
        using var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = Path.Combine(directory.FullName, "wirevanta.sqlite"),
            Pooling = false
        }.ToString());
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        return command.ExecuteScalar();
    }

    public void Dispose()
    {
        if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
    }
}
