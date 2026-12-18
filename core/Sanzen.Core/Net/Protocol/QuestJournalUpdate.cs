namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Dall'ospite al client (SNZ-367): il diario delle quest del suo personaggio, com'è sull'ospite, quando lo chiede (<see cref="QuestActs.Look"/>) e
/// a ogni cambio: una presa, una consegna, il conto che sale (anche per ciò che ha fatto un compagno nello stesso piano, docs/BACHECA_QUEST.md §1, D3).
/// La bacheca è personale (D1): il diario va solo al client del personaggio <paramref name="CharacterId"/>, mai agli altri.
/// </summary>
/// <param name="CharacterId">Di chi è il diario.</param>
/// <param name="Week">La settimana degli annunci.</param>
/// <param name="Board">Gli annunci della sua bacheca, gli ID di <c>quest.json</c>.</param>
/// <param name="Active">Le quest prese e non consegnate, col conto, nell'ordine in cui si sono prese.</param>
/// <param name="Done">Le quest consegnate nella settimana.</param>
public sealed record QuestJournalUpdate(Guid CharacterId, long Week, IReadOnlyList<string> Board, IReadOnlyList<NetActiveQuest> Active, IReadOnlyList<string> Done)
{
    /// <summary>Il numero di tipo stabile del messaggio.</summary>
    public const byte TypeId = 43;

    public byte[] ToBytes() => NetMessage.Write(TypeId, this);

    /// <summary>Il diario letto dai byte, o <c>null</c> se non si legge o gli manca una lista.</summary>
    public static QuestJournalUpdate? FromBytes(byte[]? data) =>
        NetMessage.Read<QuestJournalUpdate>(TypeId, data) is { Board: not null, Active: not null, Done: not null } update ? update : null;
}

/// <summary>Una quest presa come viaggia (SNZ-367): l'ID dell'annuncio e il suo conto.</summary>
public sealed record NetActiveQuest(string Quest, int Count);
