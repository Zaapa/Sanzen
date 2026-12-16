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
public sealed record BiomeThemeDef(string Id, IReadOnlyList<int> Floors, string RoomGroup, string Surroundings, BiomeThemePiecesDef Pieces)
{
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
    }
}

/// <summary>
/// I pezzi di un tema (SNZ-186): quelli con cui chi costruisce il piano in gioco (DG-02) chiude le uscite non usate e raccorda le stanze. Le
/// stanze del tema portano i loro pezzi nei <c>.livello</c>.
/// </summary>
/// <param name="Wall">Il muro, che chiude un'uscita non usata fino al soffitto (§7.5).</param>
/// <param name="Floor">Il pavimento.</param>
/// <param name="Ceiling">Il soffitto.</param>
public sealed record BiomeThemePiecesDef(PieceId Wall, PieceId Floor, PieceId Ceiling);
