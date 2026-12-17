using System.Globalization;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// Un tema del dungeon di un bioma (SNZ-186, DG-15): i piani che sono suoi, il gruppo di stanze, i pezzi e l'ambiente con la sua luce e la
/// sua nebbia. Un tema in più è una voce in più nei dati, con la sua cartella di stanze e la sua scena d'ambiente: niente codice.
/// </summary>
/// <param name="Id">Il nome del tema, unico nel bioma.</param>
/// <param name="Floors">I suoi piani, <c>[da, a]</c> estremi compresi: i temi del bioma si seguono senza buchi dal piano 1 all'ultimo.</param>
/// <param name="RoomGroup">Il gruppo di stanze, la cartella <c>gioco/livelli/stanze/&lt;gruppo&gt;/</c>.</param>
/// <param name="Surroundings">
/// L'ambiente, cioè la luce e la nebbia: la scena <c>gioco/scenes/world/ambienti/&lt;nome&gt;.tscn</c>, come il campo <c>ambiente</c> di un
/// <c>.livello</c> (§7.6).
/// </param>
/// <param name="Pieces">I pezzi del tema, da <c>pezzi.json</c>.</param>
/// <param name="Loot">
/// Che cosa c'è nei punti <c>bottino</c> pieni dei piani del tema (SNZ-170): l'oggetto, quanti e il peso con cui il seme lo sceglie. Senza, i
/// punti restano vuoti.
/// </param>
public sealed record BiomeThemeDef(string Id, IReadOnlyList<int> Floors, string RoomGroup, string Surroundings, BiomeThemePiecesDef Pieces, IReadOnlyList<BiomeLootDef>? Loot = null)
{
    /// <summary>Il bottino del tema, vuoto se i dati non ne dicono.</summary>
    public IReadOnlyList<BiomeLootDef> LootOrNone => Loot ?? [];

    /// <summary>Il primo piano del tema.</summary>
    public int From => Floors.Count > 0 ? Floors[0] : 0;

    /// <summary>L'ultimo.</summary>
    public int To => Floors.Count > 1 ? Floors[1] : From;

    public bool IsOn(int floor) => floor >= From && floor <= To;

    internal void Validate(ValidationScope scope, string field, int floors)
    {
        foreach (var (value, name) in new[] { (Id, "id"), (RoomGroup, "roomGroup"), (Surroundings, "surroundings") })
        {
            if (!ContentIdFormat.IsValid(value))
            {
                scope.Report($"{field}.{name}", ContentErrorCodes.InvalidValue, value);
            }
        }

        if (Floors.Count != 2 || From < 1 || To < From || To > floors)
        {
            scope.Report($"{field}.floors", ContentErrorCodes.OutOfRange, $"[da, a] con 1 ≤ da ≤ a ≤ {floors.ToString(CultureInfo.InvariantCulture)}");
        }

        scope.RequireReference(Pieces.Wall, $"{field}.pieces.wall");
        scope.RequireReference(Pieces.Floor, $"{field}.pieces.floor");
        scope.RequireReference(Pieces.Ceiling, $"{field}.pieces.ceiling");
        for (var index = 0; index < Pieces.BreakablesOrNone.Count; index++)
        {
            scope.RequireReference(Pieces.BreakablesOrNone[index], $"{field}.pieces.breakables[{index}]");
        }

        for (var index = 0; index < LootOrNone.Count; index++)
        {
            var loot = LootOrNone[index];
            scope.RequireReference(loot.ItemId, $"{field}.loot[{index}].itemId");
            if (loot.Count < 1 || loot.Weight < 1)
            {
                scope.Report($"{field}.loot[{index}]", ContentErrorCodes.OutOfRange, "count ≥ 1, weight ≥ 1");
            }
        }
    }
}

/// <summary>
/// I pezzi di un tema (SNZ-186): quelli con cui chi costruisce il piano in gioco (DG-02) chiude le uscite non usate e raccorda le stanze. Le
/// stanze del tema portano i loro pezzi nei <c>.livello</c>.
/// </summary>
/// <param name="Wall">Il muro, che chiude un'uscita non usata fino al soffitto (§7.5).</param>
/// <param name="Floor">Il pavimento.</param>
/// <param name="Ceiling">Il soffitto.</param>
/// <param name="Breakables">Gli oggetti che si mettono nei punti <c>distruttibile</c> pieni (SNZ-170), uno a caso col seme; senza, nessuno.</param>
public sealed record BiomeThemePiecesDef(PieceId Wall, PieceId Floor, PieceId Ceiling, IReadOnlyList<PieceId>? Breakables = null)
{
    /// <summary>I distruttibili del tema, vuoto se i dati non ne dicono.</summary>
    public IReadOnlyList<PieceId> BreakablesOrNone => Breakables ?? [];
}

/// <summary>Un bottino di un tema (SNZ-170): l'oggetto, quanti in una pila, e il peso con cui il seme lo sceglie fra gli altri.</summary>
public sealed record BiomeLootDef(ItemId ItemId, int Count, int Weight);
