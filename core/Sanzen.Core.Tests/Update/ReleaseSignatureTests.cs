using System.Security.Cryptography;
using System.Text;
using Sanzen.Core.Tests.Support;
using Sanzen.Core.Update;

namespace Sanzen.Core.Tests.Update;

// ARCHITETTURA §12.3 (K-1): ECDSA P-256 / SHA-256, firma DER in base64 su una riga, sui byte esatti.
public class ReleaseSignatureTests
{
    private static readonly byte[] Data = Encoding.UTF8.GetBytes("{ \"formato\": 1 }\n");

    [Fact]
    public void ADerSignatureOfTheTestKey_IsVerified()
    {
        using var key = new TestReleaseKey();

        Assert.True(ReleaseSignature.TryReadFile(key.SignatureFile(Data), out var der));
        Assert.True(ReleaseSignature.Verify(key.Key, Data, der));
    }

    [Fact]
    public void TheSameSignatureInP1363_IsRefused()
    {
        using var key = new TestReleaseKey();
        var der = key.SignDer(Data);
        var p1363 = DerToP1363(der);
        Assert.True(key.Key.VerifyData(Data, p1363, HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation));

        var file = Encoding.ASCII.GetBytes(Convert.ToBase64String(p1363) + "\n");

        Assert.True(ReleaseSignature.TryReadFile(file, out var read));
        Assert.False(ReleaseSignature.Verify(key.Key, Data, read));
    }

    [Fact]
    public void ASignatureOfOtherBytes_IsRefused()
    {
        using var key = new TestReleaseKey();
        var der = key.SignDer(Data);
        var crlf = Encoding.UTF8.GetBytes("{ \"formato\": 1 }\r\n");

        Assert.False(ReleaseSignature.Verify(key.Key, crlf, der));
    }

    [Fact]
    public void ASignatureOfAnotherKey_IsRefused()
    {
        using var key = new TestReleaseKey();
        using var other = new TestReleaseKey();

        Assert.False(ReleaseSignature.Verify(key.Key, Data, other.SignDer(Data)));
    }

    [Fact]
    public void BytesThatAreNotDer_AreRefusedWithoutThrowing()
    {
        using var key = new TestReleaseKey();

        Assert.False(ReleaseSignature.Verify(key.Key, Data, [0x30, 0x02, 0x01]));
        Assert.False(ReleaseSignature.Verify(key.Key, Data, []));
    }

    [Fact]
    public void TheFileWithoutTheFinalNewline_IsRead()
    {
        using var key = new TestReleaseKey();
        var der = key.SignDer(Data);

        Assert.True(ReleaseSignature.TryReadFile(Encoding.ASCII.GetBytes(Convert.ToBase64String(der)), out var read));
        Assert.Equal(der, read);
    }

    [Theory]
    [InlineData("")]
    [InlineData("\n")]
    [InlineData("MEUCIQ==\r\n")]
    [InlineData("MEUCIQ==\n\n")]
    [InlineData("MEUC\nIQ==\n")]
    [InlineData(" MEUCIQ==\n")]
    [InlineData("MEUCIQ== \n")]
    [InlineData("MEUCIQ\n")]
    [InlineData("MEUC-_==\n")]
    [InlineData("MEUC IQ==\n")]
    [InlineData("MEUCIQ=a\n")]
    [InlineData("éEUCIQ==\n")]
    public void AFileNotInTheForm_IsRefused(string text)
    {
        Assert.False(ReleaseSignature.TryReadFile(Encoding.UTF8.GetBytes(text), out _));
    }

    [Fact]
    public void AFileWithABom_IsRefused()
    {
        using var key = new TestReleaseKey();
        byte[] file = [0xEF, 0xBB, 0xBF, .. key.SignatureFile(Data)];

        Assert.False(ReleaseSignature.TryReadFile(file, out _));
    }

    [Fact]
    public void AFileOverTheLimit_IsRefused()
    {
        var text = new string('A', ReleaseSignature.MaxFileBytes) + "\n";
        Assert.Equal(0, ReleaseSignature.MaxFileBytes % 4);

        Assert.True(ReleaseSignature.TryReadFile(Encoding.ASCII.GetBytes(text[..^1]), out _));
        Assert.False(ReleaseSignature.TryReadFile(Encoding.ASCII.GetBytes(new string('A', ReleaseSignature.MaxFileBytes + 4)), out _));
    }

    // La SEQUENCE { r, s } di RFC 3279 riportata nei 64 byte di IEEE P1363: la stessa firma, l'altro formato.
    private static byte[] DerToP1363(byte[] der)
    {
        var reader = new System.Formats.Asn1.AsnReader(der, System.Formats.Asn1.AsnEncodingRules.DER);
        var sequence = reader.ReadSequence();
        var r = sequence.ReadIntegerBytes().ToArray().SkipWhile(b => b == 0).ToArray();
        var s = sequence.ReadIntegerBytes().ToArray().SkipWhile(b => b == 0).ToArray();
        var result = new byte[64];
        r.CopyTo(result, 32 - r.Length);
        s.CopyTo(result, 64 - s.Length);
        return result;
    }
}
