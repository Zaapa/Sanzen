using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// Una soglia di reputazione di un mercante (SNZ-31, <c>ranks</c> di <c>mercanti.json</c>) e il suo premio: raggiunta, il mercante paga
/// <see cref="PayPercent"/> centesimi del prezzo in più e vende anche <see cref="Stock"/>. Almeno uno dei due.
/// </summary>
/// <param name="Reputation">La reputazione del gruppo con quel mercante da cui vale, da 1.</param>
public sealed record MerchantRankDef(int Reputation)
{
    /// <summary>Quanti centesimi del prezzo paga in più degli altri, da 0.</summary>
    public int PayPercent { get; init; }

    /// <summary>Che cosa vende in più, dopo la merce di prima: oggetti con un prezzo, non già in vendita.</summary>
    public IReadOnlyList<ItemId> Stock { get; init; } = [];
}
