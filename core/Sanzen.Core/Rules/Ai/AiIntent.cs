using System.Numerics;

namespace Sanzen.Core.Rules.Ai;

/// <summary>Che cosa vuole fare un nemico in questo passo (SNZ-21): lo esegue il gioco.</summary>
/// <param name="Memory">Ciò che ricorderà al passo dopo.</param>
/// <param name="Pace">Con che passo va verso <paramref name="Destination"/>.</param>
/// <param name="Destination">Dove va; <c>null</c> resta dov'è.</param>
/// <param name="LookAt">Verso dove si gira; <c>null</c> guarda dove va.</param>
/// <param name="Attack">Chi attacca adesso, se l'attacco è pronto; <c>null</c> nessuno.</param>
/// <param name="RaisesAlarm">Se avvisa i vicini, entro <c>senses.alertRadius</c>: si è appena messo in allerta.</param>
public sealed record AiIntent(AiMemory Memory, AiPace Pace, Vector3? Destination, Vector3? LookAt, Guid? Attack, bool RaisesAlarm);
