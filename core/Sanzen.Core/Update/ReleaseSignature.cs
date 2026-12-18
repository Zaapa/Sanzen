using System.Security.Cryptography;

namespace Sanzen.Core.Update;

/// <summary>
/// La firma della persona su <c>aggiornamento.json</c> (ARCHITETTURA §12.3, K-1): ECDSA P-256 con SHA-256
/// sui byte esatti del manifesto, in DER (RFC 3279, <c>SEQUENCE { r, s }</c>), mai nell'IEEE P1363 che il
/// .NET usa di default. Il file <c>aggiornamento.firma</c> è il DER in base64 standard, una riga sola
/// seguita al più da un <c>\n</c>.
/// </summary>
public static class ReleaseSignature
{
    /// <summary>I byte al più del file della firma (M-1).</summary>
    public const int MaxFileBytes = 256;

    private const DSASignatureFormat Format = DSASignatureFormat.Rfc3279DerSequence;

    /// <summary>
    /// Legge il file della firma se è esattamente nella forma di §12.3 e dentro <see cref="MaxFileBytes"/>:
    /// solo l'alfabeto <c>A-Z a-z 0-9 + /</c> col <c>=</c> di riempimento, poi al più un <c>\n</c>.
    /// </summary>
    public static bool TryReadFile(ReadOnlySpan<byte> file, out byte[] der)
    {
        der = [];
        if (file.Length > MaxFileBytes)
        {
            return false;
        }

        var text = file.Length > 0 && file[^1] == (byte)'\n' ? file[..^1] : file;
        if (text.Length == 0 || text.Length % 4 != 0)
        {
            return false;
        }

        var padding = text.EndsWith("=="u8) ? 2 : text.EndsWith("="u8) ? 1 : 0;
        foreach (var b in text[..^padding])
        {
            if (!IsBase64Letter(b))
            {
                return false;
            }
        }

        // Il .NET ignorerebbe gli spazi: qui non ce ne sono più, e i bit di riempimento li controlla lui.
        var decoded = new byte[text.Length / 4 * 3];
        if (System.Buffers.Text.Base64.DecodeFromUtf8(text, decoded, out _, out var written) != System.Buffers.OperationStatus.Done)
        {
            return false;
        }

        der = decoded[..written];
        return true;
    }

    /// <summary>Se <paramref name="der"/> è la firma DER di <paramref name="data"/> con <paramref name="releaseKey"/>.</summary>
    public static bool Verify(ECDsa releaseKey, ReadOnlySpan<byte> data, ReadOnlySpan<byte> der)
    {
        try
        {
            return releaseKey.VerifyData(data, der, HashAlgorithmName.SHA256, Format);
        }
        catch (CryptographicException)
        {
            return false;
        }
    }

    private static bool IsBase64Letter(byte b) =>
        b is (>= (byte)'A' and <= (byte)'Z') or (>= (byte)'a' and <= (byte)'z') or (>= (byte)'0' and <= (byte)'9') or (byte)'+' or (byte)'/';
}
