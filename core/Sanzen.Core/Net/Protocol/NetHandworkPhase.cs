namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Una fase del lavoro a mano in viaggio (SNZ-275): i gesti giudicati sul PC di chi gioca, come numeri dell'esito di un gesto (0 fuori,
/// 1 buono, 2 perfetto, quelli di <c>Rules/Crafting/HandworkHit</c>), e i secondi della fase (<c>HandworkPhaseReport</c>). I punteggi li
/// calcola l'ospite, e un numero che non è un esito le regole lo giudicano non possibile.
/// </summary>
/// <param name="Hits">I gesti, in ordine.</param>
/// <param name="Seconds">I secondi della fase, se ne ha; se no 0.</param>
public sealed record NetHandworkPhase(IReadOnlyList<int> Hits, double Seconds)
{
    /// <summary>I gesti di una fase, al più: più di quelli di ogni fase possibile non si leggono.</summary>
    public const int MostHits = 32;

    internal bool IsReadable => Hits is { Count: <= MostHits };
}
