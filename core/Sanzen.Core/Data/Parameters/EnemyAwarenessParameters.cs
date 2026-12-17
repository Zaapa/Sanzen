namespace Sanzen.Core.Data.Parameters;

/// <summary>
/// L'icona sopra i nemici che stanno per notarci (<c>enemies.awareness</c> in <c>parametri.json</c>, SNZ-222): quanto si riempie mentre un nemico
/// ascolta e va a vedere, e fin dove si vede. Il conto è in <see cref="Rules.Ai.Awareness"/>.
/// </summary>
/// <param name="AlertFill">Quanto è piena alla fine dell'allerta (girato verso il rumore); fra 0 e 1, al più <paramref name="InvestigateFill"/>.</param>
/// <param name="InvestigateFill">Quanto è piena quando è finito il tempo per andare a vedere; fra <paramref name="AlertFill"/> e 1, meno di 1: piena è
/// solo quando ci ha scoperti.</param>
/// <param name="ShowDistance">Fin dove la vede chi gioca, in metri dal suo personaggio; maggiore di 0.</param>
public sealed record EnemyAwarenessParameters(double AlertFill, double InvestigateFill, double ShowDistance);
