using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace WireVanta.Desktop;

internal enum ServiceAction : byte { Start = 1, Stop = 2, Restart = 3 }

internal static class WireVantaServiceControl
{
    private const uint Connect = 1;
    private const uint QueryConfig = 1;
    private const uint QueryStatus = 4;
    private const uint StartRight = 0x10;
    private const uint StopRight = 0x20;
    private const int ServiceDoesNotExist = 1060;
    private const uint Stopped = 1;
    private const uint StartPending = 2;
    private const uint Running = 4;
    private const uint OwnProcess = 0x10;

    public static bool IsTrustedService()
    {
        using var manager = OpenSCManager(null, null, Connect);
        if (manager.IsInvalid) return false;
        using var service = OpenService(manager, "WireVanta", QueryConfig);
        return !service.IsInvalid && HasExpectedConfiguration(service);
    }

    public static string ReadLocalState()
    {
        using var manager = OpenSCManager(null, null, Connect);
        if (manager.IsInvalid) return "unknown";

        using var service = OpenService(manager, "WireVanta", QueryConfig | QueryStatus);
        if (service.IsInvalid)
            return Marshal.GetLastPInvokeError() == ServiceDoesNotExist ? "not-installed" : "unknown";

        if (!HasExpectedConfiguration(service)) return "unknown";
        return State(service) switch
        {
            Stopped => "stopped",
            StartPending => "starting",
            Running => "running",
            _ => "unknown"
        };
    }

    public static bool Verify(ServiceAction action)
    {
        using var manager = OpenSCManager(null, null, Connect);
        if (manager.IsInvalid) return false;
        using var service = OpenService(manager, "WireVanta", QueryConfig | QueryStatus);
        return !service.IsInvalid && HasExpectedConfiguration(service) &&
            State(service) == (action == ServiceAction.Stop ? Stopped : Running);
    }

    public static bool Apply(ServiceAction action, CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(action)) return false;
        using var manager = OpenSCManager(null, null, Connect);
        if (manager.IsInvalid) return false;
        var rights = QueryConfig | QueryStatus;
        if (action is ServiceAction.Start or ServiceAction.Restart) rights |= StartRight;
        if (action is ServiceAction.Stop or ServiceAction.Restart) rights |= StopRight;
        using var service = OpenService(manager, "WireVanta", rights);
        if (service.IsInvalid || !HasExpectedConfiguration(service)) return false;
        if (action is ServiceAction.Stop or ServiceAction.Restart && State(service) != Stopped)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!ControlService(service, 1, out _) || !WaitFor(service, Stopped, cancellationToken)) return false;
        }
        if (action is ServiceAction.Start or ServiceAction.Restart && State(service) != Running)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!StartService(service, 0, IntPtr.Zero) || !WaitFor(service, Running, cancellationToken)) return false;
        }
        return Verify(action);
    }

    private static bool WaitFor(ScmHandle service, uint expected, CancellationToken cancellationToken)
    {
        var stop = DateTime.UtcNow.AddSeconds(12);
        do
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (State(service) == expected) return true;
            if (cancellationToken.WaitHandle.WaitOne(200)) cancellationToken.ThrowIfCancellationRequested();
        } while (DateTime.UtcNow < stop);
        return false;
    }

    private static uint State(ScmHandle service) =>
        QueryServiceStatus(service, out var status) ? status.CurrentState : 0;

    private static bool HasExpectedConfiguration(ScmHandle service)
    {
        _ = QueryServiceConfig(service, IntPtr.Zero, 0, out var bytes);
        if (bytes is < 1 or > 8192) return false;
        var buffer = Marshal.AllocHGlobal(bytes);
        try
        {
            if (!QueryServiceConfig(service, buffer, bytes, out _)) return false;
            var config = Marshal.PtrToStructure<ServiceConfiguration>(buffer);
            var binary = Marshal.PtrToStringUni(config.BinaryPathName);
            var account = Marshal.PtrToStringUni(config.ServiceStartName);
            var expected = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                "WireVanta", "Service", "WireVanta.Service.exe");
            return config.ServiceType == OwnProcess &&
                (string.Equals(binary, expected, StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(binary, $"\"{expected}\"", StringComparison.OrdinalIgnoreCase)) &&
                string.Equals(account, @"NT AUTHORITY\LocalService", StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ServiceConfiguration
    {
        public uint ServiceType;
        public uint StartType;
        public uint ErrorControl;
        public IntPtr BinaryPathName;
        public IntPtr LoadOrderGroup;
        public uint TagId;
        public IntPtr Dependencies;
        public IntPtr ServiceStartName;
        public IntPtr DisplayName;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Status
    {
        public uint ServiceType;
        public uint CurrentState;
        public uint AcceptedControls;
        public uint ExitCode;
        public uint ServiceExitCode;
        public uint CheckPoint;
        public uint WaitHint;
    }

    private sealed class ScmHandle() : SafeHandleZeroOrMinusOneIsInvalid(true)
    {
        protected override bool ReleaseHandle() => CloseServiceHandle(handle);
    }

    [DllImport("advapi32.dll", EntryPoint = "OpenSCManagerW", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern ScmHandle OpenSCManager(string? machine, string? database, uint access);
    [DllImport("advapi32.dll", EntryPoint = "OpenServiceW", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern ScmHandle OpenService(ScmHandle manager, string serviceName, uint access);
    [DllImport("advapi32.dll", EntryPoint = "QueryServiceConfigW", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool QueryServiceConfig(ScmHandle service, IntPtr buffer, int size, out int required);
    [DllImport("advapi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CloseServiceHandle(IntPtr handle);
    [DllImport("advapi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool QueryServiceStatus(ScmHandle service, out Status status);
    [DllImport("advapi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ControlService(ScmHandle service, uint control, out Status status);
    [DllImport("advapi32.dll", EntryPoint = "StartServiceW", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool StartService(ScmHandle service, int argc, IntPtr argv);
}
