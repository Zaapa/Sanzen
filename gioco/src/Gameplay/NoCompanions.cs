namespace Sanzen.Gameplay;

/// <summary>Nessun compagno intorno: la partita locale, finché la rete non porta i compagni (T-016).</summary>
public sealed class NoCompanions : ICompanionLocator
{
    public static NoCompanions Instance { get; } = new();

    public CompanionsAround Around() => CompanionsAround.None;
}
