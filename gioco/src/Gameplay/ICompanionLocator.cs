namespace Sanzen.Gameplay;

/// <summary>
/// Il punto dove il mondo dice chi c'è intorno al personaggio di questo PC (T-016): lo chiede la schermata
/// dell'inventario per «Dai a un compagno vicino». Nella partita locale non ci sono compagni
/// (<see cref="NoCompanions"/>); i compagni collegati e il passaggio dell'oggetto all'ospite li porterà la
/// rete (T-010), che darà qui la sua implementazione.
/// </summary>
public interface ICompanionLocator
{
    /// <summary>Il personaggio di questo PC e i compagni nel suo luogo, adesso.</summary>
    CompanionsAround Around();
}
