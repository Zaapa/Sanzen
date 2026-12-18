using System.Text.Json.Serialization;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// Il rango di uno stadio (SNZ-298, <c>rank</c> in <c>specie.json</c>): cambia come lo prendono gli stati (<c>Rules/Combat/CombatStatuses</c>). Nei dati è
/// <c>"normal"</c>, che vale se manca, o <c>"boss"</c>.
/// </summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<StageRank>))]
public enum StageRank
{
    /// <summary>Un nemico come gli altri.</summary>
    Normal,

    /// <summary>
    /// Un boss (la persona, 18/12/2026, D5): non si congela, la freccia di ghiaccio lo rallenta con le cariche del gelo e alla terza lo ferma per
    /// poco; la provocazione dura una parte (<c>status.bossTauntShare</c>); la bruciatura fa il danno pieno.
    /// </summary>
    Boss,
}
