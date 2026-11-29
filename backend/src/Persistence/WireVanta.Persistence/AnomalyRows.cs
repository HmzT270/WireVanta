namespace WireVanta.Persistence;

internal sealed class AnomalyRow
{
    public string Id { get; set; } = "";
    public string AdapterId { get; set; } = "";
    public string AdapterName { get; set; } = "";
    public long StartUtcMs { get; set; }
    public long MeasuredBytes { get; set; }
    public double AverageBytes { get; set; }
    public double StandardDeviationBytes { get; set; }
    public int BaselineMinutes { get; set; }
    public double Score { get; set; }
}

internal sealed class AnomalyFeedbackRow
{
    public string RequesterSid { get; set; } = "";
    public string Id { get; set; } = "";
    public long RecordedUtcMs { get; set; }
}
