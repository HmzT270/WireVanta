using Xunit;

namespace WireVanta.SharedKernel.Tests;

public sealed class ByteCountTests
{
    [Theory]
    [InlineData(0L)]
    [InlineData(1L)]
    [InlineData(long.MaxValue)]
    public void StoresNonNegativeInt64(long value)
    {
        Assert.Equal(value, new ByteCount(value).Value);
    }

    [Fact]
    public void RejectsNegativeValues()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ByteCount(-1));
    }
}
