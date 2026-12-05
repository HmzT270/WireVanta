using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Win32.SafeHandles;
using WireVanta.Abstractions;

namespace WireVanta.Platform.Windows;

public sealed class FirewallPolicy(bool production) : IFirewallOperations
{
    private const string OwnGroup = "WireVanta.Managed";
    private const string Prefix = "WireVanta.Block.";
    private const int Outbound = 2;
    private const int Block = 0;
    private const int AllProtocols = 256;
    private const int Profiles = 7;
    private static readonly HashSet<string> WindowsCoreImages = new(StringComparer.OrdinalIgnoreCase)
    {
        "smss.exe", "csrss.exe", "wininit.exe", "winlogon.exe", "lsass.exe", "services.exe",
        "svchost.exe", "dwm.exe", "fontdrvhost.exe", "userinit.exe", "explorer.exe"
    };

    public FirewallOverview Read()
    {
        dynamic policy = OpenPolicy();
        var rules = new List<FirewallRuleInfo>();
        foreach (dynamic rule in policy.Rules)
        {
            string name = rule.Name;
            if (name.StartsWith(Prefix, StringComparison.Ordinal) &&
                Guid.TryParseExact(name[Prefix.Length..], "N", out Guid id) &&
                TryReadOwned((object)rule, id, out var target))
            {
                rules.Add(new FirewallRuleInfo(id, Path.GetFileName(target!.Path), target.OriginallyEnabled));
            }
        }
        var changeAllowed = (int)policy.LocalPolicyModifyState == 0;
        return new FirewallOverview(changeAllowed ? "ready" : "policy-restricted", production && changeAllowed,
            rules.OrderBy(rule => rule.Name, StringComparer.OrdinalIgnoreCase).Take(200).ToArray());
    }

    public FirewallApplication? ReadApplication(int processId, out string result) => ReadRunningImage(processId, out result) is { } image
        ? new FirewallApplication(processId, Path.GetFileNameWithoutExtension(image.Path), image.Created)
        : null;

    public FirewallTarget ResolveTarget(int processId, Guid ruleId, long createdFileTime = 0, string callerImage = "")
    {
        dynamic policy = OpenPolicy();
        if (!production || (int)policy.LocalPolicyModifyState != 0)
        {
            throw new UnauthorizedAccessException("Local firewall changes are unavailable.");
        }
        if (ruleId != Guid.Empty)
        {
            return ReadExpected(policy, ruleId) ?? throw new ArgumentException("Unknown WireVanta rule.");
        }

        var image = ReadRunningImage(processId, out var result);
        string path;
        if (image is { } verified && verified.Created == createdFileTime &&
            (callerImage.Length == 0 || string.Equals(callerImage, verified.Path, StringComparison.OrdinalIgnoreCase)))
        {
            path = verified.Path;
        }
        else if (image is null && result == "open:5" && TryEligiblePath(callerImage, out var proposed))
        {
            // Candidate supplied by the desktop. The elevated helper must match its PID,
            // creation time and image before displaying consent or changing a rule.
            path = proposed;
        }
        else
        {
            throw new ArgumentException("The selected process is no longer eligible.");
        }

        var id = GetId(path);
        return ReadExpected(policy, id) ?? new FirewallTarget(id, path, false, false);
    }

    public static (string Path, long Created)? ReadRunningImage(int processId, out string result) =>
        ReadProcessImage(processId, requireFirewallEligibility: true, out result);

    public static (string Path, long Created)? ReadLiveProcessImage(int processId, out string result) =>
        ReadProcessImage(processId, requireFirewallEligibility: false, out result);

    private static (string Path, long Created)? ReadProcessImage(int processId, bool requireFirewallEligibility, out string result)
    {
        result = "invalid-pid";
        if (processId <= 0) return null;
        using var process = OpenProcess(0x1000, false, processId);
        if (process.IsInvalid)
        {
            result = $"open:{Marshal.GetLastPInvokeError()}";
            return null;
        }
        var path = new StringBuilder(1025);
        if (requireFirewallEligibility && (!IsProcessCritical(process, out var critical) || critical))
        {
            result = "protected-process";
            return null;
        }
        var size = path.Capacity;
        if (!QueryFullProcessImageName(process, 0, path, ref size))
        {
            result = $"image:{Marshal.GetLastPInvokeError()}";
            return null;
        }
        if (!GetProcessTimes(process, out var created, out var exited, out _, out _))
        {
            result = $"times:{Marshal.GetLastPInvokeError()}";
            return null;
        }
        result = "inactive";
        if (exited != 0 || created <= 0) return null;
        result = "path-policy";
        if (!TryCanonicalize(path.ToString(), out var full) ||
            (requireFirewallEligibility && !IsEligibleCanonicalImage(full))) return null;

        result = "verified";
        return (full, created);
    }

