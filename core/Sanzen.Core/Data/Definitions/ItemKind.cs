using System.Text.Json.Serialization;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// Il tipo di un oggetto (ARCHITETTURA §8.1): nel file è <c>"weapon"</c>, <c>"armor"</c>, <c>"potion"</c>,
/// <c>"resource"</c> o <c>"product"</c>. Solo armi e armature si indossano (T-015).
/// </summary>
[JsonConverter(typeof(ItemKindJsonConverter))]
public enum ItemKind
{
    Weapon,
    Armor,
    Potion,
    Resource,
    Product,
}
