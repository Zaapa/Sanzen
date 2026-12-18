using System.Text.Json;
using Sanzen.Core.Common;

namespace Sanzen.Core.Update;

/// <summary>
/// Il controllo del manifesto di una versione (ARCHITETTURA §12.4, M-1…M-4, K-5, G-7), sempre in
/// quest'ordine: (1) i tetti del manifesto e del file della firma; (2) la firma sui byte grezzi, con la
/// sola chiave che il gioco porta dentro; (3) solo ora il JSON; (4) le versioni, nella forma, strettamente
/// più alta di quella del gioco e uguale a quella del server; (5) i percorsi; (6) i tetti dei file. Il
/// primo controllo che non torna ferma tutto: solo un manifesto che li passa tutti fa scaricare lo zip.
/// </summary>
public static class ManifestVerifier
{
    /// <summary>Il solo formato di manifesto che questo gioco legge.</summary>
    public const int Format = 1;

    private const int Sha256HexLength = 64;

    /// <param name="manifest">I byte di <c>aggiornamento.json</c>, così come sono arrivati.</param>
    /// <param name="signatureFile">I byte di <c>aggiornamento.firma</c>.</param>
    /// <param name="releaseKey">La chiave pubblica del gioco (<see cref="ReleasePublicKey"/>), e nessun'altra (K-5).</param>
    /// <param name="current">La versione di questo gioco.</param>
    /// <param name="serverGameVersion">La versione che il server ha detto nel rifiuto, ancora da controllare (G-7).</param>
    /// <param name="limits">I tetti di <c>parametri.json</c>.</param>
    public static Result<UpdateManifest> Verify(
        ReadOnlySpan<byte> manifest,
        ReadOnlySpan<byte> signatureFile,
        System.Security.Cryptography.ECDsa releaseKey,
        GameVersionNumber current,
        string? serverGameVersion,
        UpdateLimits limits)
    {
        // (1) I tetti.
        if (manifest.Length == 0 || manifest.Length > limits.MaxManifestBytes)
        {
            return Refused(UpdateErrorCodes.ManifestTooLarge, $"{manifest.Length} byte, al più {limits.MaxManifestBytes}");
        }

        if (!ReleaseSignature.TryReadFile(signatureFile, out var der))
        {
            return Refused(UpdateErrorCodes.SignatureInvalid, "il file della firma non è una riga di base64");
        }

        // (2) La firma sui byte grezzi.
        if (!ReleaseSignature.Verify(releaseKey, manifest, der))
        {
            return Refused(UpdateErrorCodes.SignatureInvalid, "la firma non torna col manifesto");
        }

        // (3) Il JSON.
        var read = Read(manifest);
        if (read is null)
        {
            return Refused(UpdateErrorCodes.ManifestInvalid, "il manifesto non è nella forma di ARCHITETTURA §12.4");
        }

        // (4) Le versioni: mai all'indietro, e quella del server (M-2, G-7).
        if (!GameVersionNumber.TryParse(read.GameVersion, out var offered))
        {
            return Refused(UpdateErrorCodes.VersionInvalid, "gameVersion");
        }

        if (!GameVersionNumber.TryParse(serverGameVersion, out var server))
        {
            return Refused(UpdateErrorCodes.VersionInvalid, "serverGameVersion");
        }

        if (offered <= current)
        {
            return Refused(UpdateErrorCodes.VersionNotNewer, $"{offered} non è dopo {current}");
        }

        if (offered != server)
        {
            return Refused(UpdateErrorCodes.VersionNotServer, $"{offered} non è {server}");
        }

        // (5) I percorsi (M-3): lo zip è un nome solo.
        var problems = UpdatePaths.Check([.. read.Files.Select(file => file.Path)]).ToList();
        if (read.Zip.Name.Contains('/', StringComparison.Ordinal))
        {
            problems.Add($"{read.Zip.Name}: lo zip è un nome, non un percorso");
        }
        else if (UpdatePaths.Problem(read.Zip.Name) is { } zipProblem)
        {
            problems.Add($"{read.Zip.Name}: {zipProblem}");
        }

        if (problems.Count > 0)
        {
            return Result<UpdateManifest>.Failure(problems.Select(problem => new Error(UpdateErrorCodes.PathInvalid, problem)).Take(1));
        }

        // (6) I tetti dei file (M-4).
        if (read.Files.Count == 0 || read.Files.Count > limits.MaxFiles)
        {
            return Refused(UpdateErrorCodes.LimitsExceeded, $"{read.Files.Count} file, da 1 a {limits.MaxFiles}");
        }

        if (read.Files.FirstOrDefault(file => file.Bytes > limits.MaxFileBytes) is { } big)
        {
            return Refused(UpdateErrorCodes.LimitsExceeded, $"{big.Path}: {big.Bytes} byte, al più {limits.MaxFileBytes}");
        }

        // In Int128: con tetti grandi la somma in long potrebbe traboccare.
        var total = read.Files.Aggregate(Int128.Zero, (sum, file) => sum + file.Bytes);
        if (total > limits.MaxTotalBytes)
        {
            return Refused(UpdateErrorCodes.LimitsExceeded, $"{total} byte in tutto, al più {limits.MaxTotalBytes}");
        }

        if (read.Zip.Bytes <= 0 || read.Zip.Bytes > limits.MaxTotalBytes)
        {
            return Refused(UpdateErrorCodes.LimitsExceeded, $"lo zip di {read.Zip.Bytes} byte, da 1 a {limits.MaxTotalBytes}");
        }

        return Result<UpdateManifest>.Success(read);
    }

    private static Result<UpdateManifest> Refused(string code, string detail) => Result<UpdateManifest>.Failure([new Error(code, detail)]);

    /// <summary>Se <paramref name="text"/> è un'impronta SHA-256 in esadecimale minuscolo di 64 caratteri.</summary>
    public static bool IsSha256(string text) =>
        text.Length == Sha256HexLength && text.All(c => c is (>= '0' and <= '9') or (>= 'a' and <= 'f'));

    // JSON UTF-8 senza BOM, nella forma severa (JsonDefaults.Strict), coi valori nella loro forma.
    private static UpdateManifest? Read(ReadOnlySpan<byte> manifest)
    {
        if (manifest.StartsWith("﻿"u8))
        {
            return null;
        }

        UpdateManifest? read;
        try
        {
            read = JsonSerializer.Deserialize<UpdateManifest>(manifest, JsonDefaults.Strict);
        }
        catch (JsonException)
        {
            return null;
        }

        return read is not null
            && read.Format == Format
            && IsSha256(read.ContentHash)
            && IsSha256(read.Zip.Sha256)
            && read.Zip.Bytes >= 0
            && read.Files.All(file => file.Bytes >= 0 && IsSha256(file.Sha256))
                ? read
                : null;
    }
}
