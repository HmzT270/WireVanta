using System.Security.Principal;
using Microsoft.Win32;
using WireVanta.Persistence;
using WireVanta.Platform.Windows;

try
{
    using var identity = WindowsIdentity.GetCurrent();
    if (identity.User?.IsWellKnown(WellKnownSidType.LocalSystemSid) != true ||
        args is not (["keep"] or ["purge"]))
    {
        return 2;
    }

    using var service = Registry.LocalMachine.OpenSubKey(@"System\CurrentControlSet\Services\WireVanta");
    if (service is not null)
    {
        throw new InvalidOperationException("WireVanta service removal has not completed.");
    }

    var root = InstallerData.Root;
    var rules = 0;
    var files = 0;
    if (Directory.Exists(root))
    {
        InstallerData.VerifyStorage(root);
        var database = new FileInfo(Path.Combine(root, "Data", "wirevanta.sqlite"));
        if (InstallerData.IsOwnedFile(database))
        {
            foreach (var rule in InstallerDatabaseBackup.ReadCreatedFirewallRules(database.FullName))
            {
                if (FirewallPolicy.RemoveInstallerOwnedRule(rule)) rules++;
            }
        }
        if (args[0] == "purge") files = InstallerData.PurgeOwnedFiles(root);
    }

    var group = InstallerReaders.RemoveOwned();
    Console.WriteLine($"WireVanta uninstall ownership readback: rules={rules}, files={files}, readersGroupRemoved={group}.");
    return 0;
}
catch (Exception error)
{
    Console.Error.WriteLine($"WireVanta uninstall could not complete ownership verification ({error.GetType().Name}).");
    return 1;
}
