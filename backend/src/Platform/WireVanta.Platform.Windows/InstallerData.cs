using System.Security.AccessControl;
using System.Security.Principal;
using System.Text.RegularExpressions;

namespace WireVanta.Platform.Windows;

public static partial class InstallerData
{
    private static readonly SecurityIdentifier ServiceSid = new("S-1-5-80-2905189105-1278033040-1184406762-3142764271-1865595591");
    private static readonly string[] ManagedFolders = ["Data", "Logs", "Backups"];

    public static string Root => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "WireVanta");

    public static void VerifyStorage(string root)
    {
        var directory = new DirectoryInfo(root);
        if (!Safe(directory) || !HasTrustedAcl(directory.GetAccessControl(), machineRoot: true))
        {
            throw new IOException("Unexpected owner, access or redirection on WireVanta data.");
        }

        foreach (var name in ManagedFolders)
        {
            var folder = new DirectoryInfo(Path.Combine(root, name));
            if (!folder.Exists) continue;
            if (!Safe(folder) || !HasTrustedAcl(folder.GetAccessControl(), machineRoot: false) ||
                folder.EnumerateFileSystemInfos().Any(entry => !Safe(entry)))
            {
                throw new IOException("WireVanta data contains redirected or unprotected storage.");
            }
        }
    }

    public static bool IsOwnedFile(FileInfo file)
    {
        if (!file.Exists || !Safe(file)) return false;
        var acl = file.GetAccessControl();
        return HasTrustedAcl(acl, machineRoot: false) && HasServiceOwner(acl);
    }

    public static int PurgeOwnedFiles(string root)
    {
        VerifyStorage(root);
        var removed = 0;
        foreach (var name in ManagedFolders)
        {
            var folder = new DirectoryInfo(Path.Combine(root, name));
            if (!folder.Exists) continue;
            foreach (var file in folder.EnumerateFiles())
            {
                if (!IsManagedName(name, file.Name) || !IsOwnedFile(file)) continue;
                file.Delete();
                file.Refresh();
                if (file.Exists) throw new IOException("WireVanta data file removal was not confirmed.");
                removed++;
            }
            if (!folder.EnumerateFileSystemInfos().Any() && HasServiceOwner(folder.GetAccessControl(AccessControlSections.Owner)))
            {
                folder.Delete();
            }
        }

        return removed;
    }

    internal static bool IsManagedName(string folder, string name) => folder switch
    {
        "Data" => name is "wirevanta.sqlite" or "wirevanta.sqlite-shm" or "wirevanta.sqlite-wal" or "writer.lock",
        "Logs" => LogName().IsMatch(name),
        "Backups" => BackupName().IsMatch(name),
        _ => false
    };

    private static bool Safe(FileSystemInfo info) => !info.Attributes.HasFlag(FileAttributes.ReparsePoint);

    private static bool HasServiceOwner(FileSystemSecurity security) =>
        security.GetOwner(typeof(SecurityIdentifier)) is SecurityIdentifier owner &&
        (owner.IsWellKnown(WellKnownSidType.LocalServiceSid) || owner.Equals(ServiceSid));

    private static bool HasTrustedAcl(FileSystemSecurity security, bool machineRoot)
    {
        if (security.GetOwner(typeof(SecurityIdentifier)) is not SecurityIdentifier owner ||
            (machineRoot && !security.AreAccessRulesProtected) ||
            !(owner.IsWellKnown(WellKnownSidType.LocalSystemSid) || owner.IsWellKnown(WellKnownSidType.BuiltinAdministratorsSid) ||
                (!machineRoot && (owner.IsWellKnown(WellKnownSidType.LocalServiceSid) || owner.Equals(ServiceSid)))))
        {
            return false;
        }

        return security.GetAccessRules(true, true, typeof(SecurityIdentifier)).Cast<FileSystemAccessRule>()
            .All(rule => rule.AccessControlType != AccessControlType.Allow || IsTrustedPrincipal((SecurityIdentifier)rule.IdentityReference));
    }

    private static bool IsTrustedPrincipal(SecurityIdentifier sid) => sid.Equals(ServiceSid) ||
        sid.IsWellKnown(WellKnownSidType.LocalSystemSid) || sid.IsWellKnown(WellKnownSidType.BuiltinAdministratorsSid);

    [GeneratedRegex(@"\Awirevanta-[0-9]{8}(?:_[0-9]{3,})?\.log\z", RegexOptions.CultureInvariant)]
    private static partial Regex LogName();

    [GeneratedRegex(@"\Awirevanta-[0-9]{8}T[0-9]{13}-[0-9a-f]{32}\.sqlite\z", RegexOptions.CultureInvariant)]
    private static partial Regex BackupName();
}
