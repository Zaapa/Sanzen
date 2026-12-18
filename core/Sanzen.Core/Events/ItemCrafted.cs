using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Events;

/// <summary>
/// Una ricetta è stata lavorata (ARCHITETTURA §11.3, SNZ-27): quale, in quale struttura, e che cosa ne è uscito, anche la parte
/// che non è entrata nel contenitore ed è finita a terra. Lo pubblica <c>Rules/Crafting</c> solo a lavorazione riuscita.
/// </summary>
/// <param name="Recipe">La ricetta, da <c>ricette.json</c>.</param>
/// <param name="Structure">La struttura della ricetta.</param>
/// <param name="Product">L'oggetto prodotto.</param>
/// <param name="Quantity">Quanti, tutti: consegnati più lasciati a terra.</param>
public sealed record ItemCrafted(RecipeId Recipe, StructureId Structure, ItemId Product, int Quantity) : IDomainEvent
{
    /// <summary>Il personaggio che l'ha lavorata, se chi la chiama lo dice.</summary>
    public Guid? CrafterId { get; init; }

    /// <summary>
    /// L'esperienza del job per chi l'ha lavorata, se non è quella del lavoro col clic (SNZ-275: il lavoro a mano dà quella del suo grado,
    /// <c>crafting.gradeExperience</c>); <c>null</c> per il clic, <c>crafting.quickCraftExperience</c>.
    /// </summary>
    public int? Experience { get; init; }
}
