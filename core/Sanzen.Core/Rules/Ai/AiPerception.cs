namespace Sanzen.Core.Rules.Ai;

/// <summary>
/// Ciò che arriva ai sensi di un nemico in un passo (SNZ-21): lo raccoglie il gioco (<c>gioco/src/Gameplay/Enemies</c>), con la fisica, e
/// lo decide il cervello. Chi vede e chi sente lo dicono le regole del cervello, non il gioco.
/// </summary>
/// <param name="Players">I giocatori vivi nello stesso luogo.</param>
/// <param name="Noises">I rumori di questo passo.</param>
/// <param name="DeltaSeconds">Quanto è durato il passo.</param>
public sealed record AiPerception(IReadOnlyList<SensedPlayer> Players, IReadOnlyList<HeardNoise> Noises, double DeltaSeconds)
{
    /// <summary>Un vicino si è messo in allerta e lo avvisa: il punto che ha in mente; <c>null</c> se nessuno.</summary>
    public System.Numerics.Vector3? Alarm { get; init; }

    /// <summary>Chi l'ha appena colpito, se è un giocatore fra <see cref="Players"/>; <c>null</c> se nessuno.</summary>
    public Guid? HurtBy { get; init; }

    /// <summary>Gli altri nemici vivi che pensano nello stesso luogo (SNZ-223), per non ammassarsi e per contare lo svantaggio.</summary>
    public IReadOnlyList<SensedAlly> Allies { get; init; } = [];
}
