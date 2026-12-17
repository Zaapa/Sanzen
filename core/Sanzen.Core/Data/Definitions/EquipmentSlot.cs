using System.Text.Json.Serialization;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// Gli otto posti dell'equipaggiamento (SNZ-209; T-015 ne aveva due, l'arma e l'armatura, che ora è il busto): nel file
/// <c>oggetti.json</c> lo <c>slot</c> di un oggetto che si indossa, <c>"head"</c>, <c>"neck"</c>, <c>"chest"</c>, <c>"legs"</c>,
/// <c>"hands"</c>, <c>"feet"</c>, <c>"weapon"</c> o <c>"offhand"</c> (la mano secondaria: lo scudo, per chi lo porta).
/// L'ordine è quello in cui li mostra l'inventario, a sinistra e poi a destra dell'avatar.
/// </summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<EquipmentSlot>))]
public enum EquipmentSlot
{
    Head,
    Neck,
    Chest,
    Legs,
    Hands,
    Feet,
    Weapon,
    Offhand,
}

/// <summary>I posti dell'equipaggiamento come testo, quello di <c>oggetti.json</c> (<c>"offhand"</c>): così viaggiano in rete (SNZ-209).</summary>
public static class EquipmentSlots
{
    /// <summary>Il nome del posto, come nei dati.</summary>
    public static string Name(EquipmentSlot slot) => System.Text.Json.JsonNamingPolicy.SnakeCaseLower.ConvertName(slot.ToString());

    /// <summary>Il posto dal suo nome; <c>null</c> se non c'è (un nome sconosciuto, un numero, maiuscole diverse).</summary>
    public static EquipmentSlot? Parse(string? name) =>
        Enum.GetValues<EquipmentSlot>().Select(slot => (EquipmentSlot?)slot).FirstOrDefault(slot => Name(slot!.Value) == name);
}
