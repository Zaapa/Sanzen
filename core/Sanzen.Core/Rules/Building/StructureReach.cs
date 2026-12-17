using Sanzen.Core.Common;
using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Rules.Building;

/// <summary>
/// Se una struttura si può usare da dove sta chi la chiede (SNZ-230): lavorarci (SNZ-27) e prendere dal suo deposito (SNZ-216) vogliono
/// che la struttura sia costruita su un lotto e che chi chiede sia a non più di <c>interaction.workReach</c> metri dal bordo di quel
/// lotto, come per raccogliere un oggetto (<c>ItemRules.CanPickUp</c>). Lo giudica l'ospite: un client che chiede da lontano ha il suo no.
/// </summary>
public static class StructureReach
{
    /// <summary>
    /// <c>null</c> se si può; se no l'errore, <see cref="BuildingErrorCodes.StructureNotBuilt"/> o <see cref="BuildingErrorCodes.StructureTooFar"/>.
    /// <paramref name="isNear"/> dice se chi chiede è vicino a uno dei lotti dati (i nomi dei lotti su cui la struttura è costruita).
    /// </summary>
    public static Error? Check(BuiltStructures built, StructureId structure, Func<IReadOnlyCollection<string>, bool> isNear)
    {
        ArgumentNullException.ThrowIfNull(built);
        ArgumentNullException.ThrowIfNull(isNear);
        var homes = built.All.Where(one => one.StructureId == structure).Select(one => one.PlotId).ToList();
        if (homes.Count == 0)
        {
            return new Error(BuildingErrorCodes.StructureNotBuilt, structure.Value);
        }

        return isNear(homes) ? null : new Error(BuildingErrorCodes.StructureTooFar, structure.Value);
    }
}