    public static bool MatchesRunningImage(int processId, long createdFileTime, string path) =>
        ReadRunningImage(processId, out _) is { } actual && actual.Created == createdFileTime &&
        string.Equals(path, actual.Path, StringComparison.OrdinalIgnoreCase);

    internal static bool TryEligiblePath(string? path, out string full) =>
        TryCanonicalize(path, out full) && IsEligibleCanonicalImage(full);

    private static bool IsEligibleCanonicalImage(string full)
    {
        var image = Path.GetFileName(full);
        if (image.StartsWith("WireVanta.", StringComparison.OrdinalIgnoreCase)) return false;
        var windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        return !full.StartsWith(windows + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) ||
            !WindowsCoreImages.Contains(image);
    }

    public bool Verify(Guid ruleId, bool expectedEnabled, bool expectedExists)
    {
        dynamic policy = OpenPolicy();
        FirewallTarget? rule = ReadExpected(policy, ruleId);
        return (int)policy.LocalPolicyModifyState == 0 && (rule is not null) == expectedExists &&
            (rule?.OriginallyEnabled ?? false) == expectedEnabled;
    }

    public static string Apply(Guid id, string path, bool previousEnabled, bool previousExists, bool enable) =>
        Apply(id, path, previousEnabled, previousExists, enable, OpenPolicy, CreateRule);

    public static bool RemoveInstallerOwnedRule(Guid id) => RemoveInstallerOwnedRule(id, OpenPolicy);

    internal static bool RemoveInstallerOwnedRule(Guid id, Func<object> openPolicy)
    {
        dynamic policy = openPolicy();
        var rule = FindSingle(policy, id);
        if (rule is null || !TryReadOwned((object)rule, id, out _)) return false;
        if ((int)policy.LocalPolicyModifyState != 0)
        {
            throw new InvalidOperationException("Windows policy prevents removal of an owned firewall rule.");
        }
        policy.Rules.Remove(Name(id));
        if (FindSingle(openPolicy(), id) is not null)
        {
            throw new InvalidOperationException("Windows did not confirm removal of the owned firewall rule.");
        }
        return true;
    }

    internal static string Apply(Guid id, string path, bool previousEnabled, bool previousExists, bool enable,
        Func<object> openPolicy, Func<Guid, string, object> createRule)
    {
        if (!TryCanonicalize(path, out var full) || GetId(full) != id ||
            (enable && (!IsEligibleCanonicalImage(full) || !File.Exists(full))))
        {
            throw new ArgumentException("Invalid firewall target.");
        }
        dynamic policy = openPolicy();
        if ((int)policy.LocalPolicyModifyState != 0)
        {
            return "policy-restricted";
        }
        var existing = FindSingle(policy, id);
        FirewallTarget? before = existing is null ? null : ReadOwned(existing, id);
        if ((before?.Exists ?? false) != previousExists || (before?.OriginallyEnabled ?? false) != previousEnabled)
        {
            return "conflict";
        }
        if (previousEnabled == enable)
        {
            return "unchanged";
        }

        dynamic rule = existing ?? createRule(id, full);
        try
        {
            rule.Enabled = enable;
            if (before is null)
            {
                policy.Rules.Add(rule);
            }
            var observed = ReadExpected(openPolicy(), id);
            if (observed?.OriginallyEnabled == enable)
            {
                return "applied";
            }
        }
        catch (COMException)
        {
            // Reopen the policy and verify ownership again before attempting rollback.
        }

        dynamic rollbackPolicy = openPolicy();
        var rollbackRule = FindSingle(rollbackPolicy, id);
        if (rollbackRule is not null)
        {
            _ = ReadOwned(rollbackRule, id);
            if (before is null)
            {
                rollbackPolicy.Rules.Remove(Name(id));
            }
            else
            {
                rollbackRule.Enabled = previousEnabled;
            }
        }
        var verified = ReadExpected(openPolicy(), id);
        return before is null ? verified is null ? "rolled-back" : "reconcile"
            : verified?.OriginallyEnabled == previousEnabled ? "rolled-back" : "reconcile";
    }

