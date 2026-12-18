using System.Security.Cryptography;
using Sanzen.Core.Common;

namespace Sanzen.Core.Update;

/// <summary>
/// La chiave pubblica che controlla le versioni del gioco (ARCHITETTURA §12.3, K-1, K-5): il PEM
/// <c>-----BEGIN PUBLIC KEY-----</c> (SubjectPublicKeyInfo) di <c>gioco/dati/chiave-rilascio.pub</c>, sulla
/// curva P-256. Niente altro nel testo: né una seconda chiave, né una chiave privata, né un'altra curva.
/// </summary>
public static class ReleasePublicKey
{
    /// <summary>Il codice del rifiuto di una chiave che non è nella forma.</summary>
    public const string InvalidKey = "update.public_key_invalid";

    private const string Label = "PUBLIC KEY";

    // L'OID di secp256r1 (P-256).
    private const string P256Oid = "1.2.840.10045.3.1.7";

    /// <summary>Legge la chiave; chi la riceve la chiude.</summary>
    public static Result<ECDsa> FromPem(string pem)
    {
        if (!PemEncoding.TryFind(pem, out var fields)
            || pem[fields.Label] != Label
            || !string.IsNullOrWhiteSpace(pem[..fields.Location.Start.GetOffset(pem.Length)])
            || !string.IsNullOrWhiteSpace(pem[fields.Location.End.GetOffset(pem.Length)..]))
        {
            return Refused("un solo PEM «PUBLIC KEY», e niente altro");
        }

        var key = ECDsa.Create();
        try
        {
            var spki = Convert.FromBase64String(pem[fields.Base64Data]);
            key.ImportSubjectPublicKeyInfo(spki, out var read);
            if (read != spki.Length || !IsP256(key.ExportParameters(includePrivateParameters: false).Curve))
            {
                key.Dispose();
                return Refused("una chiave ECDSA sulla curva P-256");
            }
        }
        catch (Exception exception) when (exception is CryptographicException or FormatException)
        {
            key.Dispose();
            return Refused("una chiave ECDSA sulla curva P-256");
        }

        return Result<ECDsa>.Success(key);
    }

    // Su Windows la curva letta può portare solo il nome (nistP256) e non il valore dell'OID.
    private static bool IsP256(ECCurve curve) =>
        curve.IsNamed
        && (curve.Oid.Value == P256Oid || curve.Oid.FriendlyName == ECCurve.NamedCurves.nistP256.Oid.FriendlyName);

    private static Result<ECDsa> Refused(string expected) => Result<ECDsa>.Failure([new Error(InvalidKey, expected)]);
}
