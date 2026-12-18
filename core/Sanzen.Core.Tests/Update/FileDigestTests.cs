using System.Security.Cryptography;
using System.Text;
using Sanzen.Core.Update;

namespace Sanzen.Core.Tests.Update;

// ARCHITETTURA §12.4 (M-4, M-5): un file si tiene solo se la sua impronta ricalcolata coincide, e la
// lettura si ferma alla dimensione dichiarata.
public class FileDigestTests
{
    private static readonly byte[] Content = Encoding.UTF8.GetBytes("Sanzen");

    private static readonly string Hash = Convert.ToHexStringLower(SHA256.HashData(Content));

    [Fact]
    public void TheSameBytes_Match()
    {
        Assert.True(FileDigest.Matches(new MemoryStream(Content), Content.Length, Hash));
    }

    [Fact]
    public void OtherBytesOfTheSameSize_DoNotMatch()
    {
        Assert.False(FileDigest.Matches(new MemoryStream(Encoding.UTF8.GetBytes("Sanzon")), Content.Length, Hash));
    }

    [Fact]
    public void ADifferentSize_DoesNotMatch()
    {
        Assert.False(FileDigest.Matches(new MemoryStream(Content[..^1]), Content.Length, Hash));
        Assert.False(FileDigest.Matches(new MemoryStream([.. Content, 0]), Content.Length, Hash));
    }

    [Fact]
    public void TheReading_StopsJustAfterTheDeclaredSize()
    {
        var stream = new MemoryStream(new byte[4 * 1024 * 1024]);

        Assert.False(FileDigest.Matches(stream, 10, Hash));
        Assert.Equal(11, stream.Position);
    }

    [Theory]
    [InlineData("")]
    [InlineData("ABCDEF")]
    public void AHashNotInTheForm_DoesNotMatch(string hash)
    {
        Assert.False(FileDigest.Matches(new MemoryStream(Content), Content.Length, hash));
        Assert.False(FileDigest.Matches(new MemoryStream(Content), Content.Length, Hash.ToUpperInvariant()));
    }

    [Fact]
    public void ANegativeSize_DoesNotMatch()
    {
        Assert.False(FileDigest.Matches(new MemoryStream(Content), -1, Hash));
    }
}
