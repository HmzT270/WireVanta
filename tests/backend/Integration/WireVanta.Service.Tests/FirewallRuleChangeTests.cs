using System.Collections;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using WireVanta.Platform.Windows;
using Xunit;

namespace WireVanta.Service.Tests;

public sealed class FirewallRuleChangeTests
{
    private static readonly string Executable = Environment.ProcessPath!;
    private static readonly Guid RuleId = new(SHA256.HashData(Encoding.UTF8.GetBytes(Executable.ToUpperInvariant())).AsSpan(0, 16));

    [Fact]
    public void AppliesOnceChecksThePreviousStateAndDisablesTheOwnedRule()
    {
        var policy = new TestPolicy();
        Assert.Equal("applied", Change(policy, false, false, true));
        Assert.True(Assert.Single(policy.Rules).Enabled);
        Assert.Equal("unchanged", Change(policy, true, true, true));
        Assert.Equal("conflict", Change(policy, false, false, false));
        Assert.Equal("applied", Change(policy, true, true, false));
        Assert.False(Assert.Single(policy.Rules).Enabled);
    }

    [Fact]
    public void RemovesOnlyItsNewRuleWhenTheWindowsAddReportsAnErrorAfterWriting()
    {
        var policy = new TestPolicy();
        policy.Rules.Add(new TestRule(Guid.NewGuid(), Executable));
        policy.Rules.FailNextAdd = true;
        Assert.Equal("rolled-back", Change(policy, false, false, true));
        Assert.NotEqual(RuleId.ToString("N"), Assert.Single(policy.Rules).Name.Split('.')[^1]);
    }

    [Fact]
    public void RestoresAnExistingOwnedRuleWhenThePropertyWriteFails()
    {
        var policy = new TestPolicy();
        var rule = new TestRule(RuleId, Executable) { FailNextWrite = true };
        policy.Rules.Add(rule);
        Assert.Equal("rolled-back", Change(policy, false, true, true));
        Assert.Same(rule, Assert.Single(policy.Rules));
        Assert.False(rule.Enabled);
    }

    [Fact]
    public void LeavesForeignOrAmbiguousRulesAndPolicyRestrictedMachinesAlone()
    {
        var policy = new TestPolicy { LocalPolicyModifyState = 1 };
        Assert.Equal("policy-restricted", Change(policy, false, false, true));
        Assert.Empty(policy.Rules);
        policy.LocalPolicyModifyState = 0;
        var rule = new TestRule(RuleId, Executable) { Grouping = "Other product" };
        policy.Rules.Add(rule);
        Assert.Throws<InvalidOperationException>(() => Change(policy, true, true, false));
        Assert.Equal("Other product", Assert.Single(policy.Rules).Grouping);
        policy.Rules.Add(new TestRule(RuleId, Executable));
        Assert.Throws<InvalidOperationException>(() => Change(policy, true, true, false));
    }

    [Fact]
    public void InstallerRemovalRequiresAnExactOwnedRuleAndReadsBackItsRemoval()
    {
        var policy = new TestPolicy();
        var owned = new TestRule(RuleId, Executable);
        var foreign = new TestRule(RuleId, Executable) { Grouping = "Other product" };
        policy.Rules.Add(foreign);
        Assert.False(FirewallPolicy.RemoveInstallerOwnedRule(RuleId, () => policy));
        Assert.Same(foreign, Assert.Single(policy.Rules));
        policy.Rules.Remove(foreign.Name);
        policy.Rules.Add(owned);
        policy.LocalPolicyModifyState = 1;
        Assert.Throws<InvalidOperationException>(() => FirewallPolicy.RemoveInstallerOwnedRule(RuleId, () => policy));
        Assert.Same(owned, Assert.Single(policy.Rules));
        policy.LocalPolicyModifyState = 0;
        var reads = 0;
        Assert.True(FirewallPolicy.RemoveInstallerOwnedRule(RuleId, () => { reads++; return policy; }));
        Assert.Equal(2, reads);
        Assert.Empty(policy.Rules);
    }

    private static string Change(TestPolicy policy, bool wasEnabled, bool existed, bool enable) =>
        FirewallPolicy.Apply(RuleId, Executable, wasEnabled, existed, enable, () => policy, (id, path) => new TestRule(id, path));

    public sealed class TestPolicy
    {
        public int LocalPolicyModifyState { get; set; }
        public TestRules Rules { get; } = new();
    }

    public sealed class TestRules : IEnumerable<TestRule>
    {
        private readonly List<TestRule> rules = [];
        public bool FailNextAdd { get; set; }
        public void Add(TestRule rule)
        {
            rules.Add(rule);
            if (FailNextAdd)
            {
                FailNextAdd = false;
                throw new COMException("fixture partial write");
            }
        }
        public void Remove(string name) => rules.RemoveAll(rule => rule.Name == name);
        public IEnumerator<TestRule> GetEnumerator() => rules.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }

    public sealed class TestRule(Guid id, string path)
    {
        private bool enabled;
        public string Name { get; } = "WireVanta.Block." + id.ToString("N");
        public string Grouping { get; set; } = "WireVanta.Managed";
        public string Description { get; } = "WireVanta outbound application block " + id.ToString("N");
        public string ApplicationName { get; } = path;
        public int Direction => 2;
        public int Action => 0;
        public int Protocol => 256;
        public int Profiles => 7;
        public string? ServiceName => null;
        public string InterfaceTypes => "All";
        public string LocalAddresses => "*";
        public string RemoteAddresses => "*";
        public bool FailNextWrite { get; set; }
        public bool Enabled
        {
            get => enabled;
            set
            {
                enabled = value;
                if (FailNextWrite)
                {
                    FailNextWrite = false;
                    throw new COMException("fixture partial write");
                }
            }
        }
    }
}
