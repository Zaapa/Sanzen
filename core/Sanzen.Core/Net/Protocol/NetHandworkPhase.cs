namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Una fase del lavoro a mano in viaggio (SNZ-275): i gesti giudicati sul PC di chi gioca, come numeri dell'esito di un gesto (0 fuori,
/// 1 buono, 2 perfetto, quelli di <c>Rules/Crafting/HandworkHit</c>), e i secondi della fase (<c>HandworkPhaseReport</c>). I punteggi li
/// calcola l'ospite, e un numero che non è un esito le regole lo giudicano non possibile. Del calderone dell'alchimista (SNZ-283,
/// <c>protocolVersion</c> 44) viaggiano anche i secondi con la mescolata nella sua fascia.
/// </summary>
/// <param name="Hits">I gesti, in ordine.</param>
/// <param name="Seconds">I secondi della fase, se ne ha; se no 0.</param>
/// <param name="StirSeconds">Del calderone, i secondi con la mescolata nella sua fascia; se no 0.</param>
public sealed record NetHandworkPhase(IReadOnlyList<int> Hits, double Seconds, double StirSeconds = 0)
{
    /// <summary>I gesti di una fase, al più: più di quelli di ogni fase possibile non si leggono.</summary>
    public const int MostHits = 32;

    internal bool IsReadable => Hits is { Count: <= MostHits };
}
