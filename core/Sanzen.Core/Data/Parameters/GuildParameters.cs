namespace Sanzen.Core.Data.Parameters;

/// <summary>
/// La bacheca della gilda (<c>guild</c> in <c>parametri.json</c>, SNZ-364, docs/BACHECA_QUEST.md §1 e §5). La bacheca è personale (la persona,
/// 18/12/2026, D1): ogni giocatore ha i suoi annunci, scelti fra quelli di <c>quest.json</c>, e i numeri qui sono per giocatore.
/// </summary>
/// <param name="BoardNotices">Gli annunci normali (<c>notice</c>) della bacheca di ogni giocatore; almeno 1.</param>
/// <param name="BoardBounties">Le taglie della settimana (<c>bounty</c>) di ogni giocatore; da 0.</param>
/// <param name="BoardContracts">I contratti della settimana (<c>contract</c>) di ogni giocatore; da 0.</param>
/// <param name="ActivePerPlayer">Quante quest prese e non consegnate può avere un giocatore insieme; almeno 1.</param>
/// <param name="CoinsPerDifficultyLevel">Quanto cresce il premio in monete per ogni livello di difficoltà del dungeon oltre il primo (0.25: +25%);
/// da 0.</param>
/// <param name="DeliverPriceShare">Una quest di raccolta paga almeno questa volta il prezzo di vendita degli oggetti che chiede (si controllerà
/// quando gli oggetti avranno un prezzo, ND-14); da 1.</param>
/// <param name="CoinItem">L'oggetto di <c>oggetti.json</c> in cui il bancone paga le monete del premio (SNZ-367): un ID che i dati hanno.</param>
public sealed record GuildParameters(
    int BoardNotices,
    int BoardBounties,
    int BoardContracts,
    int ActivePerPlayer,
    double CoinsPerDifficultyLevel,
    double DeliverPriceShare,
    string CoinItem);
