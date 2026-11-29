namespace WireVanta.Persistence;

internal sealed class DeviceSightingRow
{
    public string Id { get; set; } = "";
    public long FirstSeenUtcMs { get; set; }
    public long LastSeenUtcMs { get; set; }
}

internal sealed class QualitySampleRow
{
    public long ObservedUtcMs { get; set; }
    public string AdapterId { get; set; } = "";
    public double? RoundTripMs { get; set; }
}

internal sealed class OutageRow
{
    public long OpenedUtcMs { get; set; }
    public string AdapterId { get; set; } = "";
    public long? ClosedUtcMs { get; set; }
    public string? CloseReason { get; set; }
}
