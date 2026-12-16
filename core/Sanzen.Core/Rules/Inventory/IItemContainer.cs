using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Rules.Inventory;

/// <summary>
/// Chi tiene oggetti in posti (ARCHITETTURA §11.3): l'inventario del personaggio, il baule condiviso, un
/// mucchio a terra, il corpo di un caduto. Le regole dei posti e delle pile (<see cref="ItemRules"/>) lavorano
/// su questa interfaccia, non su chi la implementa: aggiungere, togliere, dare e lasciare a terra sono le
/// stesse per tutti.
/// </summary>
public interface IItemContainer
{
    /// <summary>I posti, nel loro ordine: un posto vuoto è <c>null</c>.</summary>
    IReadOnlyList<ItemPile?> Slots { get; }

    /// <summary>Mette <paramref name="pile"/> nel posto <paramref name="slot"/> (o lo vuota, con <c>null</c>).</summary>
    void Set(int slot, ItemPile? pile);

    /// <summary>
    /// Vero se una pila di <paramref name="itemId"/> può stare nel posto <paramref name="slot"/>, senza contare quella del posto
    /// <paramref name="except"/> (la pila che si sposta). Di solito basta un posto vuoto; l'inventario a griglia guarda anche le celle
    /// che l'oggetto copre (SNZ-198).
    /// </summary>
    bool Fits(int slot, ItemId itemId, int? except = null) => slot >= 0 && slot < Slots.Count && (Slots[slot] is null || slot == except);
}