    private static dynamic OpenPolicy() => CreateCom("HNetCfg.FwPolicy2");

    private static dynamic CreateRule(Guid id, string path)
    {
        dynamic rule = CreateCom("HNetCfg.FWRule");
        rule.Name = Name(id);
        rule.Description = Marker(id);
        rule.Grouping = OwnGroup;
        rule.ApplicationName = path;
        rule.Protocol = AllProtocols;
        rule.Direction = Outbound;
        rule.Action = Block;
        rule.Profiles = Profiles;
        rule.InterfaceTypes = "All";
        rule.LocalAddresses = "*";
        rule.RemoteAddresses = "*";
        return rule;
    }

    private static object CreateCom(string programId) =>
        Activator.CreateInstance(Type.GetTypeFromProgID(programId, throwOnError: true)!)
        ?? throw new InvalidOperationException("Windows Firewall COM service is unavailable.");

    private static FirewallTarget? ReadExpected(dynamic policy, Guid id)
    {
        var rule = FindSingle(policy, id);
        if (rule is null) return null;
        return ReadOwned(rule, id);
    }

    private static FirewallTarget ReadOwned(object rule, Guid id) =>
        TryReadOwned(rule, id, out var result) && result is not null ? result
            : throw new InvalidOperationException("The firewall rule no longer matches WireVanta ownership.");

    private static object? FindSingle(dynamic policy, Guid id)
    {
        object? found = null;
        foreach (dynamic rule in policy.Rules)
        {
            if (!string.Equals((string)rule.Name, Name(id), StringComparison.OrdinalIgnoreCase)) continue;
            if (found is not null) throw new InvalidOperationException("Ambiguous firewall rule ownership.");
            found = rule;
        }
        return found;
    }

    private static bool TryReadOwned(dynamic rule, Guid id, out FirewallTarget? target)
    {
        target = null;
        if (!string.Equals((string)rule.Name, Name(id), StringComparison.Ordinal) ||
            !string.Equals((string)rule.Grouping, OwnGroup, StringComparison.Ordinal) ||
            !string.Equals((string)rule.Description, Marker(id), StringComparison.Ordinal) ||
            !TryCanonicalize((string?)rule.ApplicationName, out string path) || GetId(path) != id ||
            (int)rule.Direction != Outbound || (int)rule.Action != Block || (int)rule.Protocol != AllProtocols ||
            (int)rule.Profiles != Profiles || !string.IsNullOrEmpty((string?)rule.ServiceName) ||
            !string.Equals((string?)rule.InterfaceTypes, "All", StringComparison.OrdinalIgnoreCase) ||
            !string.Equals((string?)rule.LocalAddresses, "*", StringComparison.Ordinal) ||
            !string.Equals((string?)rule.RemoteAddresses, "*", StringComparison.Ordinal))
        {
            return false;
        }
        target = new FirewallTarget(id, path, (bool)rule.Enabled, true);
        return true;
    }

    private static string Name(Guid id) => Prefix + id.ToString("N");
    private static string Marker(Guid id) => "WireVanta outbound application block " + id.ToString("N");

    public static bool TryCanonicalize(string? path, out string full)
    {
        full = "";
        if (path is null || path.Length is < 7 or > 1024 || !char.IsAsciiLetter(path[0]) ||
            path[1] != ':' || path[2] != '\\' || path.AsSpan(2).Contains(':') ||
            path.AsSpan().ContainsAny('\r', '\n', '\0') || path.Contains('%', StringComparison.Ordinal) ||
            !path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }
        full = Path.GetFullPath(path);
        return string.Equals(path, full, StringComparison.OrdinalIgnoreCase);
    }

    private static Guid GetId(string fullPath) =>
        new(SHA256.HashData(Encoding.UTF8.GetBytes(fullPath.ToUpperInvariant())).AsSpan(0, 16));

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern SafeProcessHandle OpenProcess(uint access, [MarshalAs(UnmanagedType.Bool)] bool inherit, int processId);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsProcessCritical(SafeProcessHandle process, [MarshalAs(UnmanagedType.Bool)] out bool critical);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetProcessTimes(SafeProcessHandle process, out long created, out long exited, out long kernel, out long user);

    [DllImport("kernel32.dll", EntryPoint = "QueryFullProcessImageNameW", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool QueryFullProcessImageName(SafeProcessHandle process, int flags, StringBuilder path, ref int size);
}
