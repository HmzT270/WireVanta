using WireVanta.Platform.Windows;
using Xunit;

namespace WireVanta.Service.Tests;

public sealed class FirewallTests
{
    [Theory]
    [InlineData(@"\\server\share\tool.exe")]
    [InlineData(@"\\?\C:\apps\tool.exe")]
    [InlineData(@"C:\apps\..\tool.exe")]
    [InlineData(@"C:\apps\tool.exe:other.exe")]
    [InlineData(@"%TEMP%\tool.exe")]
    public void RejectsNetworkDeviceAndAmbiguousPaths(string path)
    {
        Assert.False(FirewallPolicy.TryCanonicalize(path, out _));
    }

    [Fact]
    public void ReadsRealWindowsFirewallPolicyWithoutEnablingChangesInDevelopment()
    {
        var view = new FirewallPolicy(false).Read();
        Assert.Contains(view.Status, new[] { "ready", "policy-restricted" });
        Assert.False(view.CanModify);
        Assert.Throws<UnauthorizedAccessException>(() => new FirewallPolicy(false).ResolveTarget(Environment.ProcessId, Guid.Empty));
    }

    [Fact]
    public void DeniesAnUnboundTargetBeforeCallingCom()
    {
        Assert.Throws<ArgumentException>(() =>
            FirewallPolicy.Apply(Guid.Empty, @"C:\test\fixture.exe", false, false, true));
    }
}
