using System.Text.Json.Serialization;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// Di quale marcatore dei luoghi è una voce di <c>raccolta.json</c> (SNZ-34): nel file è <c>"ore_node"</c> (il marcatore
/// <c>nodo_minerale</c>), <c>"herb_node"</c> (<c>nodo_erba</c>), <c>"breakable"</c> (<c>distruttibile</c>) o <c>"group_chest"</c>
/// (<c>grande_cassa</c>, SNZ-254: la grande cassa del gruppo, che si apre come una cassa). I nodi si usano, il distruttibile si colpisce.
/// </summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<GatheringKind>))]
public enum GatheringKind
{
    OreNode,
    HerbNode,
    Breakable,
    GroupChest,
}
