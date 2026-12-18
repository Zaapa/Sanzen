namespace Sanzen.Core.Update;

/// <summary>
/// I tetti di un aggiornamento (ARCHITETTURA §12.4, M-1, M-4): i numeri vengono dal gruppo
/// <c>aggiornamenti</c> di <c>parametri.json</c>, che chi chiama porta qui.
/// </summary>
/// <param name="MaxManifestBytes">I byte al più di <c>aggiornamento.json</c>.</param>
/// <param name="MaxFiles">Il numero al più dei file del manifesto.</param>
/// <param name="MaxFileBytes">I byte al più di un file.</param>
/// <param name="MaxTotalBytes">I byte al più di tutti i file insieme, e dello zip.</param>
/// <param name="FreeSpaceFactor">Quante volte il totale deve stare nello spazio libero.</param>
public sealed record UpdateLimits(long MaxManifestBytes, int MaxFiles, long MaxFileBytes, long MaxTotalBytes, int FreeSpaceFactor)
{
    /// <summary>Se <paramref name="freeBytes"/> liberi bastano per scaricare <paramref name="totalBytes"/> (M-4).</summary>
    public bool HasRoomFor(long freeBytes, long totalBytes) =>
        freeBytes >= 0 && totalBytes >= 0 && (Int128)freeBytes >= (Int128)totalBytes * FreeSpaceFactor;
}
