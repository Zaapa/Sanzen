using System.Text.Json.Serialization;

namespace Sanzen.Core.Data.Parameters;

/// <summary>
/// I numeri globali del gioco, da <c>gioco/dati/parametri.json</c> (T-002, ARCHITETTURA §8.1 e §11.1
/// E-3): un oggetto per area, ogni campo obbligatorio. Un numero di un contenuto (la vita di una specie,
/// la ricarica di un'abilità, il prezzo di un oggetto) non sta qui ma nella sua definizione. I valori
/// del repository sono segnaposto finché non li fissa il Game designer (PA-09); il documento è
/// <c>gioco/dati/PARAMETRI.md</c>.
/// </summary>
public sealed record GameParameters(
    TimeParameters Time,
    DungeonParameters Dungeon,
    PlayerParameters Player,
    CombatParameters Combat,
    ProgressionParameters Progression,
    InventoryParameters Inventory,
    InteractionParameters Interaction,
    RelayParameters Relay,
    FaceParameters Face,
    EnemyParameters Enemies,
    NoiseParameters Noise,
    DeathParameters Death,
    KnockoutParameters Knockout,
    ToastParameters Toasts,
    CraftingParameters Crafting,
    StatusParameters Status,
    GuildParameters Guild,
    ClassPointsParameters ClassPoints,
    [property: JsonPropertyName(GameParameters.UpdatesGroup)] UpdateParameters Updates)
{
    /// <summary>Il nome del gruppo degli aggiornamenti nel file, come lo fissa ARCHITETTURA §12.4.</summary>
    public const string UpdatesGroup = "aggiornamenti";
}
