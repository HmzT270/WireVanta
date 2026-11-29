namespace WireVanta.Persistence;

internal sealed class FirewallAuditRow
{
    public string OperationId { get; set; } = "";
    public string RequesterSid { get; set; } = "";
    public string ApproverSid { get; set; } = "";
    public uint SessionId { get; set; }
    public Guid Target { get; set; }
    public bool RequestedEnabled { get; set; }
    public bool OriginalEnabled { get; set; }
    public bool OriginalExists { get; set; }
    public long CreatedUtcMs { get; set; }
    public string Outcome { get; set; } = "";
}
