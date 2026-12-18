namespace Sanzen.Core.Rules.Crafting;

/// <summary>
/// I materiali tolti alla colata di un lavoro a mano (SNZ-275): le pile tolte dal contenitore dei materiali (lo zaino) e quelle tolte dalla
/// riserva (la grande cassa del gruppo, SNZ-254), coi loro posti e nell'ordine in cui si sono tolte, come in <see cref="CraftedItems"/>.
/// </summary>
/// <param name="Taken">Le pile tolte dal contenitore dei materiali.</param>
/// <param name="FromReserve">Le pile tolte dalla riserva; vuota se il contenitore bastava.</param>
public sealed record TakenMaterials(IReadOnlyList<TakenPile> Taken, IReadOnlyList<TakenPile> FromReserve);
