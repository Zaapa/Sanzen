using Sanzen.Core.Update;

namespace Sanzen.Core.Tests.Update;

// ARCHITETTURA §12.4 (M-4): lo spazio libero richiesto è almeno freeSpaceFactor volte il totale.
public class UpdateLimitsTests
{
    private static readonly UpdateLimits Limits = new(1_048_576, 4096, 1_073_741_824, 2_147_483_648, 2);

    [Theory]
    [InlineData(2000, 1000, true)]
    [InlineData(1999, 1000, false)]
    [InlineData(0, 0, true)]
    [InlineData(4_294_967_296, 2_147_483_648, true)]
    [InlineData(4_294_967_295, 2_147_483_648, false)]
    [InlineData(long.MaxValue, long.MaxValue, false)]
    public void HasRoomFor_WantsTwiceTheTotal(long free, long total, bool expected)
    {
        Assert.Equal(expected, Limits.HasRoomFor(free, total));
    }

    [Fact]
    public void HasRoomFor_ANegativeFreeSpace_IsNoRoom()
    {
        Assert.False(Limits.HasRoomFor(-1, 0));
    }
}
