using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Rules.Inventory;

/// <summary>
/// Una pila di oggetti in un posto di un contenitore (T-015): l'identità dell'istanza (serve ai conflitti di
/// raccolta, ARCHITETTURA §8.2), l'ID dell'oggetto e la quantità, sempre maggiore di 0. È lo stato delle
/// regole; nel salvataggio la stessa pila è un <c>ItemStack</c>.
/// </summary>
public sealed record ItemPile(Guid ItemInstanceId, ItemId ItemId, int Quantity)
{
    private readonly int _quantity = Positive(Quantity);

    /// <summary>La quantità, maggiore di 0: una pila vuota non esiste, il posto è vuoto.</summary>
    public int Quantity
    {
        get => _quantity;
        init => _quantity = Positive(value);
    }

    private static int Positive(int quantity)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(quantity, 1);
        return quantity;
    }
}
