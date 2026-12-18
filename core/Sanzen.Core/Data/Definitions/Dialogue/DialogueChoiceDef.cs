namespace Sanzen.Core.Data.Definitions.Dialogue;

/// <summary>
/// Una scelta di chi parla con l'NPC (SNZ-308): si vede se valgono tutte le condizioni <see cref="When"/>; scelta, fanno ciò che
/// dicono gli effetti <see cref="Effects"/> e il dialogo va al nodo <see cref="Next"/>, o finisce. Il testo si ricava:
/// <c>dialogue.&lt;npc&gt;.&lt;nodo&gt;.&lt;scelta&gt;</c>.
/// </summary>
/// <param name="Id">L'ID della scelta, unico nel suo nodo, nel formato degli ID.</param>
/// <param name="Next">Il nodo che segue; senza, la scelta chiude il dialogo.</param>
/// <param name="When">Le condizioni perché si veda, tutte insieme; senza, si vede sempre.</param>
/// <param name="Effects">Ciò che fa, nell'ordine; senza, niente.</param>
public sealed record DialogueChoiceDef(
    string Id,
    string? Next = null,
    IReadOnlyList<DialogueConditionDef>? When = null,
    IReadOnlyList<DialogueEffectDef>? Effects = null)
{
    /// <summary>Le condizioni, vuote se non ce ne sono.</summary>
    public IReadOnlyList<DialogueConditionDef> Conditions => When ?? [];

    /// <summary>Gli effetti, vuoti se non ce ne sono.</summary>
    public IReadOnlyList<DialogueEffectDef> Outcomes => Effects ?? [];
}
