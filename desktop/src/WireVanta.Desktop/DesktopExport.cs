using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using Grpc.Core;
using Microsoft.Win32;
using WireVanta.Contracts.V1;
using WireVanta.IPC.Client;
using WireVanta.Platform.Windows;

namespace WireVanta.Desktop;

internal static class DesktopExport
{
    public static async Task<OperationsResult> SaveAsync(Window owner, LocalHealthClient client, ReportInput request,
        CancellationToken cancellationToken)
    {
        var format = request.Format;
        if (format is not ("csv" or "json")) return new OperationsResult { Outcome = "invalid" };
        var dialog = new SaveFileDialog
        {
            FileName = "WireVanta-Usage-" + DateTime.UtcNow.ToString("yyyyMMdd", CultureInfo.InvariantCulture),
            Filter = $"{format.ToUpperInvariant()} (*.{format})|*.{format}",
            // The shortcut starts in the program folder, where a standard user cannot write.
            DefaultDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            DefaultExt = "." + format,
            AddExtension = true,
            OverwritePrompt = true,
            CheckPathExists = true
        };
        if (dialog.ShowDialog(owner) != true) return new OperationsResult { Outcome = "cancelled" };
        if (!string.Equals(Path.GetExtension(dialog.FileName), "." + format, StringComparison.OrdinalIgnoreCase))
            return new OperationsResult { Outcome = "invalid" };
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            using var response = client.OperationCommands.Export(request, deadline: DateTime.UtcNow.AddSeconds(15),
                cancellationToken: cancellationToken);
            await AtomicReportFile.SaveAsync(dialog.FileName, ReadChunks(response.ResponseStream, cancellationToken),
                cancellationToken);
            return new OperationsResult { Outcome = "saved" };
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new OperationsResult { Outcome = "file-error" };
        }
    }

    private static async IAsyncEnumerable<ReadOnlyMemory<byte>> ReadChunks(IAsyncStreamReader<ReportChunk> stream,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        while (await stream.MoveNext(cancellationToken)) yield return stream.Current.Content.Memory;
    }
}
