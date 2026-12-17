using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Events;
using Sanzen.Core.Rules.Inventory;

namespace Sanzen.Core.Rules.Trade;

/// <summary>
/// La compravendita coi mercanti (SNZ-31, T-031, D-08, RF-42), su un <see cref="IItemContainer"/> (l'inventario di chi compra o vende): le
/// monete sono pile dell'oggetto <c>currency</c> del mercante, come ogni altro oggetto, e si perdono alla morte con il resto. Il mercante
/// vende la sua merce (<c>stock</c>, e quella delle soglie raggiunte) al prezzo dell'oggetto (<c>price</c> in <c>oggetti.json</c>) e compra
/// ciò che dice <c>buys</c>, pagandone la sua parte (<c>payPercent</c>, di più con le soglie). Nessun ramo sul mercante né sull'oggetto (E-1).
/// <para>Una compravendita è tutta in un colpo: se non si può, niente cambia. Se no toglie ciò che si paga (le monete, posto per posto in
/// ordine di lettura) o ciò che si vende, poi mette nel contenitore ciò che si riceve, come una raccolta; se non entra tutto, si torna com'era
/// (<see cref="InventoryErrorCodes.InventoryFull"/>). Una vendita riuscita pubblica <see cref="ItemsSold"/>, e la reputazione vi reagisce.</para>
/// </summary>
/// <param name="merchants">Il registro dei mercanti.</param>
/// <param name="items">Il registro degli oggetti, coi prezzi.</param>
/// <param name="rules">Le regole dei posti e delle pile.</param>
/// <param name="newInstanceId">Le identità delle pile che nascono (Core non le inventa da sé).</param>
/// <param name="publish">Dove si pubblica <see cref="ItemsSold"/>.</param>
public sealed class TradeRules(
    Registry<MerchantId, MerchantDef> merchants,
    Registry<ItemId, ItemDef> items,
    ItemRules rules,
    Func<Guid> newInstanceId,
    Action<IDomainEvent> publish)
{
    private readonly Registry<MerchantId, MerchantDef> _merchants = merchants ?? throw new ArgumentNullException(nameof(merchants));
    private readonly Registry<ItemId, ItemDef> _items = items ?? throw new ArgumentNullException(nameof(items));
    private readonly ItemRules _rules = rules ?? throw new ArgumentNullException(nameof(rules));
    private readonly Func<Guid> _newInstanceId = newInstanceId ?? throw new ArgumentNullException(nameof(newInstanceId));
    private readonly Action<IDomainEvent> _publish = publish ?? throw new ArgumentNullException(nameof(publish));

    /// <summary>Il mercante <paramref name="merchant"/>, se c'è.</summary>
    public MerchantDef? MerchantOf(MerchantId merchant) => _merchants.TryGet(merchant, out var found) ? found : null;

    /// <summary>Come sta il gruppo con <paramref name="merchant"/>: la reputazione, la soglia raggiunta e quella dopo.</summary>
    public MerchantStanding Standing(MerchantId merchant, MerchantReputation reputation)
    {
        ArgumentNullException.ThrowIfNull(reputation);
        var points = reputation.Of(merchant);
        if (MerchantOf(merchant) is not { } known)
        {
            return new MerchantStanding(points, 0, null);
        }

        var rank = MerchantReputation.RankOf(known, points);
        return new MerchantStanding(points, rank, rank < known.Ranks.Count ? known.Ranks[rank].Reputation : null);
    }

    /// <summary>Che cosa vende <paramref name="merchant"/> con la reputazione di adesso: la sua merce, poi quella delle soglie raggiunte.</summary>
    public IReadOnlyList<ItemId> Stock(MerchantId merchant, MerchantReputation reputation)
    {
        ArgumentNullException.ThrowIfNull(reputation);
        if (MerchantOf(merchant) is not { } known)
        {
            return [];
        }

        var rank = MerchantReputation.RankOf(known, reputation.Of(merchant));
        return [.. known.Stock, .. known.Ranks.Take(rank).SelectMany(reached => reached.Stock)];
    }

    /// <summary>Quante monete costa un oggetto <paramref name="item"/> a chi lo compra: il suo prezzo.</summary>
    public int BuyPrice(ItemId item) => _items.TryGet(item, out var known) ? known.Price : 0;

    /// <summary>Vero se <paramref name="merchant"/> compra <paramref name="item"/>; le sue monete mai.</summary>
    public bool Buys(MerchantId merchant, ItemId item) =>
        MerchantOf(merchant) is { } known && item != known.Currency && _items.TryGet(item, out var definition) && known.Buys.Includes(definition);

    /// <summary>
    /// Quante monete paga <paramref name="merchant"/> per un oggetto <paramref name="item"/>, con la reputazione di adesso: la sua parte del
    /// prezzo, arrotondata in giù ma almeno 1; 0 se non lo compra.
    /// </summary>
    public int SellPrice(MerchantId merchant, ItemId item, MerchantReputation reputation)
    {
        ArgumentNullException.ThrowIfNull(reputation);
        if (!Buys(merchant, item))
        {
            return 0;
        }

        var known = _merchants.Get(merchant);
        var percent = known.PayPercent + known.Ranks.Take(MerchantReputation.RankOf(known, reputation.Of(merchant))).Sum(rank => rank.PayPercent);
        return Math.Max(1, (int)((long)_items.Get(item).Price * percent / 100));
    }

    /// <summary>La lista di vendita: le pile di <paramref name="from"/> che <paramref name="merchant"/> compra, in ordine di lettura, col prezzo.</summary>
    public IReadOnlyList<SellOffer> SellList(MerchantId merchant, IItemContainer from, MerchantReputation reputation)
    {
        ArgumentNullException.ThrowIfNull(from);
        ArgumentNullException.ThrowIfNull(reputation);
        var offers = new List<SellOffer>();
        for (var slot = 0; slot < from.Slots.Count; slot++)
        {
            if (from.Slots[slot] is { } pile && Buys(merchant, pile.ItemId))
            {
                offers.Add(new SellOffer(slot, pile, SellPrice(merchant, pile.ItemId, reputation)));
            }
        }

        return offers;
    }

    /// <summary>Quante monete di <paramref name="merchant"/> ci sono in <paramref name="container"/>, in tutte le pile.</summary>
    public int Coins(MerchantId merchant, IItemContainer container)
    {
        ArgumentNullException.ThrowIfNull(container);
        return MerchantOf(merchant)?.Currency is { } currency ? (int)Math.Min(int.MaxValue, Count(container, currency)) : 0;
    }

    /// <summary>
    /// Compra da <paramref name="merchant"/> <paramref name="quantity"/> oggetti <paramref name="item"/>, pagando con le monete di
    /// <paramref name="to"/>, dove entra ciò che si compra. Un no: il mercante non c'è (<see cref="TradeErrorCodes.UnknownMerchant"/>), non lo
    /// vende con questa reputazione (<see cref="TradeErrorCodes.NotInStock"/>), la quantità non è da 1
    /// (<see cref="InventoryErrorCodes.InvalidQuantity"/>), le monete non bastano (<see cref="TradeErrorCodes.NotEnoughCoins"/>, «Monete
    /// insufficienti») o non entra tutto (<see cref="InventoryErrorCodes.InventoryFull"/>).
    /// </summary>
    public Result<TradeDone> Buy(MerchantId merchant, ItemId item, int quantity, IItemContainer to, MerchantReputation reputation)
    {
        ArgumentNullException.ThrowIfNull(to);
        ArgumentNullException.ThrowIfNull(reputation);
        if (MerchantOf(merchant) is not { Currency: { } currency })
        {
            return Failure(TradeErrorCodes.UnknownMerchant, merchant.Value);
        }

        if (!Stock(merchant, reputation).Contains(item))
        {
            return Failure(TradeErrorCodes.NotInStock, $"{merchant.Value}: {item.Value}");
        }

        if (quantity < 1)
        {
            return Failure(InventoryErrorCodes.InvalidQuantity, $"quantità {quantity}");
        }

        var cost = (long)BuyPrice(item) * quantity;
        var coins = Count(to, currency);
        if (cost > coins)
        {
            return Failure(TradeErrorCodes.NotEnoughCoins, $"{cost} > {coins}");
        }

        var before = to.Slots.ToArray();
        var taken = Take(to, currency, (int)cost);
        return Receive(merchant, to, before, taken, item, quantity);
    }

    /// <summary>
    /// Vende a <paramref name="merchant"/> <paramref name="quantity"/> oggetti della pila del posto <paramref name="slot"/> di
    /// <paramref name="from"/>, vista come oggetti <paramref name="seen"/>; le monete entrano in <paramref name="from"/>. Il prezzo è quello di
    /// <see cref="SellPrice"/> con la reputazione di prima della vendita. Un no: il mercante non c'è, nel posto non c'è più
    /// <paramref name="seen"/> o non tanti (<see cref="TradeErrorCodes.Changed"/>), la quantità non è da 1, il mercante non lo compra
    /// (<see cref="TradeErrorCodes.NotBought"/>) o le monete non entrano. Riuscita, pubblica <see cref="ItemsSold"/> con
    /// <paramref name="sellerId"/>.
    /// </summary>
    public Result<TradeDone> Sell(MerchantId merchant, IItemContainer from, int slot, ItemId seen, int quantity, MerchantReputation reputation, Guid? sellerId = null)
    {
        ArgumentNullException.ThrowIfNull(from);
        ArgumentNullException.ThrowIfNull(reputation);
        if (MerchantOf(merchant) is not { Currency: { } currency })
        {
            return Failure(TradeErrorCodes.UnknownMerchant, merchant.Value);
        }

        if (quantity < 1)
        {
            return Failure(InventoryErrorCodes.InvalidQuantity, $"quantità {quantity}");
        }

        if (slot < 0 || slot >= from.Slots.Count || from.Slots[slot] is not { } pile || pile.ItemId != seen || pile.Quantity < quantity)
        {
            return Failure(TradeErrorCodes.Changed, $"posto {slot}: {seen.Value} ×{quantity}");
        }

        if (!Buys(merchant, seen))
        {
            return Failure(TradeErrorCodes.NotBought, $"{merchant.Value}: {seen.Value}");
        }

        var earned = (long)SellPrice(merchant, seen, reputation) * quantity;
        if (earned > int.MaxValue)
        {
            return Failure(InventoryErrorCodes.InvalidQuantity, $"{earned} monete");
        }

        var before = from.Slots.ToArray();
        var removed = _rules.Remove(from, slot, quantity);
        if (!removed.IsSuccess)
        {
            return Result<TradeDone>.Failure(removed.Errors);
        }

        var done = Receive(merchant, from, before, [new TradedPile(slot, removed.Value)], currency, (int)earned);
        if (done.IsSuccess)
        {
            _publish(new ItemsSold(merchant, seen, quantity, (int)earned) { SellerId = sellerId });
        }

        return done;
    }

    // Ciò che si riceve entra come una raccolta, dal banco del mercante, tutto o niente: se non entra tutto, il contenitore torna com'era.
    private Result<TradeDone> Receive(MerchantId merchant, IItemContainer to, ItemPile?[] before, IReadOnlyList<TradedPile> taken, ItemId item, int quantity)
    {
        var received = new ItemPile(_newInstanceId(), item, quantity);
        var counter = new LooseItems();
        counter.Set(0, received);
        var moved = _rules.Move(counter, 0, quantity, to);
        if (!moved.IsSuccess || moved.Value < quantity)
        {
            Restore(to, before);
            return Failure(InventoryErrorCodes.InventoryFull, $"{item.Value} ×{quantity}");
        }

        return Result<TradeDone>.Success(new TradeDone(merchant, taken, received));
    }

    // Toglie «quantity» oggetti «item» da «container», posto per posto in ordine di lettura: le pile tolte, coi posti.
    private List<TradedPile> Take(IItemContainer container, ItemId item, int quantity)
    {
        var taken = new List<TradedPile>();
        var missing = quantity;
        for (var slot = 0; slot < container.Slots.Count && missing > 0; slot++)
        {
            if (container.Slots[slot] is not { } pile || pile.ItemId != item)
            {
                continue;
            }

            var removed = _rules.Remove(container, slot, Math.Min(missing, pile.Quantity));
            if (!removed.IsSuccess)
            {
                throw new InvalidOperationException($"Le monete del posto {slot} non si tolgono: {removed.Errors[0]}");
            }

            taken.Add(new TradedPile(slot, removed.Value));
            missing -= removed.Value.Quantity;
        }

        return taken;
    }

    private static long Count(IItemContainer container, ItemId item)
    {
        long count = 0;
        foreach (var pile in container.Slots)
        {
            if (pile?.ItemId == item)
            {
                count += pile.Quantity;
            }
        }

        return count;
    }

    private static void Restore(IItemContainer container, ItemPile?[] before)
    {
        for (var slot = 0; slot < container.Slots.Count; slot++)
        {
            if (container.Slots[slot] is not null)
            {
                container.Set(slot, null);
            }
        }

        for (var slot = 0; slot < before.Length; slot++)
        {
            if (before[slot] is { } pile)
            {
                container.Set(slot, pile);
            }
        }
    }

    private static Result<TradeDone> Failure(string code, string detail) => Result<TradeDone>.Failure([new Error(code, detail)]);
}
