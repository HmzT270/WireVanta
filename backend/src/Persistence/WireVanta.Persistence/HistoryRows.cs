namespace WireVanta.Persistence;

internal sealed class UsageRollupRow
{
    public string Category { get; set; } = "";
    public string Key { get; set; } = "";
    public long BucketStartUtcMs { get; set; }
    public string Label { get; set; } = "";
    public long Download { get; set; }
    public long Upload { get; set; }
    public int RecordedMinutes { get; set; }
}

internal sealed class QuotaPolicyRow
{
    public string RequesterSid { get; set; } = "";
    public string AdapterId { get; set; } = "";
    public long LimitBytes { get; set; }
    public string Schedule { get; set; } = "";
    public int BillDay { get; set; }
    public string TimeZone { get; set; } = "";
    public long CustomStartUtcMs { get; set; }
    public long CustomEndUtcMs { get; set; }
    public long Revision { get; set; }
}

internal sealed class QuotaPeriodRow
{
    public string RequesterSid { get; set; } = "";
    public long Revision { get; set; }
    public long StartUtcMs { get; set; }
    public long EndUtcMs { get; set; }
    public long LimitBytes { get; set; }
    public string TimeZone { get; set; } = "";
}

internal sealed class QuotaThresholdRow
{
    public string RequesterSid { get; set; } = "";
    public long Revision { get; set; }
    public long PeriodStartUtcMs { get; set; }
    public string AdapterId { get; set; } = "";
    public int Percent { get; set; }
    public long ObservedUtcMs { get; set; }
}
