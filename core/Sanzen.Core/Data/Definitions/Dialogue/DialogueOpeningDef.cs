namespace Sanzen.Core.Data.Definitions.Dialogue;

/// <summary>
/// Un'apertura di un dialogo (SNZ-308): la battuta <see cref="Node"/> con cui l'NPC comincia, se valgono tutte le condizioni
/// <see cref="When"/>. Vale la prima apertura, nell'ordine del file, le cui condizioni valgono.
/// </summary>
/// <param name="Node">Il nodo da cui comincia, uno di <c>nodes</c>.</param>
/// <param name="When">Le condizioni, tutte insieme; senza, vale sempre.</param>
public sealed record DialogueOpeningDef(string Node, IReadOnlyList<DialogueConditionDef>? When = null)
{
    /// <summary>Le condizioni, vuote se non ce ne sono.</summary>
    public IReadOnlyList<DialogueConditionDef> Conditions => When ?? [];
}
