using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Rules.Dialogue;

/// <summary>
/// Ciò che la finestra del dialogo mostra (SNZ-308): chi parla, il nodo, la chiave della battuta e le scelte che per chi parla adesso
/// si vedono, nell'ordine dei dati.
/// </summary>
/// <para>Dalla SNZ-368, <paramref name="TurnInNext"/>: se non è <c>null</c>, il nodo elenca anche gli incarichi pronti di chi parla, uno per
/// scelta, e chi ne consegna uno va a quel nodo.</para>
public sealed record DialogueView(DialogueId Npc, string Node, string LineKey, IReadOnlyList<DialogueOption> Choices, string? TurnInNext = null);
