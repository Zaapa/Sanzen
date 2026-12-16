using Sanzen.Core.Common;

namespace Sanzen.Core.Rules.Inventory;

/// <summary>
/// Sull'ospite, i cambi dell'inventario di un membro che l'ospite ha deciso (lasciato a terra, raccolto, dato,
/// ricevuto), finché il client non dice di averli applicati (ARCHITETTURA §6.5). Serve perché l'inventario lo
/// tiene ancora il client (indossa, beve) e lo racconta coi rapporti: un rapporto partito prima che il client
/// sapesse di un cambio non lo conta, e preso così com'è farebbe tornare un oggetto ceduto, o sparire uno
/// ricevuto. Ogni rapporto dice fin dove il client ha applicato i cambi; quelli dopo, l'ospite li riapplica sul
/// rapporto (<see cref="Read"/>), nello stesso ordine e con le stesse regole del client
/// (<see cref="InventoryInbox"/>).
/// </summary>
public sealed class InventoryLedger(ItemRules rules)
{
    private readonly ItemRules _rules = rules;
    private readonly List<InventoryChange> _pending = [];
    private int _last;
    private int _applied;

    /// <summary>I cambi che il client non ha ancora detto di aver applicato, in ordine.</summary>
    public IReadOnlyList<InventoryChange> Pending => _pending;

    /// <summary>
    /// Ciò che, dall'ultimo rapporto, al client non entrerà: se il membro esce prima di dirlo, va a terra.
    /// </summary>
    public IReadOnlyList<ItemPile> Unplaced { get; private set; } = [];

    /// <summary>L'ospite ha tolto <paramref name="pile"/> dal posto <paramref name="slot"/> del membro.</summary>
    public InventoryChange Took(int slot, ItemPile pile) => Record(new InventoryChange(_last + 1, slot, pile));

    /// <summary>L'ospite ha spostato <paramref name="pile"/> dal posto <paramref name="slot"/> al posto <paramref name="to"/> della griglia del membro (SNZ-198).</summary>
    public InventoryChange Moved(int slot, int to, ItemPile pile) => Record(new InventoryChange(_last + 1, slot, pile, to));

    /// <summary>L'ospite ha aggiunto <paramref name="pile"/> all'inventario del membro.</summary>
    public InventoryChange Added(ItemPile pile) => Record(new InventoryChange(_last + 1, null, pile));

    /// <summary>
    /// Legge un rapporto del client: il suo inventario <paramref name="reported"/>, con i cambi applicati fino a
    /// <paramref name="applied"/> e ciò che non gli è entrato. Non cambia niente finché non passa da
    /// <see cref="Accept"/>. Un rapporto che non torna (un numero impossibile, più oggetti caduti di quanti
    /// dati, un oggetto ceduto che non si può più togliere) è <see cref="InventoryErrorCodes.ReportMismatch"/>.
    /// </summary>
    public Result<InventoryReading> Read(CharacterInventory reported, int applied, IReadOnlyList<InventorySpill> spilled)
    {
        ArgumentNullException.ThrowIfNull(reported);
        ArgumentNullException.ThrowIfNull(spilled);
        if (applied < _applied || applied > _last)
        {
            return Mismatch($"cambi applicati fino a {applied}, attesi da {_applied} a {_last}");
        }

        var fallen = new List<ItemPile>();
        foreach (var group in spilled.Where(spill => spill.Number > _applied).GroupBy(spill => spill.Number))
        {
            var change = _pending.Find(change => change.Number == group.Key);
            var quantity = group.Sum(spill => (long)spill.Quantity);
            if (group.Key > applied || change is null or { TakenFrom: not null } || group.Any(spill => spill.Quantity < 1) || quantity > change.Pile.Quantity)
            {
                return Mismatch($"{quantity} oggetti del cambio {group.Key} non entrati");
            }

            fallen.Add(change.Pile with { Quantity = (int)quantity });
        }

        var inventory = reported.Copy();
        var unplaced = new List<ItemPile>();
        foreach (var change in _pending.Where(change => change.Number > applied))
        {
            var result = _rules.Apply(change, inventory);
            if (!result.IsSuccess)
            {
                return Mismatch($"il cambio {change.Number} non si riapplica ({result.Errors[0]})");
            }

            if (result.Value > 0)
            {
                unplaced.Add(change.Pile with { Quantity = result.Value });
            }
        }

        return Result<InventoryReading>.Success(new InventoryReading(inventory, applied, fallen, unplaced));
    }

    /// <summary>Il rapporto letto vale: i cambi che il client ha applicato non servono più.</summary>
    public void Accept(InventoryReading reading)
    {
        ArgumentNullException.ThrowIfNull(reading);
        _applied = reading.Applied;
        _pending.RemoveAll(change => change.Number <= _applied);
        Unplaced = reading.Unplaced;
    }

    private InventoryChange Record(InventoryChange change)
    {
        _last = change.Number;
        _pending.Add(change);
        return change;
    }

    private static Result<InventoryReading> Mismatch(string detail) =>
        Result<InventoryReading>.Failure([new Error(InventoryErrorCodes.ReportMismatch, detail)]);
}
