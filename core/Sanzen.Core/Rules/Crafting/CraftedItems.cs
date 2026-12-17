using Sanzen.Core.Data.Ids;
using Sanzen.Core.Rules.Inventory;

namespace Sanzen.Core.Rules.Crafting;

/// <summary>
/// Che cosa ha fatto una lavorazione (SNZ-27, SNZ-216): le pile tolte, posto per posto e nell'ordine in cui si sono tolte, e il prodotto,
/// entrato tutto nel contenitore di arrivo (il deposito della struttura). Chi decide per un membro (l'ospite) ripete nel registro del
/// membro le stesse mosse, nello stesso ordine.
/// </summary>
/// <param name="Recipe">La ricetta lavorata.</param>
/// <param name="Taken">Le pile tolte dal contenitore dei materiali, coi loro posti.</param>
/// <param name="Delivered">Il prodotto, tutto nel contenitore di arrivo.</param>
public sealed record CraftedItems(RecipeId Recipe, IReadOnlyList<TakenPile> Taken, ItemPile Delivered)
{
    /// <summary>Le pile tolte dalla riserva (SNZ-254: la grande cassa del gruppo), coi loro posti; vuota se lo zaino bastava.</summary>
    public IReadOnlyList<TakenPile> FromReserve { get; init; } = [];
}
