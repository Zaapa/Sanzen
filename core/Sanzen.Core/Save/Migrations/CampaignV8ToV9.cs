using System.Text.Json.Nodes;

namespace Sanzen.Core.Save.Migrations;

/// <summary>
/// Dalla versione 8 alla 9 (SNZ-26): la partita ha il campo base, con le strutture costruite sui lotti (<c>baseCamp.plots</c>). Prima non
/// se ne costruivano: nasce vuoto.
/// </summary>
public sealed class CampaignV8ToV9 : IMigration
{
    public int From => 8;

    public void Apply(JsonObject root)
    {
        ArgumentNullException.ThrowIfNull(root);
        root.TryAdd("baseCamp", new JsonObject { ["plots"] = new JsonArray() });
    }
}
