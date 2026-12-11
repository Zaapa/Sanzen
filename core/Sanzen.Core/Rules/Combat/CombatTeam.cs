namespace Sanzen.Core.Rules.Combat;

/// <summary>
/// La parte di chi combatte (T-018): i colpi non feriscono chi è della stessa parte, così i giocatori non
/// si feriscono fra loro (D-37). Un nemico che muore è un <c>EnemyKilled</c>, un giocatore un <c>PlayerKilled</c>.
/// </summary>
public enum CombatTeam
{
    /// <summary>I personaggi dei giocatori (e, dopo la MVP, gli NPC dalla loro parte).</summary>
    Players,

    /// <summary>I nemici.</summary>
    Enemies,
}
