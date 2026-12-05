using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Windows;
using Microsoft.Win32.SafeHandles;

namespace WireVanta.Desktop;

internal static class ScmCommandRelay
{
    private const string Prefix = "WireVanta.Scm.";

    public static async Task<bool> RequestAsync(ServiceAction action, CancellationToken cancellationToken)
    {
        if (!FirewallElevation.IsInstalledImage() || !WireVantaServiceControl.IsTrustedService() || !Enum.IsDefined(action))
            return false;
        using var identity = WindowsIdentity.GetCurrent();
        if (identity.User is not { } owner) return false;
        var id = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(TimeSpan.FromSeconds(120));
        var token = deadline.Token;
        using var pipe = CreateLocalPipe(Prefix + id, owner);
        var launch = Task.Run(() => Process.Start(new ProcessStartInfo
        {
            FileName = Environment.ProcessPath!,
            Arguments = "--privileged-scm " + id,
            UseShellExecute = true,
            Verb = "runas",
            WorkingDirectory = AppContext.BaseDirectory
        }), token);
        try
        {
            using var helper = await launch.WaitAsync(token);
            if (helper is null) return false;
            await pipe.WaitForConnectionAsync(token);
            if (!GetNamedPipeClientProcessId(pipe.SafePipeHandle, out var helperPid) || helperPid != helper.Id)
                return false;
            using var current = Process.GetCurrentProcess();
            var hello = new byte[1];
            await pipe.ReadExactlyAsync(hello, token);
            if (hello[0] != 1 || !IsElevatedPeer(pipe, current.SessionId)) return false;

            var request = RandomNumberGenerator.GetBytes(33);
            request[0] = (byte)action;
            await pipe.WriteAsync(request, token);
            var answer = new byte[33];
            await pipe.ReadExactlyAsync(answer, token);
            if (answer[0] != 1 || !IsElevatedPeer(pipe, current.SessionId) ||
                !CryptographicOperations.FixedTimeEquals(request.AsSpan(1), answer.AsSpan(1))) return false;
            token.ThrowIfCancellationRequested();
            await pipe.WriteAsync(new byte[] { 1 }, token);
            await helper.WaitForExitAsync(token);
            return helper.ExitCode == 0 && WireVantaServiceControl.Verify(action);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or Win32Exception
            or InvalidOperationException or OperationCanceledException)
        {
            if (!launch.IsCompleted)
            {
                _ = launch.ContinueWith(task => task.Result?.Dispose(), CancellationToken.None,
                    TaskContinuationOptions.OnlyOnRanToCompletion, TaskScheduler.Default);
            }
            return false;
        }
    }

