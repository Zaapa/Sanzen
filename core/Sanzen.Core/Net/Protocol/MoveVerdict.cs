namespace Sanzen.Core.Net.Protocol;

/// <summary>Che cosa fa l'ospite di uno stato del personaggio mandato da un client (T-010, ARCHITETTURA §6.1).</summary>
public enum MoveVerdict
{
    /// <summary>Plausibile: diventa l'ultima posizione buona e la vedono tutti.</summary>
    Accepted,

    /// <summary>Vecchio, fuori ordine o di prima di una correzione: si scarta in silenzio.</summary>
    Stale,

    /// <summary>Non plausibile: si scarta e il client torna all'ultima posizione buona.</summary>
    Rejected,
}
