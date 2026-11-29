namespace WireVanta.SharedKernel;

public readonly record struct ByteCount
{
    public ByteCount(long value)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(value);
        Value = value;
    }

    public long Value { get; }
}
