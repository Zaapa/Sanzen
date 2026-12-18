using System.Security.Cryptography;
using System.Text;
using Sanzen.Core.Tests.Support;
using Sanzen.Core.Update;

namespace Sanzen.Core.Tests.Update;

// ARCHITETTURA §12.3 (K-1, K-5): la chiave pubblica è un PEM SubjectPublicKeyInfo sulla curva P-256, e basta.
public class ReleasePublicKeyTests
{
    [Fact]
    public void ThePemOfAP256PublicKey_IsRead_AndVerifiesItsSignatures()
    {
        using var key = new TestReleaseKey();
        var data = Encoding.UTF8.GetBytes("manifesto");

        var result = ReleasePublicKey.FromPem(key.PublicPem);

        Assert.True(result.IsSuccess);
        using var read = result.Value;
        Assert.True(ReleaseSignature.Verify(read, data, key.SignDer(data)));
    }

    [Fact]
    public void ThePemWithAFinalNewline_IsRead()
    {
        using var key = new TestReleaseKey();

        Assert.True(ReleasePublicKey.FromPem(key.PublicPem + "\n").IsSuccess);
    }

    [Fact]
    public void AKeyOnAnotherCurve_IsRefused()
    {
        using var p384 = ECDsa.Create(ECCurve.NamedCurves.nistP384);

        AssertRefused(p384.ExportSubjectPublicKeyInfoPem());
    }

    [Fact]
    public void AnRsaKey_IsRefused()
    {
        using var rsa = RSA.Create(2048);

        AssertRefused(rsa.ExportSubjectPublicKeyInfoPem());
    }

    [Fact]
    public void APrivateKey_IsRefused()
    {
        using var key = new TestReleaseKey();

        AssertRefused(key.Key.ExportPkcs8PrivateKeyPem());
        AssertRefused(key.Key.ExportECPrivateKeyPem());
    }

    [Fact]
    public void TwoKeysOrSomethingAround_AreRefused()
    {
        using var key = new TestReleaseKey();
        using var other = new TestReleaseKey();

        AssertRefused(key.PublicPem + "\n" + other.PublicPem);
        AssertRefused("chiave:\n" + key.PublicPem);
        AssertRefused(key.PublicPem + "\nfine");
    }

    [Theory]
    [InlineData("")]
    [InlineData("non è una chiave")]
    [InlineData("-----BEGIN PUBLIC KEY-----\nAAAA\n-----END PUBLIC KEY-----\n")]
    public void TextThatIsNotAKey_IsRefused(string text)
    {
        AssertRefused(text);
    }

    private static void AssertRefused(string pem)
    {
        var result = ReleasePublicKey.FromPem(pem);

        Assert.False(result.IsSuccess);
        Assert.Equal(ReleasePublicKey.InvalidKey, Assert.Single(result.Errors).Code);
    }
}
