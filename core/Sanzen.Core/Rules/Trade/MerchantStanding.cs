namespace Sanzen.Core.Rules.Trade;

/// <summary>
/// Come sta il gruppo con un mercante (SNZ-31), per la schermata del negozio: la reputazione, la soglia raggiunta (0 nessuna, 1 la prima di
/// <c>ranks</c>) e la reputazione della soglia dopo, <c>null</c> se sono passate tutte.
/// </summary>
public sealed record MerchantStanding(int Points, int Rank, int? NextAt);
