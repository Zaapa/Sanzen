using System.Text.Json.Nodes;

namespace Sanzen.Core.Save.Migrations;

/// <summary>Dalla versione 6 alla 7 (SNZ-42): la partita ha i corpi di chi è morto. Prima nessuno moriva per davvero: nessun corpo.</summary>
public sealed class CampaignV6ToV7 : IMigration
{
    public int From => 6;

    public void Apply(JsonObject root)
    {
        ArgumentNullException.ThrowIfNull(root);
        root.TryAdd("corpses", new JsonArray());
    }
}
