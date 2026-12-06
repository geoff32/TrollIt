using TrollIt.Domain.ScriptCalls;
using Xunit;

namespace TrollIt.Domain.Tests;

public sealed class TrollScriptCallLimitsTests
{
    [Fact]
    public void Create_WithBoundaryValues_Succeeds()
    {
        var limits = new TrollScriptCallLimits(24, 10, 4);

        Assert.Equal(24, limits.DynamicLimit);
    }

    [Theory]
    [InlineData(-1, 0, 0)]
    [InlineData(25, 0, 0)]
    [InlineData(0, 11, 0)]
    [InlineData(0, 0, 5)]
    public void Create_OutOfRange_Throws(int dynamic, int stat, int counter)
    {
        Assert.Throws<TrollScriptCallLimitOutOfRangeException>(() =>
            new TrollScriptCallLimits(dynamic, stat, counter));
    }
}
