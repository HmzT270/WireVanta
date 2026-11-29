namespace WireVanta.Abstractions;

public sealed record MachineSettings(bool CaptureEnabled, int RetentionDays, long Revision)
{
    public const int DefaultRetentionDays = 30;
    public const int MaximumRetentionDays = 400;

    public void EnsureValid()
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(RetentionDays, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(RetentionDays, MaximumRetentionDays);
        ArgumentOutOfRangeException.ThrowIfNegative(Revision);
    }
}

public interface IMachineSettingsStore
{
    Task<MachineSettings> ReadAsync(CancellationToken cancellationToken);
    Task<bool> TryUpdateAsync(MachineSettings settings, CancellationToken cancellationToken);
}
