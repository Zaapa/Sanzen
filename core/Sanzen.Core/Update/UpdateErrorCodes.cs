namespace Sanzen.Core.Update;

/// <summary>
/// I codici degli esiti di <see cref="ManifestVerifier"/> (ARCHITETTURA §9.2, §12.4): la UI li traduce con
/// la chiave <c>error.&lt;codice&gt;</c>.
/// </summary>
public static class UpdateErrorCodes
{
    /// <summary>Il manifesto è vuoto o supera <see cref="UpdateLimits.MaxManifestBytes"/> (M-1).</summary>
    public const string ManifestTooLarge = "update.manifest_too_large";

    /// <summary>Il file della firma non ha la forma di §12.3, o la firma non torna coi byte del manifesto (K-1, M-1).</summary>
    public const string SignatureInvalid = "update.signature_invalid";

    /// <summary>Il manifesto firmato non è nella forma di §12.4.</summary>
    public const string ManifestInvalid = "update.manifest_invalid";

    /// <summary>Una versione (del manifesto o del server) non è nella forma di §12.2 (M-2, G-7).</summary>
    public const string VersionInvalid = "update.version_invalid";

    /// <summary>La versione del manifesto non è più alta di quella del gioco: mai all'indietro (M-2).</summary>
    public const string VersionNotNewer = "update.version_not_newer";

    /// <summary>La versione del manifesto non è quella del server (M-2).</summary>
    public const string VersionNotServer = "update.version_not_server";

    /// <summary>Un percorso del manifesto è vietato (M-3).</summary>
    public const string PathInvalid = "update.path_invalid";

    /// <summary>Il numero dei file o i loro byte superano i tetti (M-4).</summary>
    public const string LimitsExceeded = "update.limits_exceeded";
}
