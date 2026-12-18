namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Dall'ospite a chi lavora a mano (SNZ-275): la risposta a una sua richiesta. I cambi dello zaino alla colata arrivano prima, come
/// <see cref="InventoryUpdate"/>, e il deposito con <see cref="StoreContents"/>.
/// </summary>
/// <param name="Step">A quale richiesta risponde.</param>
/// <param name="Refusal">Il codice del no (<c>error.&lt;codice&gt;</c>); <c>null</c> se è andata.</param>
/// <param name="Open">Se il lavoro è ancora aperto: dopo un no di numeri non possibili sì, dopo i materiali che mancano alla colata no.</param>
/// <param name="Seed">All'inizio, il seme dei segni della sequenza; se no 0.</param>
/// <param name="Grade">Il grado del prodotto, come nel salvataggio (<c>"common"</c>…); <c>null</c> se non c'è un prodotto.</param>
/// <param name="Score">Il punteggio del lavoro, da 0 a 100; <c>null</c> se non è finito tutto.</param>
/// <param name="Experience">L'esperienza del job data; 0 se nessuna.</param>
/// <param name="Taken">Alla colata, i materiali tolti; se no vuoto.</param>
/// <param name="ExtraProducts">Alla fine di un lavoro che imbottiglia, le boccette in più messe nel deposito, a sorte dal seme dell'ospite
/// (SNZ-283, MINIGIOCO_ALCHIMISTA §5.1); se no 0.</param>
public sealed record HandworkAnswer(HandworkStep Step, string? Refusal, bool Open, long Seed, string? Grade, int? Score, int Experience, IReadOnlyList<NetItemCount> Taken, int ExtraProducts = 0)
{
    /// <summary>Il numero di tipo stabile del messaggio.</summary>
    public const byte TypeId = 36;

    /// <summary>Le boccette in più, al più: quelle delle regole (<c>HandworkRules.MostExtraProducts</c>).</summary>
    public const int MostExtraProducts = 1;

    public byte[] ToBytes() => NetMessage.Write(TypeId, this);

    /// <summary>La risposta letta dai byte, o <c>null</c> se non si legge, è di un passo che non c'è, ha un materiale senza nome o senza quantità
    /// o più boccette in più del possibile.</summary>
    public static HandworkAnswer? FromBytes(byte[]? data) =>
        NetMessage.Read<HandworkAnswer>(TypeId, data) is { Taken: not null } answer
        && Enum.IsDefined(answer.Step)
        && answer.Taken.All(count => count is { ItemId.Length: > 0, Quantity: > 0 })
        && answer.ExtraProducts is >= 0 and <= MostExtraProducts
            ? answer
            : null;
}
