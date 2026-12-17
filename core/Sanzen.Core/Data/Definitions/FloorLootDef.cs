using System.Globalization;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// Il bottino di alcuni piani del dungeon, da <c>gioco/dati/bottino_piani.json</c> (SNZ-226, letto dalla SNZ-227; ARCHITETTURA §7.5 «Il piano
/// nel mondo»): che cosa c'è nei punti <c>bottino</c> pieni delle stanze e in quelli del vicolo col premio e della zona segreta. Ciò che la
/// tabella non dice lo dà il <c>loot</c> del tema in <c>biomi.json</c>. Le voci sono come quelle del tema: l'oggetto, quanti e il peso.
/// </summary>
/// <param name="Id">L'ID della tabella.</param>
/// <param name="Floors">I piani, <c>[da, a]</c> estremi compresi: vale la prima tabella del file che ha il piano.</param>
/// <param name="Room">Il bottino delle stanze; senza, quello del tema.</param>
/// <param name="Prize">Il bottino del vicolo col premio e della zona segreta; senza, quello del tema.</param>
public sealed record FloorLootDef(FloorLootId Id, IReadOnlyList<int> Floors, IReadOnlyList<BiomeLootDef>? Room = null, IReadOnlyList<BiomeLootDef>? Prize = null)
    : IContentDef<FloorLootId>
{
    /// <summary>Il primo piano della tabella.</summary>
    public int From => Floors.Count > 0 ? Floors[0] : 0;

    /// <summary>L'ultimo.</summary>
    public int To => Floors.Count > 1 ? Floors[1] : From;

    public bool IsOn(int floor) => floor >= From && floor <= To;

    public void Validate(ValidationScope scope)
    {
        ArgumentNullException.ThrowIfNull(scope);
        if (Floors.Count != 2 || From < 1 || To < From || To > BiomeDef.MostFloors)
        {
            scope.Report("floors", ContentErrorCodes.OutOfRange, $"[da, a] con 1 ≤ da ≤ a ≤ {BiomeDef.MostFloors.ToString(CultureInfo.InvariantCulture)}");
        }

        Check(scope, "room", Room ?? []);
        Check(scope, "prize", Prize ?? []);
    }

    private static void Check(ValidationScope scope, string field, IReadOnlyList<BiomeLootDef> loot)
    {
        for (var index = 0; index < loot.Count; index++)
        {
            scope.RequireReference(loot[index].ItemId, $"{field}[{index}].itemId");
            if (loot[index].Count < 1 || loot[index].Weight < 1)
            {
                scope.Report($"{field}[{index}]", ContentErrorCodes.OutOfRange, "count ≥ 1, weight ≥ 1");
            }
        }
    }
}
