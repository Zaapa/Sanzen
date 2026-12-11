namespace Sanzen.Core.Rules.Inventory;

/// <summary>
/// Un mucchio di oggetti senza limite di posti, come quelli lasciati a terra (T-015): ha sempre un posto
/// vuoto in coda, così ci entra tutto. Le posizioni nel mondo e la replica ai compagni non sono qui: le
/// porta il mondo, coi <c>groundItems</c> del salvataggio (ARCHITETTURA §8.2).
/// </summary>
public sealed class LooseItems : IItemContainer
{
    private readonly List<ItemPile?> _piles = [];

    /// <summary>I posti: le pile (con <c>null</c> dove una è stata presa) e un posto vuoto in coda.</summary>
    public IReadOnlyList<ItemPile?> Slots => [.. _piles, null];

    /// <summary>Le pile che ci sono, nell'ordine in cui sono arrivate.</summary>
    public IReadOnlyList<ItemPile> Piles => [.. _piles.OfType<ItemPile>()];

    public void Set(int slot, ItemPile? pile)
    {
        if (slot == _piles.Count)
        {
            _piles.Add(pile);
        }
        else
        {
            _piles[slot] = pile;
        }
    }
}
