using System.Text.Json.Nodes;

namespace Sanzen.Core.Save.Migrations;

/// <summary>
/// Dalla versione 8 alla 9 (SNZ-216): la partita salva i depositi delle strutture di lavorazione. Prima il prodotto andava nello zaino:
/// nessun deposito. (In develop la 9 è di SNZ-26 e la 10 di SNZ-34: all'unione questa diventa la 11.)
/// </summary>
public sealed class CampaignV8ToV9 : IMigration
{
    public int From => 8;

    public void Apply(JsonObject root)
    {
        ArgumentNullException.ThrowIfNull(root);
        root.TryAdd("structureStores", new JsonArray());
    }
}
