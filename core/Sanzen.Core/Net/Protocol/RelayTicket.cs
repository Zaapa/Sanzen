namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Ciò che serve per entrare in una partita aperta sul relay (ARCHITETTURA §6.2, RELAY.md §5.1): il
/// numero di partita e il segreto di partita che il relay ha dato all'ospite. Sta nel codice d'invito di
/// formato 2; il gettone dell'ospite no, resta all'ospite. Il testo del biglietto (<see cref="ToString"/>)
/// non porta il segreto: un biglietto scritto in un log non fa entrare nessuno.
/// </summary>
public sealed record RelayTicket(uint MatchId, ulong MatchSecret)
{
    public override string ToString() => $"partita {MatchId}";
}
