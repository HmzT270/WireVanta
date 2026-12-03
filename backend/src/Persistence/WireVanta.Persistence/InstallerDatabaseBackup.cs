using Microsoft.Data.Sqlite;

namespace WireVanta.Persistence;

public sealed class InstallerDatabaseBackup
{
    private readonly string dataDirectory;
    private readonly string database;
    private readonly string snapshot;

    public InstallerDatabaseBackup(string root, Guid transaction)
    {
        var directory = Path.GetFullPath(root);
        dataDirectory = Path.Combine(directory, "Data");
        database = Path.Combine(dataDirectory, "wirevanta.sqlite");
        snapshot = Path.Combine(directory, $"upgrade-{transaction:N}.sqlite");
    }

    public void Capture()
    {
        CheckPaths();
        if (!File.Exists(database)) return;
        using var lease = TakeLease();
        var pending = snapshot + ".pending";
        using (File.Open(pending, FileMode.CreateNew)) { }
        try
        {
            using (var source = Open(database, SqliteOpenMode.ReadOnly))
            using (var copy = Open(pending, SqliteOpenMode.ReadWrite))
            {
                source.BackupDatabase(copy);
                Verify(copy);
            }
            File.Move(pending, snapshot);
        }
        finally
        {
            File.Delete(pending);
        }
    }

    public void Restore()
    {
        CheckPaths();
        if (!File.Exists(snapshot)) return;
        using var lease = TakeLease();
        using (var copy = Open(snapshot, SqliteOpenMode.ReadOnly))
        {
            Verify(copy);
            using var target = Open(database, SqliteOpenMode.ReadWriteCreate);
            copy.BackupDatabase(target);
            Verify(target);
        }
        File.Delete(snapshot);
    }

    public void Commit()
    {
        CheckPaths();
        File.Delete(snapshot);
    }

    public static IReadOnlyList<Guid> ReadCreatedFirewallRules(string databasePath)
    {
        using var database = Open(databasePath, SqliteOpenMode.ReadOnly);
        using var query = database.CreateCommand();
        query.CommandText = """
            SELECT DISTINCT Target FROM FirewallAudits
            WHERE OriginalExists = 0 AND OriginalEnabled = 0 AND RequestedEnabled = 1
                AND Outcome = 'verified' AND RequesterSid <> '' AND ApproverSid <> ''
            """;
        using var rows = query.ExecuteReader();
        var targets = new List<Guid>();
        while (rows.Read())
        {
            var target = rows.GetGuid(0);
            if (target != Guid.Empty) targets.Add(target);
        }
        return targets;
    }

    private FileStream TakeLease() => new(Path.Combine(dataDirectory, "writer.lock"),
        FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);

    private void CheckPaths()
    {
        foreach (var path in new[] { Path.GetDirectoryName(dataDirectory)!, dataDirectory, database,
            database + "-wal", database + "-shm", Path.Combine(dataDirectory, "writer.lock"),
            snapshot, snapshot + ".pending" })
        {
            FileAttributes attributes;
            try { attributes = File.GetAttributes(path); }
            catch (FileNotFoundException) { continue; }
            catch (DirectoryNotFoundException) { continue; }
            if (attributes.HasFlag(FileAttributes.ReparsePoint))
            {
                throw new IOException("The installer database paths must be local files and directories.");
            }
        }
    }

    private static SqliteConnection Open(string path, SqliteOpenMode mode)
    {
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = path,
            Mode = mode,
            Pooling = false,
            DefaultTimeout = 5
        }.ToString());
        try
        {
            connection.Open();
            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    private static void Verify(SqliteConnection connection)
    {
        using var check = connection.CreateCommand();
        check.CommandText = "PRAGMA quick_check;";
        if (!string.Equals(check.ExecuteScalar() as string, "ok", StringComparison.Ordinal))
        {
            throw new InvalidDataException("The installer database snapshot failed verification.");
        }
    }
}
