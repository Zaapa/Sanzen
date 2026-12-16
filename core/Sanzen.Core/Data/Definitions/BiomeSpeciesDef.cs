using System.Globalization;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions;

/// <summary>Una specie di un bioma (SNZ-39): quanto pesa nella scelta e in quali piani del dungeon compare.</summary>
/// <param name="SpeciesId">La specie, da <c>specie.json</c>.</param>
/// <param name="Weight">Il suo peso fra le specie dello stesso piano, maggiore di 0.</param>
/// <param name="Floors">I piani, <c>[da, a]</c> estremi compresi, dentro i piani del bioma.</param>
public sealed record BiomeSpeciesDef(SpeciesId SpeciesId, double Weight, IReadOnlyList<int> Floors)
{
    /// <summary>Il primo piano in cui compare.</summary>
    public int From => Floors.Count > 0 ? Floors[0] : 0;

    /// <summary>L'ultimo.</summary>
    public int To => Floors.Count > 1 ? Floors[1] : From;

    public bool IsOn(int floor) => floor >= From && floor <= To;

    internal void Validate(ValidationScope scope, string field, int floors)
    {
        scope.RequireReference(SpeciesId, $"{field}.speciesId");
        if (!(Weight > 0 && double.IsFinite(Weight)))
        {
            scope.Report($"{field}.weight", ContentErrorCodes.OutOfRange, $"{Weight.ToString(CultureInfo.InvariantCulture)} ∉ (0, ∞)");
        }

        if (Floors.Count != 2 || From < 1 || To < From || To > floors)
        {
            scope.Report($"{field}.floors", ContentErrorCodes.OutOfRange, $"[da, a] con 1 ≤ da ≤ a ≤ {floors.ToString(CultureInfo.InvariantCulture)}");
        }
    }
}
