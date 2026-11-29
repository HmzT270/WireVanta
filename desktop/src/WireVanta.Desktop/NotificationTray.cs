using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using WireVanta.Contracts.V1;
using WireVanta.IPC.Client;

namespace WireVanta.Desktop;

internal sealed class NotificationTray : IDisposable
{
    private readonly HashSet<string> shown = new(StringComparer.Ordinal);
    private NotifyIcon? icon;

    public async Task<OperationsResult> ShowAsync(LocalHealthClient client, NoticeRequest request, CancellationToken cancellationToken)
    {
        if (shown.Contains(request.Id)) return Result("ignored");
        var cutoff = DateTimeOffset.UtcNow.AddMinutes(-2).ToUnixTimeMilliseconds();
        var inbox = await client.OperationCommands.NotificationsAsync(new OperationsRequest(), deadline: DateTime.UtcNow.AddSeconds(5),
            cancellationToken: cancellationToken);
        var message = inbox.Events.FirstOrDefault(row => row.Id == request.Id && !row.Read && row.ObservedUtcMs >= cutoff);
        if (message is null || shown.Contains(request.Id) || cancellationToken.IsCancellationRequested) return Result("ignored");
        if (shown.Count >= 256) shown.Clear();
        shown.Add(request.Id);
        icon ??= new NotifyIcon { Icon = SystemIcons.Information, Text = "WireVanta", Visible = true };
        var text = (CultureInfo.CurrentUICulture.TwoLetterISOLanguageName, message.Kind) switch
        {
            ("de", "quota") => "Ein Kontingentschwellenwert wurde erreicht.",
            ("de", "outage") => "Das lokale Gateway antwortet nicht.",
            ("de", "anomaly") => "Der Adapterverbrauch ist über dem üblichen Wert.",
            ("de", _) => "Ein Firewall-Ereignis wurde erfasst.",
            ("tr", "quota") => "Bir kota eşiğine ulaşıldı.",
            ("tr", "outage") => "Yerel ağ geçidi yanıt vermiyor.",
            ("tr", "anomaly") => "Bağdaştırıcı kullanımı olağan düzeyin üzerinde.",
            ("tr", _) => "Bir güvenlik duvarı olayı kaydedildi.",
            (_, "quota") => "An adapter quota threshold was reached.",
            (_, "outage") => "The local gateway stopped responding.",
            (_, "anomaly") => "Adapter traffic is above its usual level.",
            _ => "A firewall event was recorded."
        };
        icon.ShowBalloonTip(3000, "WireVanta", text, ToolTipIcon.Info);
        return Result("shown");
    }

    private static OperationsResult Result(string outcome) => new() { Outcome = outcome };
    public void Dispose() => icon?.Dispose();
}
