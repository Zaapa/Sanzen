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
}
