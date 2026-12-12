namespace Sanzen.Gameplay;

/// <summary>
/// Il punto dove il mondo dice chi c'è intorno al personaggio di questo PC (T-016): lo chiede la schermata
/// dell'inventario per «Dai a un compagno vicino». In partita lo dice <c>MatchItems</c>
/// della rete, dalle pedine (da soli non ce n'è nessuno); senza, <see cref="NoCompanions"/>.
/// </summary>
public interface ICompanionLocator
{
    /// <summary>Il personaggio di questo PC e i compagni nel suo luogo, adesso.</summary>
    CompanionsAround Around();
}
