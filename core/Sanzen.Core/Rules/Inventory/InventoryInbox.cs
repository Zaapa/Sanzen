using Sanzen.Core.Common;

namespace Sanzen.Core.Rules.Inventory;

/// <summary>
/// Sul client, i cambi dell'inventario decisi dall'ospite, applicati in ordine e una volta sola (l'altra metà
/// di <see cref="InventoryLedger"/>). <see cref="Applied"/> e <see cref="Spilled"/> viaggiano con ogni
/// rapporto sul personaggio.
/// </summary>
public sealed class InventoryInbox(ItemRules rules)
{
    private readonly ItemRules _rules = rules;
    private readonly List<InventorySpill> _spilled = [];

    /// <summary>Il numero dell'ultimo cambio applicato; 0 all'ingresso.</summary>
    public int Applied { get; private set; }

    /// <summary>Ciò che non è entrato, da quando si è in partita: l'ospite guarda solo i cambi che non sapeva applicati.</summary>
    public IReadOnlyList<InventorySpill> Spilled => _spilled;

    /// <summary>
    /// Applica <paramref name="change"/> a <paramref name="inventory"/>; l'esito dice quanti oggetti non sono
    /// entrati. Un cambio fuori ordine, o che non si può applicare, non cambia niente.
    /// </summary>
    public Result<int> Apply(InventoryChange change, IItemContainer inventory)
    {
        ArgumentNullException.ThrowIfNull(change);
        if (change.Number != Applied + 1)
        {
            return Result<int>.Failure([new Error(InventoryErrorCodes.ReportMismatch, $"cambio {change.Number}, atteso {Applied + 1}")]);
        }

        var result = _rules.Apply(change, inventory);
        if (!result.IsSuccess)
        {
            return result;
        }

        Applied = change.Number;
        if (result.Value > 0)
        {
            _spilled.Add(new InventorySpill(change.Number, result.Value));
        }

        return result;
    }
}
