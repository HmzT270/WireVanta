using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Security.Principal;
using Grpc.Core;
using Microsoft.AspNetCore.Connections.Features;
using Microsoft.Win32.SafeHandles;

namespace WireVanta.IPC.Server;

internal static class LocalCaller
{
    public static WindowsCaller Read(ServerCallContext context)
    {
        var pipe = context.GetHttpContext().Features.Get<IConnectionNamedPipeFeature>()?.NamedPipe;
        WindowsCaller? caller = null;
        try
        {
            pipe?.RunAsClient(() =>
            {
                using var identity = WindowsIdentity.GetCurrent(true);
                if (identity?.User is not { } sid || sid.IsWellKnown(WellKnownSidType.AnonymousSid) ||
                    !GetTokenInformation(identity.AccessToken, 12, out var session, sizeof(uint), out _) ||
                    !GetTokenInformation(identity.AccessToken, 20, out var elevation, sizeof(uint), out _))
                {
                    return;
                }
                caller = new WindowsCaller(sid.Value, session,
                    elevation != 0 && new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator));
            });
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or Win32Exception)
        {
            throw Denied();
        }
        return caller ?? throw Denied();
    }

    public static RpcException Denied() => new(new Status(StatusCode.PermissionDenied, "PERMISSION_REQUIRED"));

    [DllImport("advapi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetTokenInformation(SafeAccessTokenHandle token, int informationClass,
        out uint information, int bufferSize, out int returnLength);
}
