using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Security.Principal;
using Microsoft.Win32;

namespace WireVanta.Platform.Windows;

public static class InstallerReaders
{
    private const string Group = "WireVanta Readers";
    private const string Key = @"Software\WireVanta\InstallerOwnership";
    private const string Comment = "WireVanta installed reader access";
    private const int NotFound = 2220;

    public static void Ensure(Guid transaction, bool existingInstallation)
    {
        using var machine = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
        var current = ReadGroup();
        if (current is not null)
        {
            using var owner = machine.OpenSubKey(Key);
            var recorded = owner?.GetValue("ReadersSid") as string;
            // The 0.99.1 package could reuse a group. Never claim that group's SID retrospectively.
            if (MatchesOwner(current, recorded) || (existingInstallation && recorded is null)) return;
            throw new InvalidOperationException("An existing Readers group cannot be attributed to this installation.");
        }

        using var key = machine.CreateSubKey(Key);
        if (key.GetValue("ReadersSid") is not null)
        {
            throw new InvalidOperationException("The recorded Readers group is missing. Repair requires ownership reconciliation.");
        }
        key.SetValue("ReadersTransaction", transaction.ToString("N"), RegistryValueKind.String);
        var information = new GroupInfo { Name = Group, Description = Comment };
        var status = NetLocalGroupAdd(null, 1, in information, out _);
        if (status != 0) throw new Win32Exception(status, "Could not create the local Readers group.");
        try
        {
            var created = ReadGroup() ?? throw new InvalidOperationException("The created Readers group could not be read.");
            if (created.Description != Comment) throw new InvalidOperationException("Unexpected Readers group description.");
            key.SetValue("ReadersSid", created.Sid, RegistryValueKind.String);
        }
        catch
        {
            // The successful NetLocalGroupAdd and matching creation description are the only ownership evidence here.
            if (ReadGroup()?.Description == Comment) _ = NetLocalGroupDel(null, Group);
            throw;
        }
    }

    public static bool RemoveOwned(Guid? rollbackTransaction = null)
    {
        using var machine = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
        using var key = machine.OpenSubKey(Key, writable: true);
        var recorded = key?.GetValue("ReadersSid") as string;
        if (recorded is null || (rollbackTransaction is { } transaction &&
            !string.Equals(key!.GetValue("ReadersTransaction") as string, transaction.ToString("N"), StringComparison.Ordinal)))
        {
            return false;
        }

        var current = ReadGroup();
        if (current is not null && !MatchesOwner(current, recorded)) return false;
        if (current is not null)
        {
            var status = NetLocalGroupDel(null, Group);
            if (status != 0 && status != NotFound) throw new Win32Exception(status, "Could not remove the owned Readers group.");
            if (ReadGroup()?.Sid == recorded) throw new InvalidOperationException("Readers group removal was not confirmed.");
        }
        key!.DeleteValue("ReadersSid", throwOnMissingValue: false);
        key.DeleteValue("ReadersTransaction", throwOnMissingValue: false);
        return current is not null;
    }

    private static bool MatchesOwner(ReaderGroup current, string? recorded) =>
        current.Sid == recorded && current.Description == Comment;

    private static ReaderGroup? ReadGroup()
    {
        var status = NetLocalGroupGetInfo(null, Group, 1, out var buffer);
        if (status == NotFound) return null;
        if (status != 0) throw new Win32Exception(status, "Could not read the local Readers group.");
        try
        {
            var information = Marshal.PtrToStructure<GroupInfo>(buffer);
            var sid = (SecurityIdentifier)new NTAccount(Environment.MachineName, Group).Translate(typeof(SecurityIdentifier));
            return new ReaderGroup(sid.Value, information.Description);
        }
        finally
        {
            _ = NetApiBufferFree(buffer);
        }
    }

    private sealed record ReaderGroup(string Sid, string? Description);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct GroupInfo
    {
        public string Name;
        public string? Description;
    }

    [DllImport("netapi32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int NetLocalGroupAdd(string? server, int level, in GroupInfo information, out int parameterError);

    [DllImport("netapi32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int NetLocalGroupGetInfo(string? server, string group, int level, out IntPtr buffer);

    [DllImport("netapi32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int NetLocalGroupDel(string? server, string group);

    [DllImport("netapi32.dll", ExactSpelling = true)]
    private static extern int NetApiBufferFree(IntPtr buffer);
}
