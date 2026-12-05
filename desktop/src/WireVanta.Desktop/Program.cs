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
        if (args is ["--privileged-readers", var readersId])
        {
            return ReadersElevation.Execute(readersId);
        }

        string? dataRoot = null;
        var autoStart = args is ["--start-minimized"] && FirewallElevation.IsInstalledImage();
#if WIREVANTA_ACCEPTANCE
        string? smokeReport = null;
        DesktopAcceptanceEvidence? evidence = null;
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
        var acceptanceArguments = dataRoot is not null;
#else
        const bool acceptanceArguments = false;
#endif
        if (args.Length != 0 && !autoStart && !acceptanceArguments)
        {
            return 2;
        }

        using var user = WindowsIdentity.GetCurrent();
        var pipe = dataRoot is null ? PipeAddress.Production : PipeAddress.ForDevelopment(dataRoot);
#if WIREVANTA_ACCEPTANCE
        if (evidence is not null) pipe = PipeAddress.Production;
#endif
        var name = $@"Local\{pipe}.{user.User?.Value}";
        using var activate = new EventWaitHandle(false, EventResetMode.AutoReset, name + ".activate");
        using var instance = new Mutex(initiallyOwned: true, name, out var entered);
        if (!entered)
        {
#if WIREVANTA_ACCEPTANCE
            evidence?.Record("DesktopActivation", "existing-instance=True");
#endif
            activate.Set();
            return 0;
        }

#if WIREVANTA_ACCEPTANCE
        using var current = Process.GetCurrentProcess();
        evidence?.Record("DesktopStart", FormattableString.Invariant($"pid={current.Id}; session={current.SessionId}"));
#endif
        using var client = new LocalHealthClient(pipe);
        var app = new Application();
        var window = new DesktopWindow(client, dataRoot, autoStart
#if WIREVANTA_ACCEPTANCE
            , smokeReport, args.Length == 4 ? args[2] : "", evidence
#endif
        );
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
