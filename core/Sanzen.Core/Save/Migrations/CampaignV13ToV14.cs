using System.Text.Json.Nodes;

namespace Sanzen.Core.Save.Migrations;

/// <summary>
/// Dalla versione 13 alla 14 (SNZ-243): la partita salva la mappa del gruppo nei dungeon (<c>dungeonMaps</c>, che può mancare). Prima non
/// c'era: la mappa comincia vuota.
/// </summary>
public sealed class CampaignV13ToV14 : IMigration
{
    public int From => 13;

    public void Apply(JsonObject root) => ArgumentNullException.ThrowIfNull(root);
}
