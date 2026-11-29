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
        if (args is ["--privileged-scm", var lifecycleId])
        {
            return ScmCommandRelay.Execute(lifecycleId);
        }

        string? dataRoot = null;
        string? smokeReport = null;
        var autoStart = args is ["--start-minimized"] && FirewallElevation.IsInstalledImage();
        if (args is ["--data-dir", _] or ["--data-dir", _, "--smoke" or "--smoke-telemetry" or "--smoke-shell", _])
        {
            dataRoot = Path.GetFullPath(args[1]);
            if (args.Length == 4)
            {
                smokeReport = Path.GetFullPath(args[3]);
            }
        }
        else if (args.Length != 0 && !autoStart)
        {
            return 2;
        }

        using var user = WindowsIdentity.GetCurrent();
        var pipe = dataRoot is null ? PipeAddress.Production : PipeAddress.ForDevelopment(dataRoot);
        var name = $@"Local\{pipe}.{user.User?.Value}";
        using var activate = new EventWaitHandle(false, EventResetMode.AutoReset, name + ".activate");
        using var instance = new Mutex(initiallyOwned: true, name, out var entered);
        if (!entered)
        {
            activate.Set();
            return 0;
        }

        using var client = new LocalHealthClient(pipe);
        var app = new Application();
        var window = new DesktopWindow(client, dataRoot, smokeReport,
            args.Length == 4 ? args[2] : "", autoStart);
        app.SessionEnding += (_, _) => window.AllowExit();
        var wait = ThreadPool.RegisterWaitForSingleObject(activate, (_, _) =>
        {
            _ = window.Dispatcher.BeginInvoke(window.ShowFromTray);
        }, null, Timeout.Infinite, executeOnlyOnce: false);
        try
        {
            return app.Run(window);
        }
        finally
        {
            wait.Unregister(null);
        }
    }
}
