using Sanzen.Core.Data.Ids;
using Sanzen.Core.Rules.Inventory;

namespace Sanzen.Core.Rules.Crafting;

/// <summary>
/// Che cosa ha fatto una lavorazione (SNZ-27): le pile tolte, posto per posto e nell'ordine in cui si sono tolte, la parte del
/// prodotto entrata nel contenitore e quella che non c'è entrata, da mettere a terra accanto a chi lavora. Chi decide per un
/// membro (l'ospite) ripete nel registro del membro le stesse mosse, nello stesso ordine.
/// </summary>
/// <param name="Recipe">La ricetta lavorata.</param>
/// <param name="Taken">Le pile tolte dal contenitore dei materiali, coi loro posti.</param>
/// <param name="Delivered">Il prodotto entrato nel contenitore di arrivo; <c>null</c> se non c'è entrato niente.</param>
/// <param name="Left">Il prodotto che non c'è entrato; <c>null</c> se è entrato tutto.</param>
public sealed record CraftedItems(RecipeId Recipe, IReadOnlyList<TakenPile> Taken, ItemPile? Delivered, ItemPile? Left);
