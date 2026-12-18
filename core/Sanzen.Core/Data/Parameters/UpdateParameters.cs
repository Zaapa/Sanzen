namespace Sanzen.Core.Data.Parameters;

/// <summary>
/// I tetti degli aggiornamenti del gioco (<c>aggiornamenti</c> in <c>parametri.json</c>, ARCHITETTURA
/// §12.4, M-4, RNF-05). Le regole che li usano stanno in <c>Core/Update</c>, che non vede <c>Data</c>:
/// chi le chiama porta questi numeri in un <c>UpdateLimits</c>.
/// </summary>
/// <param name="MaxManifestBytes">I byte al più di <c>aggiornamento.json</c>; maggiore di 0.</param>
/// <param name="MaxFiles">Il numero al più dei file del manifesto; maggiore di 0.</param>
/// <param name="MaxFileBytes">I byte al più di un file; maggiore di 0 e non oltre <paramref name="MaxTotalBytes"/>.</param>
/// <param name="MaxTotalBytes">I byte al più di tutti i file insieme, e dello zip; maggiore di 0.</param>
/// <param name="FreeSpaceFactor">Quante volte il totale deve stare nello spazio libero prima di scaricare; maggiore di 0.</param>
public sealed record UpdateParameters(
    long MaxManifestBytes,
    int MaxFiles,
    long MaxFileBytes,
    long MaxTotalBytes,
    int FreeSpaceFactor);
