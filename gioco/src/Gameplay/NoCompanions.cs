namespace Sanzen.Gameplay;

/// <summary>Nessun compagno intorno, finché la scena non dà chi lo dice (T-016).</summary>
public sealed class NoCompanions : ICompanionLocator
{
    public static NoCompanions Instance { get; } = new();

    public CompanionsAround Around() => CompanionsAround.None;
}
