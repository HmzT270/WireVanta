using System.ComponentModel;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Win32.SafeHandles;

namespace WireVanta.IPC.Server;

public static class PipeTransport
{
    public static void Configure(WebApplicationBuilder builder, string pipeName, bool production,
        Func<SecurityIdentifier>? readOwnedReaders = null)
    {
        builder.Services.AddSingleton(new ObservationQueries(TimeProvider.System));
        builder.WebHost.UseKestrelCore();
        builder.WebHost.ConfigureKestrel(options =>
        {
            options.Limits.MaxConcurrentConnections = 32;
            options.ListenNamedPipe(pipeName, listen => listen.Protocols = HttpProtocols.Http2);
        });
        builder.WebHost.UseNamedPipes(options =>
        {
            if (production)
            {
                using var identity = WindowsIdentity.GetCurrent();
                var security = ProductionSecurity(identity.User, readOwnedReaders ??
                    throw new InvalidOperationException("An owned Readers SID is required for the installed service."));
                options.CurrentUserOnly = false;
                options.CreateNamedPipeServerStream = context =>
                    CreateLocalPipe(context.NamedPipeEndPoint.PipeName, security);
            }
        });
        builder.Services.AddGrpc(options =>
        {
            options.MaxReceiveMessageSize = 1024 * 1024;
            options.MaxSendMessageSize = 1024 * 1024;
            options.EnableDetailedErrors = false;
        });
    }

    public static void Map(WebApplication app)
    {
        app.MapGrpcService<HealthEndpoint>();
        app.MapGrpcService<TelemetryEndpoint>();
        app.MapGrpcService<NetworkEndpoint>();
        app.MapGrpcService<FirewallEndpoint>();
        app.MapGrpcService<UsageEndpoint>();
        app.MapGrpcService<OperationsEndpoint>();
        app.MapGrpcService<AnalyticsEndpoint>();
    }

    internal static PipeSecurity ProductionSecurity(SecurityIdentifier? owner, Func<SecurityIdentifier> readLocalReaders)
    {
        if (owner?.IsWellKnown(WellKnownSidType.LocalServiceSid) != true)
        {
            throw new InvalidOperationException("The installed service must run as LocalService.");
        }

        var localReaders = readLocalReaders();
        var acl = new PipeSecurity();
        acl.AddAccessRule(new PipeAccessRule(owner,
            PipeAccessRights.ReadWrite | PipeAccessRights.CreateNewInstance, AccessControlType.Allow));
        acl.AddAccessRule(new PipeAccessRule(localReaders, PipeAccessRights.ReadWrite, AccessControlType.Allow));
        acl.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null),
            PipeAccessRights.ReadWrite, AccessControlType.Allow));
        acl.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null),
            PipeAccessRights.ReadWrite, AccessControlType.Allow));
        return acl;
    }

    internal static NamedPipeServerStream CreateLocalPipe(string name, PipeSecurity security)
    {
        const string prefix = @"\\.\pipe\";
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (name.Length > 256 - prefix.Length || name.AsSpan().ContainsAny('\\', '/', '\0'))
        {
            throw new ArgumentException("The local pipe name is outside the supported Windows pipe namespace.", nameof(name));
        }

        const uint overlappedDuplex = 0x40000003;
        const uint rejectRemoteClients = 0x00000008;
        var descriptor = security.GetSecurityDescriptorBinaryForm();
        var data = Marshal.AllocHGlobal(descriptor.Length);
        try
        {
            Marshal.Copy(descriptor, 0, data, descriptor.Length);
            var attributes = new SecurityAttributes { Length = Marshal.SizeOf<SecurityAttributes>(), Descriptor = data };
            var handle = CreateNamedPipe(prefix + name, overlappedDuplex, rejectRemoteClients,
                255, 0, 0, 0, ref attributes);
            if (handle.IsInvalid)
            {
                var error = Marshal.GetLastPInvokeError();
                handle.Dispose();
                throw new Win32Exception(error);
            }

            try
            {
                return new NamedPipeServerStream(PipeDirection.InOut, isAsync: true, isConnected: false, handle);
            }
            catch
            {
                handle.Dispose();
                throw;
            }
        }
        finally
        {
            Marshal.FreeHGlobal(data);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SecurityAttributes
    {
        public int Length;
        public IntPtr Descriptor;
        public int InheritHandle;
    }

    [DllImport("kernel32.dll", EntryPoint = "CreateNamedPipeW", CharSet = CharSet.Unicode, SetLastError = true, ExactSpelling = true)]
    private static extern SafePipeHandle CreateNamedPipe(string name, uint openMode, uint pipeMode,
        uint maxInstances, uint outboundBuffer, uint inboundBuffer, uint timeout, ref SecurityAttributes attributes);
}
