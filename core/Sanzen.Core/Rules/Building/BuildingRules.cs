using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Rules.Inventory;

namespace Sanzen.Core.Rules.Building;

/// <summary>
/// Costruire le strutture sui lotti del campo base (SNZ-26, T-026, RF-51). Si sceglie fra le strutture di <c>strutture.json</c>,
/// nell'ordine del file, ognuna una volta sola: già costruita non c'è più fra le scelte. Si paga con gli oggetti di un contenitore
/// (<see cref="IItemContainer"/>, l'inventario di chi costruisce): le monete sono un oggetto del costo come gli altri. Nessun ramo sulla
/// struttura (E-1).
/// <para>Una costruzione è tutta in un colpo: se il lotto non è libero, la struttura c'è già o manca qualcosa, niente cambia. Se no toglie
/// il costo, nell'ordine del file e ognuno dai posti in ordine di lettura, e la struttura è sul lotto.</para>
/// </summary>
/// <param name="structures">Il registro delle strutture.</param>
/// <param name="rules">Le regole dei posti e delle pile.</param>
public sealed class BuildingRules(Registry<StructureId, StructureDef> structures, ItemRules rules)
{
    private readonly Registry<StructureId, StructureDef> _structures = structures ?? throw new ArgumentNullException(nameof(structures));
    private readonly ItemRules _rules = rules ?? throw new ArgumentNullException(nameof(rules));

    /// <summary>Le strutture che si possono ancora costruire, nell'ordine di <c>strutture.json</c>.</summary>
    public IReadOnlyList<StructureDef> Choices(BuiltStructures built)
    {
        ArgumentNullException.ThrowIfNull(built);
        return [.. _structures.All.Where(structure => !built.IsBuilt(structure.Id))];
    }

    /// <summary>Quanti oggetti <paramref name="itemId"/> ci sono in <paramref name="container"/>, in tutte le pile.</summary>
    public static int Count(IItemContainer container, ItemId itemId)
    {
        ArgumentNullException.ThrowIfNull(container);
        return container.Slots.Sum(pile => pile?.ItemId == itemId ? pile.Quantity : 0);
    }

    /// <summary>Ciò che del costo di <paramref name="structure"/> manca in <paramref name="from"/>, nell'ordine del costo; vuoto se c'è tutto.</summary>
    public IReadOnlyList<MissingItem> Missing(StructureDef structure, IItemContainer from)
    {
        ArgumentNullException.ThrowIfNull(structure);
        ArgumentNullException.ThrowIfNull(from);
        return [.. structure.Cost
            .Select(cost => new MissingItem(cost.ItemId, cost.Quantity - Count(from, cost.ItemId)))
            .Where(missing => missing.Quantity > 0)];
    }

    /// <summary>
    /// Costruisce <paramref name="structureId"/> sul lotto <paramref name="plotId"/>, uno di <paramref name="plots"/> (i lotti del campo
    /// base), pagando con <paramref name="from"/>; la struttura entra in <paramref name="built"/>. L'esito dice che cosa si è tolto e dove.
    /// </summary>
    public Result<StructureBuilt> Build(StructureId structureId, string plotId, IReadOnlyCollection<string> plots, IItemContainer from, BuiltStructures built)
    {
        ArgumentNullException.ThrowIfNull(plots);
        ArgumentNullException.ThrowIfNull(from);
        ArgumentNullException.ThrowIfNull(built);
        if (!_structures.TryGet(structureId, out var structure))
        {
            return Failure(BuildingErrorCodes.UnknownStructure, structureId.Value);
        }

        if (!plots.Contains(plotId))
        {
            return Failure(BuildingErrorCodes.UnknownPlot, plotId);
        }

        if (built.On(plotId) is { } there)
        {
            return Failure(BuildingErrorCodes.PlotTaken, $"{plotId}: {there.Value}");
        }

        if (built.IsBuilt(structureId))
        {
            return Failure(BuildingErrorCodes.AlreadyBuilt, structureId.Value);
        }

        if (Missing(structure, from) is { Count: > 0 } missing)
        {
            return Failure(BuildingErrorCodes.MissingCost, string.Join(", ", missing.Select(item => $"{item.ItemId.Value}×{item.Quantity}")));
        }

        var paid = new List<PaidPile>();
        foreach (var cost in structure.Cost)
        {
            var left = cost.Quantity;
            for (var slot = 0; slot < from.Slots.Count && left > 0; slot++)
            {
                if (from.Slots[slot] is not { } pile || pile.ItemId != cost.ItemId)
                {
                    continue;
                }

                var removed = _rules.Remove(from, slot, Math.Min(left, pile.Quantity));
                if (!removed.IsSuccess)
                {
                    throw new InvalidOperationException($"Il costo del posto {slot} non si toglie: {removed.Errors[0]}");
                }

                paid.Add(new PaidPile(slot, removed.Value));
                left -= removed.Value.Quantity;
            }
        }

        var done = new BuiltStructure(plotId, structureId);
        built.Add(done);
        return Result<StructureBuilt>.Success(new StructureBuilt(done, paid));
    }

    private static Result<StructureBuilt> Failure(string code, string detail) => Result<StructureBuilt>.Failure([new Error(code, detail)]);
}
