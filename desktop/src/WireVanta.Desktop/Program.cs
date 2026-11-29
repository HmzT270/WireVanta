using System.IO;
using System.Security.Principal;
using System.Windows;
using WireVanta.Contracts;
using WireVanta.IPC.Client;

namespace WireVanta.Desktop;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        if (args is ["--privileged-firewall", var operationId])
        {
            return FirewallElevation.Execute(operationId);
        }

        string? dataRoot = null;
        string? smokeReport = null;
        if (args is ["--data-dir", _] or ["--data-dir", _, "--smoke" or "--smoke-telemetry", _])
        {
            dataRoot = Path.GetFullPath(args[1]);
            if (args.Length == 4)
            {
                smokeReport = Path.GetFullPath(args[3]);
            }
        }
        else if (args.Length != 0)
        {
            return 2;
        }

        using var user = WindowsIdentity.GetCurrent();
        var pipe = dataRoot is null ? PipeAddress.Production : PipeAddress.ForDevelopment(dataRoot);
        using var instance = new Mutex(initiallyOwned: true, $@"Local\{pipe}.{user.User?.Value}", out var entered);
        if (!entered)
        {
            return 0;
        }

        using var client = new LocalHealthClient(pipe);
        var app = new Application();
        return app.Run(new DesktopWindow(client, dataRoot, smokeReport, args is [_, _, "--smoke-telemetry", _]));
    }
}
