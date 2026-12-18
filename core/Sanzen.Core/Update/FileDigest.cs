using System.Security.Cryptography;

namespace Sanzen.Core.Update;

/// <summary>
/// Il ricontrollo di un file con la sua voce del manifesto (ARCHITETTURA §12.4, M-4, M-5, Z-1): i byte
/// devono essere esattamente quelli dichiarati e l'impronta SHA-256 ricalcolata deve coincidere. La
/// lettura si ferma un byte dopo la dimensione dichiarata.
/// </summary>
public static class FileDigest
{
    private const int BufferBytes = 81920;

    /// <summary>Se <paramref name="content"/> ha <paramref name="declaredBytes"/> byte con impronta <paramref name="sha256"/>.</summary>
    public static bool Matches(Stream content, long declaredBytes, string sha256)
    {
        if (declaredBytes < 0 || !ManifestVerifier.IsSha256(sha256))
        {
            return false;
        }

        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var buffer = new byte[BufferBytes];
        long total = 0;
        while (total <= declaredBytes)
        {
            var wanted = (int)Math.Min(buffer.Length, declaredBytes - total + 1);
            var read = content.Read(buffer, 0, wanted);
            if (read == 0)
            {
                break;
            }

            total += read;
            hash.AppendData(buffer, 0, read);
        }

        return total == declaredBytes && Convert.ToHexStringLower(hash.GetHashAndReset()) == sha256;
    }
}
