namespace Sanzen.Core.Data.Parameters;

/// <summary>
/// La vicinanza ai fatti del personaggio (<c>progression</c> in <c>parametri.json</c>, T-014, RF-12). Dalla SNZ-348 (ND-05, D-90) il personaggio
/// non ha più esperienza né livello: qui non restano soglie né aumenti per livello, solo il raggio con cui la run conta i nemici uccisi vicino a
/// chi gioca (SNZ-347, <c>DungeonRuns</c>).
/// </summary>
/// <param name="ShareRadius">
/// La distanza, in metri, entro la quale un personaggio nello stesso luogo del nemico ucciso lo conta nella sua run; maggiore di 0.
/// </param>
public sealed record ProgressionParameters(double ShareRadius);
