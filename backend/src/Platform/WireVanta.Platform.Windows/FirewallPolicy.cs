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

    public FirewallTarget ResolveTarget(int processId, Guid ruleId)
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

        using var process = OpenProcess(0x1000, false, processId);
        var path = new StringBuilder(1025);
        var size = path.Capacity;
        if (process.IsInvalid || !QueryFullProcessImageName(process, 0, path, ref size))
        {
            throw new Win32Exception(Marshal.GetLastPInvokeError());
        }
        if (!TryCanonicalize(path.ToString(), out var full) ||
            Path.GetFileName(full).StartsWith("WireVanta.", StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("The selected Windows process has no eligible image.");
        }
        var id = GetId(full);
        return ReadExpected(policy, id) ?? new FirewallTarget(id, full, false, false);
    }

    public bool Verify(Guid ruleId, bool expectedEnabled, bool expectedExists)
    {
        dynamic policy = OpenPolicy();
        FirewallTarget? rule = ReadExpected(policy, ruleId);
        return (int)policy.LocalPolicyModifyState == 0 && (rule is not null) == expectedExists &&
            (rule?.OriginallyEnabled ?? false) == expectedEnabled;
    }

    public static string Apply(Guid id, string path, bool previousEnabled, bool previousExists, bool enable)
    {
        if (!TryCanonicalize(path, out var full) || GetId(full) != id || (enable && !File.Exists(full)))
        {
            throw new ArgumentException("Invalid firewall target.");
        }
        dynamic policy = OpenPolicy();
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

        dynamic rule = existing ?? CreateRule(id, full);
        try
        {
            rule.Enabled = enable;
            if (before is null)
            {
                policy.Rules.Add(rule);
            }
            var observed = ReadExpected(OpenPolicy(), id);
            if (observed?.OriginallyEnabled == enable)
            {
                return "applied";
            }
        }
        catch (COMException)
        {
            // Reopen the policy and verify ownership again before attempting rollback.
        }

        dynamic rollbackPolicy = OpenPolicy();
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
        var verified = ReadExpected(OpenPolicy(), id);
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

    [DllImport("kernel32.dll", EntryPoint = "QueryFullProcessImageNameW", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool QueryFullProcessImageName(SafeProcessHandle process, int flags, StringBuilder path, ref int size);
}
