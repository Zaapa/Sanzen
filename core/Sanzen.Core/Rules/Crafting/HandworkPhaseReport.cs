namespace Sanzen.Core.Rules.Crafting;

/// <summary>
/// Com'è andata una fase del lavoro a mano, come la dice chi gioca (SNZ-275, MINIGIOCO_FABBRO §6): i gesti giudicati sul suo PC, perché un
/// colpo a ±0,08 s non regge il ritardo della rete, e i secondi che la fase misura. Il punteggio, il grado e l'esperienza li calcola chi
/// decide, da qui (<see cref="HandworkRules.ScoreOf(Data.Definitions.Handwork.HandworkPhaseDef, HandworkPhaseReport)"/>).
/// <list type="bullet">
/// <item>fusione: un gesto, la colata; i secondi sono quelli del termometro nella fascia;</item>
/// <item>martellatura: un gesto per colpo, quanti sono i colpi della fase; i secondi non contano (0);</item>
/// <item>tempra: un gesto, l'immersione; i secondi sono quelli tenuti giù;</item>
/// <item>sequenza: un gesto per segno, quanti sono i segni della fase; i secondi non contano (0).</item>
/// </list>
/// </summary>
/// <param name="Hits">I gesti, in ordine.</param>
/// <param name="Seconds">I secondi della fase, se ne ha (fusione e tempra); se no 0.</param>
public sealed record HandworkPhaseReport(IReadOnlyList<HandworkHit> Hits, double Seconds);
