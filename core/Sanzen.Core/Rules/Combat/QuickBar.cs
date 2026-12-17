using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Rules.Combat;

/// <summary>
/// Il rombo delle scorciatoie di un personaggio (SNZ-220): un oggetto, o niente, per ognuno dei quattro posti di
/// <see cref="QuickSlot"/>. Finché il giocatore non l'ha sistemato (<see cref="Arranged"/> falso) i posti non dicono niente:
/// <see cref="QuickSlots.Shown"/> ci mette i consumabili che ha addosso. Due rombi con gli stessi posti sono uguali.
/// </summary>
public sealed class QuickBar : IEquatable<QuickBar>
{
    /// <summary>Quanti posti ha il rombo.</summary>
    public const int Size = 4;

    private readonly ItemId?[] _items;

    private QuickBar(bool arranged, ItemId?[] items)
    {
        Arranged = arranged;
        _items = items;
    }

    /// <summary>Il rombo che il giocatore non ha ancora sistemato.</summary>
    public static QuickBar Unarranged { get; } = new(false, new ItemId?[Size]);

    /// <summary>Vero se i posti li ha scelti il giocatore.</summary>
    public bool Arranged { get; }

    /// <summary>Gli oggetti dei posti, nell'ordine di <see cref="QuickSlot"/>.</summary>
    public IReadOnlyList<ItemId?> Items => _items;

    public ItemId? this[QuickSlot slot] => _items[(int)slot];

    /// <summary>Un rombo sistemato dal giocatore, con <see cref="Size"/> posti.</summary>
    public static QuickBar Of(IReadOnlyList<ItemId?> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        if (items.Count != Size)
        {
            throw new ArgumentException($"il rombo ha {Size} posti, non {items.Count}", nameof(items));
        }

        return new QuickBar(true, [.. items]);
    }

    /// <summary>Il rombo da sistemare come lo mostrano le regole, coi consumabili che si hanno addosso.</summary>
    internal static QuickBar Showing(ItemId?[] items) => new(false, items);

    /// <summary>Lo stesso rombo, sistemato, con <paramref name="item"/> nel posto <paramref name="slot"/>.</summary>
    internal QuickBar With(QuickSlot slot, ItemId? item)
    {
        var items = (ItemId?[])_items.Clone();
        items[(int)slot] = item;
        return new QuickBar(true, items);
    }

    public bool Equals(QuickBar? other) => other is not null && Arranged == other.Arranged && _items.AsSpan().SequenceEqual(other._items);

    public override bool Equals(object? obj) => Equals(obj as QuickBar);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Arranged);
        foreach (var item in _items)
        {
            hash.Add(item);
        }

        return hash.ToHashCode();
    }

    public override string ToString() => $"{(Arranged ? "sistemato" : "da sistemare")}: {string.Join(", ", _items.Select(item => item?.Value ?? "-"))}";
}
