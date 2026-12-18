namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Dal client all'ospite (SNZ-367, docs/BACHECA_QUEST.md §7 Q-4): il giocatore guarda la sua bacheca e il suo diario
/// (<see cref="QuestActs.Look"/>), prende un annuncio (<see cref="QuestActs.Take"/>) o consegna una quest al bancone
/// (<see cref="QuestActs.TurnIn"/>). Decide l'ospite, con <c>Rules/Guild</c> sul diario che il personaggio ha nella sua simulazione, mai con
/// ciò che dice il client: a una presa o a una consegna risponde con <see cref="QuestAnswer"/>, anche se è un no; il diario nuovo arriva
/// con <see cref="QuestJournalUpdate"/>, solo a chi è suo.
/// </summary>
/// <param name="Act">Che cosa: uno di <see cref="QuestActs"/>.</param>
/// <param name="Quest">L'annuncio di cui si parla; vuoto per <see cref="QuestActs.Look"/>.</param>
public sealed record QuestRequest(string Act, string Quest)
{
    /// <summary>Il numero di tipo stabile del messaggio.</summary>
    public const byte TypeId = 41;

    public byte[] ToBytes() => NetMessage.Write(TypeId, this);

    /// <summary>
    /// La richiesta letta dai byte, o <c>null</c> se non si legge, se il gesto non è uno di <see cref="QuestActs"/> o se una presa o una
    /// consegna non nomina l'annuncio (l'ospite la scarta).
    /// </summary>
    public static QuestRequest? FromBytes(byte[]? data) =>
        NetMessage.Read<QuestRequest>(TypeId, data) is { Act: { } act, Quest: { } quest } request
            && (act == QuestActs.Look || ((act == QuestActs.Take || act == QuestActs.TurnIn) && quest.Length > 0))
            ? request
            : null;
}

/// <summary>I gesti della bacheca che un client chiede all'ospite (SNZ-367): stabili, viaggiano in <see cref="QuestRequest.Act"/>.</summary>
public static class QuestActs
{
    /// <summary>Guardare la bacheca e il diario: l'ospite manda il diario della settimana, aprendolo se serve.</summary>
    public const string Look = "look";

    /// <summary>Prendere un annuncio della propria bacheca.</summary>
    public const string Take = "take";

    /// <summary>Consegnare al bancone una quest presa.</summary>
    public const string TurnIn = "turn_in";
}
