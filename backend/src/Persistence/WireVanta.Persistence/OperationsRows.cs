namespace WireVanta.Persistence;

internal sealed class DiagnosticRunRow
{
    public string Id { get; set; } = "";
    public string RequesterSid { get; set; } = "";
    public long ObservedUtcMs { get; set; }
    public string Adapter { get; set; } = "";
    public string Gateway { get; set; } = "";
    public string Dns { get; set; } = "";
    public long? RoundTripMs { get; set; }
}

internal sealed class NotificationReadRow
{
    public string RequesterSid { get; set; } = "";
    public string Id { get; set; } = "";
    public long ReadUtcMs { get; set; }
}