    public static int Execute(string id)
    {
        if (!FirewallElevation.IsInstalledImage() || id.Length != 32 || !id.All(char.IsAsciiHexDigit)) return 2;
        using var approver = WindowsIdentity.GetCurrent();
        if (!IsElevated(approver, out var session) || session == 0 || approver.User is not { } admin) return 2;
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(120));
        try
        {
            using var pipe = new NamedPipeClientStream(".", Prefix + id, PipeAccessRights.ReadWrite | PipeAccessRights.Synchronize,
                PipeOptions.Asynchronous, TokenImpersonationLevel.Identification, HandleInheritability.None);
            pipe.ConnectAsync(deadline.Token).GetAwaiter().GetResult();
            var requester = FindRequester(pipe.SafePipeHandle, session);
            if (requester is null) return 3;

            pipe.WriteAsync(new byte[] { 1 }, deadline.Token).AsTask().GetAwaiter().GetResult();
            var request = new byte[33];
            pipe.ReadExactlyAsync(request, deadline.Token).AsTask().GetAwaiter().GetResult();
            var action = (ServiceAction)request[0];
            if (!Enum.IsDefined(action) || !WireVantaServiceControl.IsTrustedService()) return 3;
            var culture = CultureInfo.CurrentUICulture;
            var prompt = NativeText.Get("ConfirmService", culture) + "\n\n" + NativeText.Get(ActionText(action), culture);
            request[0] = MessageBox.Show(prompt, "WireVanta", MessageBoxButton.YesNo, MessageBoxImage.Warning,
                MessageBoxResult.No) == MessageBoxResult.Yes ? (byte)1 : (byte)0;
            pipe.WriteAsync(request, deadline.Token).AsTask().GetAwaiter().GetResult();
            if (request[0] != 1) return 4;
            var claim = new byte[1];
            pipe.ReadExactlyAsync(claim, deadline.Token).AsTask().GetAwaiter().GetResult();
            if (claim[0] != 1 || deadline.IsCancellationRequested) return 3;

            if (!Audit(id, action.ToString(), requester, admin.Value, "claimed")) return 3;
            using var execution = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            var verified = WireVantaServiceControl.Apply(action, execution.Token);
            return Audit(id, action.ToString(), requester, admin.Value, verified ? "verified" : "needs-reconciliation") && verified ? 0 : 3;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or Win32Exception or ArgumentException
            or InvalidOperationException or OperationCanceledException)
        {
            return 3;
        }
    }

    public static string ActionText(ServiceAction action) => action switch
    {
        ServiceAction.Start => "TrayStart",
        ServiceAction.Stop => "TrayStop",
        _ => "TrayRestart"
    };

    internal static bool IsElevatedPeer(NamedPipeServerStream pipe, int session)
    {
        var valid = false;
        pipe.RunAsClient(() =>
        {
            using var identity = WindowsIdentity.GetCurrent(true);
            valid = identity is not null && IsElevated(identity, out var peerSession) && peerSession == session;
        });
        return valid;
    }

    internal static bool IsElevated(WindowsIdentity identity, out uint session)
    {
        session = 0;
        return GetTokenInformation(identity.AccessToken, 12, out session, sizeof(uint), out _) &&
            GetTokenInformation(identity.AccessToken, 20, out var elevated, sizeof(uint), out _) &&
            elevated != 0 && new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
    }

    internal static bool IsStandardInteractiveAccount(WindowsIdentity identity, uint session)
    {
        var interactive = new SecurityIdentifier(WellKnownSidType.InteractiveSid, null);
        return session != 0 && identity.User?.IsAccountSid() == true && identity.Groups?.Contains(interactive) == true &&
            GetTokenInformation(identity.AccessToken, 12, out var actual, sizeof(uint), out _) && actual == session &&
            GetTokenInformation(identity.AccessToken, 18, out var elevationType, sizeof(uint), out _) && elevationType == 1 &&
            GetTokenInformation(identity.AccessToken, 20, out var elevated, sizeof(uint), out _) && elevated == 0;
    }

    private static string? FindRequester(SafePipeHandle pipe, uint session)
    {
        if (!GetNamedPipeServerProcessId(pipe, out var pid) || pid == 0) return null;
        using var peer = Process.GetProcessById((int)pid);
        if (peer.SessionId != session || !string.Equals(peer.MainModule?.FileName, Environment.ProcessPath, StringComparison.OrdinalIgnoreCase) ||
            !OpenProcessToken(peer.SafeHandle, 0x0008, out var token))
            return null;
        using (token)
        using (var identity = new WindowsIdentity(token.DangerousGetHandle()))
            return identity.User?.Value;
    }

    internal static NamedPipeServerStream CreateLocalPipe(string name, SecurityIdentifier owner)
    {
        var acl = new PipeSecurity();
        acl.AddAccessRule(new PipeAccessRule(owner, PipeAccessRights.FullControl, AccessControlType.Allow));
        acl.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null),
            PipeAccessRights.ReadWrite, AccessControlType.Allow));
        var descriptor = acl.GetSecurityDescriptorBinaryForm();
        var data = Marshal.AllocHGlobal(descriptor.Length);
        try
        {
            Marshal.Copy(descriptor, 0, data, descriptor.Length);
            var access = new SecurityAttributes { Length = Marshal.SizeOf<SecurityAttributes>(), Descriptor = data };
            var handle = CreateNamedPipe(@"\\.\pipe\" + name, 0x40080003, 8, 1, 4096, 4096, 0, ref access);
            if (handle.IsInvalid)
            {
                var error = Marshal.GetLastPInvokeError();
                handle.Dispose();
                throw new Win32Exception(error);
            }
            try { return new NamedPipeServerStream(PipeDirection.InOut, true, false, handle); }
            catch { handle.Dispose(); throw; }
        }
        finally
        {
            Marshal.FreeHGlobal(data);
        }
    }

    internal static bool AuditReader(string id, string requester, string approver, string outcome) =>
        Audit(id, "GrantReader", requester, approver, outcome);

    private static bool Audit(string id, string action, string requester, string approver, string outcome)
    {
        var source = RegisterEventSource(null, "WireVanta");
        if (source == IntPtr.Zero) return false;
        try
        {
            string[] fields = [$"operation={id} action={action} requester={requester} approver={approver} outcome={outcome}"];
            return ReportEvent(source, 4, 0, 100, IntPtr.Zero, 1, 0, fields, IntPtr.Zero);
        }
        finally { _ = DeregisterEventSource(source); }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SecurityAttributes
    {
        public int Length;
        public IntPtr Descriptor;
        public int InheritHandle;
    }

    [DllImport("kernel32.dll", EntryPoint = "CreateNamedPipeW", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern SafePipeHandle CreateNamedPipe(string name, uint openMode, uint pipeMode,
        uint maxInstances, uint outboundBuffer, uint inboundBuffer, uint timeout, ref SecurityAttributes attributes);
    [DllImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool GetNamedPipeClientProcessId(SafePipeHandle pipe, out uint processId);
    [DllImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool GetNamedPipeServerProcessId(SafePipeHandle pipe, out uint processId);
    [DllImport("advapi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool OpenProcessToken(SafeProcessHandle process, uint desiredAccess, out SafeAccessTokenHandle token);
    [DllImport("advapi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetTokenInformation(SafeAccessTokenHandle token, int kind, out uint value, int length, out int required);
    [DllImport("advapi32.dll", EntryPoint = "RegisterEventSourceW", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern IntPtr RegisterEventSource(string? server, string source);
    [DllImport("advapi32.dll", EntryPoint = "ReportEventW", CharSet = CharSet.Unicode, ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ReportEvent(IntPtr source, ushort type, ushort category, uint eventId, IntPtr sid,
        ushort numberOfStrings, uint size, [MarshalAs(UnmanagedType.LPArray, ArraySubType = UnmanagedType.LPWStr)] string[] fields, IntPtr rawData);
    [DllImport("advapi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeregisterEventSource(IntPtr source);
}
