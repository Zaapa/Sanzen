using System.Globalization;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// Definizione di un bioma, da <c>gioco/dati/biomi.json</c> (ARCHITETTURA §8.1). Dal SNZ-39 porta il suo dungeon: chi lo compone,
/// con quale gruppo di stanze, quanti piani e quali specie in quali piani. I campi della regione li aggiunge T-033.
/// </summary>
/// <param name="Id">L'ID del bioma.</param>
/// <param name="Composer">Il compositore dei piani, una strategia registrata in <c>SimulationBuilder</c> (§11.3): <c>room_graph</c>.</param>
/// <param name="RoomGroup">Il gruppo di stanze, la cartella <c>gioco/livelli/stanze/&lt;gruppo&gt;/</c>.</param>
/// <param name="Floors">Quanti piani ha il dungeon (D-70, D-72); l'ultimo ha la stanza del boss.</param>
/// <param name="Species">Le specie che vi compaiono, ognuna col suo peso e coi piani in cui compare.</param>
public sealed record BiomeDef(BiomeId Id, string Composer, string RoomGroup, int Floors, IReadOnlyList<BiomeSpeciesDef> Species)
    : IContentDef<BiomeId>
{
    /// <summary>Il più di piani di un dungeon: i 50 di D-70.</summary>
    public const int MostFloors = 50;

    /// <summary>Le specie che possono comparire al piano <paramref name="floor"/>, nell'ordine del file.</summary>
    public IEnumerable<BiomeSpeciesDef> SpeciesOn(int floor) => Species.Where(species => species.IsOn(floor));

    public void Validate(ValidationScope scope)
    {
        ArgumentNullException.ThrowIfNull(scope);
        if (!ContentIdFormat.IsValid(Composer))
        {
            scope.Report("composer", ContentErrorCodes.InvalidValue, Composer);
        }

        if (!ContentIdFormat.IsValid(RoomGroup))
        {
            scope.Report("roomGroup", ContentErrorCodes.InvalidValue, RoomGroup);
        }

        if (Floors is < 1 or > MostFloors)
        {
            scope.Report("floors", ContentErrorCodes.OutOfRange, $"{Floors.ToString(CultureInfo.InvariantCulture)} ∉ [1, {MostFloors}]");
        }

        for (var index = 0; index < Species.Count; index++)
        {
            Species[index].Validate(scope, $"species[{index}]", Floors);
        }

        var empty = Enumerable.Range(1, Math.Clamp(Floors, 0, MostFloors)).Where(floor => !SpeciesOn(floor).Any()).ToList();
        if (empty.Count > 0)
        {
            scope.Report("species", ContentErrorCodes.InvalidValue, $"nessuna specie ai piani {string.Join(", ", empty)}");
        }
    }
}
