using System.Text.Json.Serialization;

namespace Sanzen.Core.Update;

/// <summary>
/// Il manifesto di una versione del gioco, <c>aggiornamento.json</c> (ARCHITETTURA §12.4, A-47): JSON
/// UTF-8 senza BOM, letto con <c>JsonDefaults.Strict</c> e solo dopo che la firma della persona torna
/// (<see cref="ManifestVerifier"/>, M-1). Non porta nessuna chiave: quella la sceglie solo il gioco (K-5).
/// </summary>
/// <param name="Format">Il formato del manifesto: oggi solo 1.</param>
/// <param name="GameVersion">La versione del gioco nel manifesto, nella forma di <see cref="GameVersionNumber"/>.</param>
/// <param name="ProtocolVersion">Il <c>protocolVersion</c> della versione.</param>
/// <param name="ContentHash">L'impronta dei dati di gioco della versione (§11.5), 64 cifre esadecimali minuscole.</param>
/// <param name="Zip">Lo zip della release.</param>
/// <param name="Files">I file dentro lo zip, coi percorsi di <see cref="UpdatePaths"/>.</param>
public sealed record UpdateManifest(
    [property: JsonPropertyName("formato")] int Format,
    string GameVersion,
    int ProtocolVersion,
    string ContentHash,
    ManifestZip Zip,
    [property: JsonPropertyName("file")] IReadOnlyList<ManifestFile> Files)
{
    /// <summary>I byte di tutti i file insieme (M-4).</summary>
    public long TotalBytes => Files.Sum(file => file.Bytes);
}

/// <summary>Lo zip della release nel manifesto: il nome della voce, i byte e l'impronta SHA-256.</summary>
public sealed record ManifestZip(
    [property: JsonPropertyName("nome")] string Name,
    [property: JsonPropertyName("byte")] long Bytes,
    string Sha256);

/// <summary>Un file del gioco nel manifesto: il percorso relativo, i byte e l'impronta SHA-256.</summary>
public sealed record ManifestFile(
    [property: JsonPropertyName("percorso")] string Path,
    [property: JsonPropertyName("byte")] long Bytes,
    string Sha256);
