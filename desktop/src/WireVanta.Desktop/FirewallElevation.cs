using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Windows;
using Grpc.Core;
using WireVanta.Contracts;
using WireVanta.Contracts.V1;
using WireVanta.IPC.Client;
using WireVanta.Platform.Windows;

namespace WireVanta.Desktop;

internal static class FirewallElevation
{
    public static bool IsInstalledImage()
    {
        var expected = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            "WireVanta", "Desktop", "WireVanta.Desktop.exe");
        return string.Equals(Environment.ProcessPath, expected, StringComparison.OrdinalIgnoreCase);
    }

    public static async Task<FirewallResult> RequestAsync(LocalHealthClient client, FirewallPrepare input, CancellationToken cancellationToken)
    {
        if (!IsInstalledImage())
        {
            return new FirewallResult { Outcome = "unavailable" };
        }
        if (input.ProcessId > 0 && FirewallPolicy.ReadRunningImage(input.ProcessId, out _) is { } image)
        {
            if (input.CreatedFileTime != image.Created.ToString(CultureInfo.InvariantCulture))
            {
                return new FirewallResult { Outcome = "conflict" };
            }
            input.CallerImage = image.Path;
        }
        var commands = client.FirewallCommands;
        var ticket = await commands.PrepareAsync(input, deadline: Deadline(), cancellationToken: cancellationToken);
        Task<Process?>? launch = null;
        try
        {
            if (!ConfirmRequester(ticket.DisplayName))
            {
                await commands.CancelAsync(new FirewallId { Id = ticket.Id }, deadline: Deadline(), cancellationToken: cancellationToken);
                return new FirewallResult { Outcome = "cancelled" };
            }
            await commands.AuthorizeAsync(ticket, deadline: Deadline(), cancellationToken: cancellationToken);
            launch = Task.Run(() => Process.Start(new ProcessStartInfo
            {
                FileName = Environment.ProcessPath!,
                Arguments = "--privileged-firewall " + ticket.Id,
                UseShellExecute = true,
                Verb = "runas",
                WorkingDirectory = AppContext.BaseDirectory
            }), cancellationToken);
            using var helper = await launch.WaitAsync(cancellationToken);
            if (helper is null)
            {
                return new FirewallResult { Outcome = "needs-reconciliation" };
            }
            await helper.WaitForExitAsync(cancellationToken);
            if (helper.ExitCode == Cancelled)
            {
                await commands.CancelAsync(new FirewallId { Id = ticket.Id }, deadline: Deadline(), cancellationToken: cancellationToken);
                return new FirewallResult { Outcome = "cancelled" };
            }
            var result = await commands.StatusAsync(new FirewallId { Id = ticket.Id }, deadline: Deadline(), cancellationToken: cancellationToken);
            return result.Outcome == "pending" ? new FirewallResult { Outcome = "unconfirmed" } : result;
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == 1223)
        {
            await commands.CancelAsync(new FirewallId { Id = ticket.Id }, deadline: Deadline(), cancellationToken: cancellationToken);
            return new FirewallResult { Outcome = "cancelled" };
        }
        catch (OperationCanceledException)
        {
            if (launch is { IsCompleted: false })
            {
                _ = launch.ContinueWith(task => task.Result?.Dispose(), CancellationToken.None,
                    TaskContinuationOptions.OnlyOnRanToCompletion, TaskScheduler.Default);
            }
            try
            {
                await commands.CancelAsync(new FirewallId { Id = ticket.Id }, deadline: Deadline());
            }
            catch (RpcException)
            {
                // A claimed operation is reconciled through its audit record.
            }
            throw;
        }
    }

    private const int Cancelled = 4;

    public static int Execute(string id)
    {
        if (!IsInstalledImage() || id.Length != 32 || !id.All(char.IsAsciiHexDigit))
        {
            return 2;
        }
        using var identity = WindowsIdentity.GetCurrent();
        if (!new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator))
        {
            return 2;
        }
        try
        {
            using var client = new LocalHealthClient(PipeAddress.Production);
            var commands = client.FirewallCommands;
            var operation = new FirewallId { Id = id };
            var details = commands.Describe(operation, deadline: Deadline());
            if (!TargetStillMatches(details))
            {
                return 3;
            }
            if (!Confirm(details))
            {
                return Cancelled;
            }
            var executionTicket = commands.Approve(operation, deadline: Deadline());
            var claimed = commands.Claim(executionTicket, deadline: Deadline());
            if (!details.Equals(claimed) || !Guid.TryParseExact(claimed.RuleId, "N", out var rule) ||
                !TargetStillMatches(claimed))
            {
                return 3;
            }
            var outcome = FirewallPolicy.Apply(rule, claimed.Target, claimed.OriginallyEnabled, claimed.OriginallyExists, claimed.Enable);
            var result = commands.Complete(new FirewallCompletion { Id = id, Outcome = outcome }, deadline: Deadline());
            return result.Outcome == "verified" ? 0 : 3;
        }
        catch (Exception ex) when (ex is RpcException or COMException or Win32Exception or ArgumentException
            or InvalidOperationException or UnauthorizedAccessException or IOException or Microsoft.CSharp.RuntimeBinder.RuntimeBinderException)
        {
            return 3;
        }
    }

    private static bool TargetStillMatches(FirewallParameters details) => details.ProcessId == 0
        ? details.ProcessCreatedFileTime == 0
        : FirewallPolicy.MatchesRunningImage(details.ProcessId, details.ProcessCreatedFileTime, details.Target);

    private static bool Confirm(FirewallParameters details)
    {
        var language = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        var message = language switch
        {
            "de" => details.Enable ? "Ausgehende Verbindungen für diese Anwendung blockieren?" : "WireVanta-Sperre für diese Anwendung deaktivieren?",
            "tr" => details.Enable ? "Bu uygulamanın giden bağlantıları engellensin mi?" : "Bu uygulama için WireVanta engeli kaldırılsın mı?",
            _ => details.Enable ? "Block outbound connections for this application?" : "Disable the WireVanta block for this application?"
        };
        return MessageBox.Show($"{message}\n\n{details.Target}\n\nSID: {details.RequesterSid}", "WireVanta",
            MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) == MessageBoxResult.Yes;
    }

    private static bool ConfirmRequester(string name)
    {
        var message = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName switch
        {
            "de" => "Administratorfreigabe für diese Firewall-Änderung anfordern?",
            "tr" => "Bu güvenlik duvarı değişikliği için yönetici onayı istensin mi?",
            _ => "Request administrator approval for this firewall change?"
        };
        return MessageBox.Show($"{message}\n\n{name}", "WireVanta",
            MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes;
    }

    private static DateTime Deadline() => DateTime.UtcNow.AddSeconds(5);
}
