namespace Sanzen.Core.Data.Definitions.Dialogue;

/// <summary>
/// Una battuta dell'NPC (SNZ-308) con le scelte che offre. Il testo si ricava: <c>dialogue.&lt;npc&gt;.&lt;nodo&gt;</c>.
/// </summary>
/// <param name="Id">L'ID del nodo, unico nel suo dialogo, nel formato degli ID.</param>
/// <param name="Choices">Le scelte, nell'ordine a schermo: almeno una senza condizioni, perché dal nodo si esca sempre.</param>
public sealed record DialogueNodeDef(string Id, IReadOnlyList<DialogueChoiceDef> Choices)
{
    /// <summary>
    /// SNZ-368: se c'è, il nodo elenca anche gli incarichi della gilda pronti di chi parla, una scelta per incarico, e chi ne consegna uno va al
    /// nodo con questo ID (la segretaria che ringrazia). Gli incarichi non sono nei dati del dialogo: li dice il diario.
    /// </summary>
    public string? TurnInNext { get; init; }
}
