using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Pipes;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Windows;
using WireVanta.Platform.Windows;

namespace WireVanta.Desktop;

internal static class ReadersElevation
{
    private const string Prefix = "WireVanta.Readers.";
    private static int active;

    internal static string Status()
    {
        if (!FirewallElevation.IsInstalledImage() || !WireVantaServiceControl.IsTrustedService()) return "unavailable";
        try
        {
            using var identity = WindowsIdentity.GetCurrent();
            using var current = Process.GetCurrentProcess();
            if (identity.User is not { } user || !ScmCommandRelay.IsStandardInteractiveAccount(identity, (uint)current.SessionId))
                return "unavailable";
            var group = InstallerReaders.ReadOwnedSid();
            if (new WindowsPrincipal(identity).IsInRole(group)) return "member";
            return InstallerReaders.HasOwnedMembership(group, user) ? "sign-in-required" : "eligible";
        }
        catch (Exception ex) when (IsReadFailure(ex)) { return "unavailable"; }
    }

    internal static async Task<string> RequestAsync(CultureInfo culture, Window window, CancellationToken cancellationToken)
    {
        if (Interlocked.CompareExchange(ref active, 1, 0) != 0) return "busy";
        var dispatched = false;
        Task<Process?>? launch = null;
        try
        {
            var status = Status();
            if (status != "eligible") return status;
            if (MessageBox.Show(window, NativeText.Get("ReadersRequest", culture), "WireVanta",
                    MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes)
                return "cancelled";
            cancellationToken.ThrowIfCancellationRequested();
            using var identity = WindowsIdentity.GetCurrent();
            using var current = Process.GetCurrentProcess();
            var requester = identity.User!;
            var operation = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            deadline.CancelAfter(TimeSpan.FromSeconds(120));
            var token = deadline.Token;
            using var pipe = ScmCommandRelay.CreateLocalPipe(Prefix + operation, requester);
            launch = Task.Run(() => Process.Start(new ProcessStartInfo
            {
                FileName = Environment.ProcessPath!,
                Arguments = "--privileged-readers " + operation,
                UseShellExecute = true,
                Verb = "runas",
                WorkingDirectory = AppContext.BaseDirectory
            }), token);
            using var elevated = await launch.WaitAsync(token);
            if (elevated is null) return "unavailable";
            await pipe.WaitForConnectionAsync(token);
            if (!ScmCommandRelay.GetNamedPipeClientProcessId(pipe.SafePipeHandle, out var peer) || peer != elevated.Id)
                return "unavailable";
            var approval = new byte[1];
            await pipe.ReadExactlyAsync(approval, token);
            if (!ScmCommandRelay.IsElevatedPeer(pipe, current.SessionId)) return "unavailable";
            if (approval[0] != 1) return "cancelled";
            var claim = new byte[32];
            try
            {
                await pipe.ReadExactlyAsync(claim, token);
                token.ThrowIfCancellationRequested();
                dispatched = true;
                await pipe.WriteAsync(claim, token);
            }
            finally { CryptographicOperations.ZeroMemory(claim); }
            await elevated.WaitForExitAsync(token);
            var verified = elevated.ExitCode == 0 && (Status() is "member" or "sign-in-required");
            return verified ? "sign-in-required" : "unconfirmed";
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == 1223) { return "cancelled"; }
        catch (Exception ex) when (IsReadFailure(ex) || ex is OperationCanceledException)
        {
            if (launch is { IsCompleted: false })
                _ = launch.ContinueWith(task => task.Result?.Dispose(), CancellationToken.None,
                    TaskContinuationOptions.OnlyOnRanToCompletion, TaskScheduler.Default);
            return dispatched ? "unconfirmed" : ex is OperationCanceledException ? "cancelled" : "unavailable";
        }
        finally { Volatile.Write(ref active, 0); }
    }

    internal static int Execute(string operation)
    {
        if (!FirewallElevation.IsInstalledImage() || operation.Length != 32 || !operation.All(char.IsAsciiHexDigit)) return 2;
        using var identity = WindowsIdentity.GetCurrent();
        if (!ScmCommandRelay.IsElevated(identity, out var session) || identity.User is not { } approver || session == 0) return 2;
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(120));
        var token = deadline.Token;
        try
        {
            using var pipe = new NamedPipeClientStream(".", Prefix + operation, PipeAccessRights.ReadWrite | PipeAccessRights.Synchronize,
                PipeOptions.Asynchronous, TokenImpersonationLevel.Identification, HandleInheritability.None);
            pipe.ConnectAsync(token).GetAwaiter().GetResult();
            if (!ScmCommandRelay.GetNamedPipeServerProcessId(pipe.SafePipeHandle, out var pid) || pid is 0 or > int.MaxValue)
                return 3;
            using var parent = Process.GetProcessById((int)pid);
            var initial = ReadBinding(parent, session, approver);
            if (initial is null || !WireVantaServiceControl.IsTrustedService()) return 3;
            var culture = CultureInfo.CurrentUICulture;
            var question = string.Format(culture, NativeText.Get("ReadersApprove", culture), initial.Requester.Translate(typeof(NTAccount)).Value);
            var approved = MessageBox.Show(question, "WireVanta", MessageBoxButton.YesNo, MessageBoxImage.Warning,
                MessageBoxResult.No) == MessageBoxResult.Yes;
            pipe.WriteAsync(new byte[] { approved ? (byte)1 : (byte)0 }, token).AsTask().GetAwaiter().GetResult();
            if (!approved) return 4;

            using var claim = new ReadersClaim(initial, TimeProvider.System);
            using var claimDeadline = CancellationTokenSource.CreateLinkedTokenSource(token);
            claimDeadline.CancelAfter(TimeSpan.FromSeconds(30));
            var claimToken = claimDeadline.Token;
            var challenge = claim.ReadToken();
            var response = new byte[32];
            try
            {
                pipe.WriteAsync(challenge, claimToken).AsTask().GetAwaiter().GetResult();
                pipe.ReadExactlyAsync(response, claimToken).AsTask().GetAwaiter().GetResult();
                var current = ReadBinding(parent, session, approver);
                claimToken.ThrowIfCancellationRequested();
                if (current is null || !claim.TryConsume(response, current)) return 3;
            }
            finally
            {
                CryptographicOperations.ZeroMemory(challenge);
                CryptographicOperations.ZeroMemory(response);
            }
            if (!ScmCommandRelay.AuditReader(operation, initial.Requester.Value, approver.Value, "claimed") ||
                ReadBinding(parent, session, approver) != initial || claimToken.IsCancellationRequested) return 3;
            try
            {
                var verified = InstallerReaders.GrantOwnedMembership(initial.Group, initial.Requester);
                return ScmCommandRelay.AuditReader(operation, initial.Requester.Value, approver.Value,
                    verified ? "verified" : "needs-reconciliation") && verified ? 0 : 3;
            }
            catch (Exception ex) when (IsReadFailure(ex))
            {
                _ = ScmCommandRelay.AuditReader(operation, initial.Requester.Value, approver.Value, "needs-reconciliation");
                return 3;
            }
        }
        catch (Exception ex) when (IsReadFailure(ex) || ex is OperationCanceledException) { return 3; }
    }

    private static ReadersBinding? ReadBinding(Process process, uint session, SecurityIdentifier approver)
    {
        if (process.HasExited || process.SessionId != session ||
            !string.Equals(process.MainModule?.FileName, Environment.ProcessPath, StringComparison.OrdinalIgnoreCase) ||
            !ScmCommandRelay.OpenProcessToken(process.SafeHandle, 0x0008, out var token)) return null;
        using (token)
        using (var identity = new WindowsIdentity(token.DangerousGetHandle()))
        {
            if (identity.User is not { } requester || requester.Equals(approver) ||
                !ScmCommandRelay.IsStandardInteractiveAccount(identity, session)) return null;
            var binding = new ReadersBinding(requester, approver, InstallerReaders.ReadOwnedSid(), session,
                process.Id, process.StartTime.ToUniversalTime().ToFileTimeUtc());
            return process.HasExited ? null : binding;
        }
    }

    private static bool IsReadFailure(Exception ex) => ex is IOException or UnauthorizedAccessException or Win32Exception or
        ArgumentException or InvalidOperationException or System.Security.SecurityException or IdentityNotMappedException;
}
