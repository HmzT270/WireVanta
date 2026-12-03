using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using Grpc.Core;
using WireVanta.IPC.Client;
using WireVanta.IPC.Server;
using Xunit;

namespace WireVanta.Service.Tests;

public sealed class PipeAccessTests
{
    [Fact]
    public void ProductionAclGrantsOnlyTheServiceTheRightToCreatePipeInstances()
    {
        var service = new SecurityIdentifier(WellKnownSidType.LocalServiceSid, null);
        var administrators = new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null);
        var system = new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null);
        var readers = new SecurityIdentifier("S-1-5-21-1-2-3-1001");
        var acl = PipeTransport.ProductionSecurity(service, () => readers);
        var rules = acl.GetAccessRules(true, false, typeof(SecurityIdentifier)).Cast<PipeAccessRule>()
            .ToDictionary(rule => (SecurityIdentifier)rule.IdentityReference);
        Assert.Equal(4, rules.Count);
        Assert.Equal(AccessControlType.Allow, rules[service].AccessControlType);
        Assert.True(rules[service].PipeAccessRights.HasFlag(PipeAccessRights.CreateNewInstance));
        foreach (var sid in new[] { readers, administrators, system })
        {
            Assert.Equal(AccessControlType.Allow, rules[sid].AccessControlType);
            Assert.True(rules[sid].PipeAccessRights.HasFlag(PipeAccessRights.ReadWrite));
            Assert.False(rules[sid].PipeAccessRights.HasFlag(PipeAccessRights.CreateNewInstance));
        }
        Assert.Throws<InvalidOperationException>(() => PipeTransport.ProductionSecurity(system, () => readers));
        Assert.Throws<InvalidOperationException>(() => PipeTransport.ProductionSecurity(null, () => readers));
    }

    [Fact]
    public void CreateLocalPipeRejectsUnsupportedAddressBeforeCallingWindows()
    {
        var acl = new PipeSecurity();
        Assert.Throws<ArgumentException>(() => PipeTransport.CreateLocalPipe("WireVanta." + new string('x', 300), acl));
        Assert.Throws<ArgumentException>(() => PipeTransport.CreateLocalPipe("WireVanta\\nested", acl));
        Assert.Throws<ArgumentException>(() => PipeTransport.CreateLocalPipe("WireVanta\0truncated", acl));
    }

    [Fact]
    public void CreateLocalPipePropagatesNativeFailureWhenAnExclusivePipeAlreadyExists()
    {
        using var identity = WindowsIdentity.GetCurrent();
        var acl = new PipeSecurity();
        acl.AddAccessRule(new PipeAccessRule(identity.User!, PipeAccessRights.FullControl, AccessControlType.Allow));
        var name = "WireVanta.Test." + Guid.NewGuid().ToString("N");
        using var exclusive = new NamedPipeServerStream(name, PipeDirection.InOut, maxNumberOfServerInstances: 1,
            PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
        var result = Assert.Throws<System.ComponentModel.Win32Exception>(() =>
            PipeTransport.CreateLocalPipe(name, acl));
        Assert.NotEqual(0, result.NativeErrorCode);
    }

    [Fact]
    public async Task ClientCanUseDuplexPipeWithoutServerInstancePermission()
    {
        using var identity = WindowsIdentity.GetCurrent();
        var acl = new PipeSecurity();
        acl.AddAccessRule(new PipeAccessRule(identity.User!, PipeAccessRights.CreateNewInstance, AccessControlType.Deny));
        acl.AddAccessRule(new PipeAccessRule(identity.User!, PipeAccessRights.ReadWrite, AccessControlType.Allow));
        var name = "WireVanta.Test." + Guid.NewGuid().ToString("N");
        using var server = PipeTransport.CreateLocalPipe(name, acl);

        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        using var client = new LocalHealthClient(name);
        var call = client.GetAsync(deadline.Token);
        try
        {
            await server.WaitForConnectionAsync(deadline.Token);
            var header = new byte[24];
            await server.ReadExactlyAsync(header, deadline.Token);
            Assert.Equal("PRI * HTTP/2.0\r\n\r\nSM\r\n\r\n", Encoding.ASCII.GetString(header));
        }
        finally
        {
            await deadline.CancelAsync();
            await Assert.ThrowsAsync<RpcException>(() => call);
        }
    }
}
