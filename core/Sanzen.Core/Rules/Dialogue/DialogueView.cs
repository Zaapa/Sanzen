using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Rules.Dialogue;

/// <summary>
/// Ciò che la finestra del dialogo mostra (SNZ-308): chi parla, il nodo, la chiave della battuta e le scelte che per chi parla adesso
/// si vedono, nell'ordine dei dati.
/// </summary>
public sealed record DialogueView(DialogueId Npc, string Node, string LineKey, IReadOnlyList<DialogueOption> Choices);
