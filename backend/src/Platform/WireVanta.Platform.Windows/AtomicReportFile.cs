namespace WireVanta.Platform.Windows;

public static class AtomicReportFile
{
    public static async Task SaveAsync(string destination, IAsyncEnumerable<ReadOnlyMemory<byte>> chunks,
        CancellationToken cancellationToken)
    {
        var path = Path.GetFullPath(destination);
        var directory = Path.GetDirectoryName(path) ?? throw new ArgumentException("A destination directory is required.", nameof(destination));
        var staging = Path.Combine(directory, ".wirevanta-" + Guid.NewGuid().ToString("N") + ".tmp");
        var total = 0;
        var created = false;
        try
        {
            await using (var output = new FileStream(staging, FileMode.CreateNew, FileAccess.Write, FileShare.None, 64 * 1024,
                FileOptions.Asynchronous))
            {
                created = true;
                await foreach (var chunk in chunks.WithCancellation(cancellationToken))
                {
                    if (chunk.Length is < 1 or > 64 * 1024 || total + chunk.Length > 1024 * 1024)
                    {
                        throw new InvalidDataException("Report exceeds its size budget.");
                    }
                    await output.WriteAsync(chunk, cancellationToken);
                    total += chunk.Length;
                }
                if (total == 0) throw new InvalidDataException("Report stream was empty.");
                await output.FlushAsync(cancellationToken);
            }
            cancellationToken.ThrowIfCancellationRequested();
            File.Move(staging, path, overwrite: true);
            created = false;
        }
        finally
        {
            try { if (created) File.Delete(staging); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Keep the original export error when cleanup also fails.
            }
        }
    }
}
