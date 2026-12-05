using System.Diagnostics;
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
    public void ProtectsCoreWindowsAndWireVantaImagesBeforeAnEnableOperation()
    {
        var windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        Assert.False(FirewallPolicy.TryEligiblePath(Path.Combine(windows, "System32", "lsass.exe"), out _));
        Assert.False(FirewallPolicy.TryEligiblePath(@"C:\Apps\WireVanta.Desktop.exe", out _));
        Assert.True(FirewallPolicy.TryEligiblePath(@"C:\Apps\fixture.exe", out _));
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

    [Fact]
    public void ReadsTheActualImageAndCreationTimeAndRejectsARecycledPid()
    {
        using var current = Process.GetCurrentProcess();
        var firewall = new FirewallPolicy(true);
        var candidate = Assert.IsType<WireVanta.Abstractions.FirewallApplication>(firewall.ReadApplication(current.Id, out var result));
        Assert.Equal("verified", result);
        Assert.Equal(current.StartTime.ToUniversalTime().ToFileTimeUtc(), candidate.CreatedFileTime);
        Assert.Equal(Path.GetFileNameWithoutExtension(Environment.ProcessPath), candidate.Name, ignoreCase: true);
        Assert.Null(firewall.ReadApplication(0, out result));
        Assert.Equal("invalid-pid", result);
        Assert.Null(firewall.ReadApplication(int.MaxValue, out result));
        Assert.StartsWith("open:", result);
        Assert.True(FirewallPolicy.MatchesRunningImage(current.Id, candidate.CreatedFileTime, Environment.ProcessPath!));
        Assert.False(FirewallPolicy.MatchesRunningImage(current.Id, candidate.CreatedFileTime - 1, Environment.ProcessPath!));
        Assert.False(FirewallPolicy.MatchesRunningImage(current.Id, candidate.CreatedFileTime, @"C:\Fixtures\substitute.exe"));

        if (firewall.Read().CanModify)
        {
            Assert.Throws<ArgumentException>(() => firewall.ResolveTarget(current.Id, Guid.Empty, candidate.CreatedFileTime - 1));
            Assert.Throws<ArgumentException>(() => firewall.ResolveTarget(current.Id, Guid.Empty, candidate.CreatedFileTime, @"C:\Fixtures\substitute.exe"));
            Assert.Equal(Environment.ProcessPath, firewall.ResolveTarget(current.Id, Guid.Empty, candidate.CreatedFileTime).Path, ignoreCase: true);
            Assert.True(firewall.Verify(Guid.NewGuid(), false, false));
            Assert.False(firewall.Verify(Guid.NewGuid(), true, true));
        }
    }
}
