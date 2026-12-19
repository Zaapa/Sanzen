namespace Sanzen.Core.Data.Parameters;

/// <summary>La stanza di riposo di ogni piano (<c>dungeon.rest</c> in <c>parametri.json</c>, SNZ-171, DG-13).</summary>
/// <param name="HealthSharePerSecond">
/// Quanta vita torna ogni secondo a chi sta nella stanza, in parte della vita massima (0.05 = il 5% al secondo); maggiore di 0, al più 1.
/// </param>
/// <param name="CooldownRate">
/// Quante volte più in fretta scorrono i tempi di ricarica delle abilità nella stanza (1 = come fuori, 3 = il triplo); almeno 1.
/// </param>
/// <param name="ConfirmSeconds">
/// Per quanti secondi, dopo il primo uso del punto d'estrazione, il secondo uso conferma l'estrazione; maggiore di 0.
/// </param>
public sealed record DungeonRestParameters(double HealthSharePerSecond, double CooldownRate, double ConfirmSeconds);
