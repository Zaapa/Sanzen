using Sanzen.Core.Net.Relay;

namespace Sanzen.Core.Tests.Net;

/// <summary>R-3 (RELAY.md §5.1): la chiave del gruppo come si scrive nelle Opzioni, 32 cifre esadecimali.</summary>
public sealed class GroupKeyTests
{
    [Theory]
    [InlineData("00112233445566778899aabbccddeeff")]
    [InlineData("00112233445566778899AABBCCDDEEFF")]
    [InlineData(" 0011 2233-4455 6677-8899 aabb-ccdd eeff \n")]
    public void AKey_IsReadInItsNormalForm(string text)
    {
        Assert.Equal("00112233445566778899aabbccddeeff", GroupKey.Normalize(text));
        Assert.True(GroupKey.TryParse(text, out var key));
        Assert.Equal(Convert.FromHexString("00112233445566778899AABBCCDDEEFF"), key);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("00112233445566778899aabbccddeef")]
    [InlineData("00112233445566778899aabbccddeeff0")]
    [InlineData("00112233445566778899aabbccddeefg")]
    public void AnythingElse_IsNotAKey(string? text)
    {
        Assert.Null(GroupKey.Normalize(text));
        Assert.False(GroupKey.TryParse(text, out var key));
        Assert.Null(key);
    }
}
