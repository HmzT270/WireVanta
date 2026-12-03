using System.Security.Principal;
using Grpc.Core;
using Microsoft.Extensions.Hosting.WindowsServices;
using Microsoft.Win32;
using WireVanta.Contracts;
using WireVanta.IPC.Client;
using WireVanta.Persistence;
using WireVanta.Platform.Windows;

namespace WireVanta.Service;

internal static class InstallerLifecycle
{
    public static async Task RunAsync(string[] args)
    {
        using var identity = WindowsIdentity.GetCurrent();
        var program = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            "WireVanta", "Service", "WireVanta.Service.exe");
        if (identity.User?.IsWellKnown(WellKnownSidType.LocalSystemSid) != true ||
            WindowsServiceHelpers.IsWindowsService() ||
            !string.Equals(Environment.ProcessPath, program, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("Installer operations require the installed LocalSystem transaction.");
        }

        if (args is ["--installer", "health"])
        {
            await VerifyServiceAsync();
            return;
        }

        var root = InstallerData.Root;
        if (args is ["--installer", "storage-check"])
        {
            InstallerData.VerifyStorage(root);
            return;
        }

        if (args is ["--installer", "uninstall-check"])
        {
            using var service = Registry.LocalMachine.OpenSubKey(@"System\CurrentControlSet\Services\WireVanta");
            if (service is null) return;
            if (service.GetValue("ImagePath") is not string image ||
                !(string.Equals(image, program, StringComparison.OrdinalIgnoreCase) ||
                  string.Equals(image, '"' + program + '"', StringComparison.OrdinalIgnoreCase)) ||
                !string.Equals(service.GetValue("ObjectName") as string, @"NT AUTHORITY\LocalService", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("The installed WireVanta SCM registration cannot be attributed to this package.");
            }
            return;
        }

        if (args is not ["--installer", var operation, var key] || !Guid.TryParseExact(key, "N", out var transaction) ||
            transaction == Guid.Empty)
        {
            throw new ArgumentException("Invalid WireVanta installer operation.");
        }

        switch (operation)
        {
            case "readers-new": InstallerReaders.Ensure(transaction, existingInstallation: false); return;
            case "readers-existing": InstallerReaders.Ensure(transaction, existingInstallation: true); return;
            case "readers-rollback": _ = InstallerReaders.RemoveOwned(transaction); return;
        }

        InstallerData.VerifyStorage(root);
        var backup = new InstallerDatabaseBackup(root, transaction);
        switch (operation)
        {
            case "capture": backup.Capture(); break;
            case "restore": backup.Restore(); break;
            case "commit": backup.Commit(); break;
            default: throw new ArgumentException("Invalid WireVanta installer operation.");
        }
    }

    private static async Task VerifyServiceAsync()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(25));
        using var client = new LocalHealthClient(PipeAddress.Production);
        while (!timeout.IsCancellationRequested)
        {
            try
            {
                var health = await client.GetAsync(timeout.Token);
                if (health.State == "ready") return;
            }
            catch (RpcException ex) when (ex.StatusCode is StatusCode.Unavailable or StatusCode.DeadlineExceeded)
            {
                // SCM can report Running before the service has initialized SQLite and its Named Pipe.
            }
            await Task.Delay(TimeSpan.FromMilliseconds(250), timeout.Token);
        }
        throw new IOException("The installed service did not report readiness.");
    }
}
