using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace WireVanta.IPC.Client;

internal static class ServiceProcessIdentity
{
    public static void Verify(SafePipeHandle pipe)
    {
        if (!GetNamedPipeServerProcessId(pipe, out var actualPid) || actualPid == 0 ||
            actualPid != RunningServicePid())
        {
            throw new IOException("The named pipe does not belong to the WireVanta Windows service.");
        }
    }

    private static uint RunningServicePid()
    {
        using var manager = OpenSCManager(null, null, 0x0001);
        if (manager.IsInvalid)
        {
            return 0;
        }

        using var service = OpenService(manager, "WireVanta", 0x0004);
        if (service.IsInvalid ||
            !QueryServiceStatusEx(service, 0, out var status, Marshal.SizeOf<ServiceStatus>(), out _))
        {
            return 0;
        }
        return status.State == 4 ? status.ProcessId : 0;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ServiceStatus
    {
        public uint ServiceType;
        public uint State;
        public uint AcceptedControls;
        public uint ExitCode;
        public uint ServiceExitCode;
        public uint Checkpoint;
        public uint WaitHint;
        public uint ProcessId;
        public uint Flags;
    }

    private sealed class ScmHandle() : SafeHandleZeroOrMinusOneIsInvalid(true)
    {
        protected override bool ReleaseHandle() => CloseServiceHandle(handle);
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetNamedPipeServerProcessId(SafePipeHandle pipe, out uint processId);

    [DllImport("advapi32.dll", EntryPoint = "OpenSCManagerW", CharSet = CharSet.Unicode, SetLastError = true, ExactSpelling = true)]
    private static extern ScmHandle OpenSCManager(string? name, string? database, uint access);

    [DllImport("advapi32.dll", EntryPoint = "OpenServiceW", CharSet = CharSet.Unicode, SetLastError = true, ExactSpelling = true)]
    private static extern ScmHandle OpenService(ScmHandle manager, string name, uint access);

    [DllImport("advapi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool QueryServiceStatusEx(ScmHandle service, int infoLevel,
        out ServiceStatus status, int bufferSize, out int bytesNeeded);

    [DllImport("advapi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CloseServiceHandle(IntPtr handle);
}
