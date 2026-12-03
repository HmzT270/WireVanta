using System.IO;
using System.Diagnostics;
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
        DesktopAcceptanceEvidence? evidence = null;
        var autoStart = args is ["--start-minimized"] && FirewallElevation.IsInstalledImage();
        if (args is ["--data-dir", _] or ["--data-dir", _, "--smoke" or "--smoke-telemetry" or "--smoke-shell" or "--smoke-firewall", _])
        {
            dataRoot = Path.GetFullPath(args[1]);
            if (args.Length == 4)
            {
                smokeReport = Path.GetFullPath(args[3]);
            }
        }
        else if (args is ["--phase13-shell-report", var shellEvidence, var fixture] &&
            (int.TryParse(fixture, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var fixturePid) || fixture == "dashboard") &&
            FirewallElevation.IsInstalledImage())
        {
            var shellReport = Path.GetFullPath(shellEvidence);
            evidence = new DesktopAcceptanceEvidence(shellReport, fixturePid, fixture == "dashboard");
            dataRoot = Path.Combine(Path.GetDirectoryName(shellReport)!, "DesktopProfile");
        }
        else if (args.Length != 0 && !autoStart)
        {
            return 2;
        }

        using var user = WindowsIdentity.GetCurrent();
        var pipe = dataRoot is null || evidence is not null ? PipeAddress.Production : PipeAddress.ForDevelopment(dataRoot);
        var name = $@"Local\{pipe}.{user.User?.Value}";
        using var activate = new EventWaitHandle(false, EventResetMode.AutoReset, name + ".activate");
        using var instance = new Mutex(initiallyOwned: true, name, out var entered);
        if (!entered)
        {
            evidence?.Record("DesktopActivation", "existing-instance=True");
            activate.Set();
            return 0;
        }

        using var current = Process.GetCurrentProcess();
        evidence?.Record("DesktopStart", FormattableString.Invariant($"pid={current.Id}; session={current.SessionId}"));
        using var client = new LocalHealthClient(pipe);
        var app = new Application();
        var window = new DesktopWindow(client, dataRoot, smokeReport,
            args.Length == 4 ? args[2] : "", autoStart, evidence);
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
