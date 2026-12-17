using System.Text.Json.Nodes;

namespace Sanzen.Core.Save.Migrations;

/// <summary>
/// Dalla versione 10 alla 11 (SNZ-216): la partita salva i depositi delle strutture di lavorazione. Quello di una struttura costruita sta
/// col suo lotto (<c>baseCamp.plots[].store</c>, che può mancare), quelli delle altre in <c>structureStores</c>. Prima il prodotto andava
/// nello zaino: nessun deposito.
/// </summary>
public sealed class CampaignV10ToV11 : IMigration
{
    public int From => 10;

    public void Apply(JsonObject root)
    {
        ArgumentNullException.ThrowIfNull(root);
        root.TryAdd("structureStores", new JsonArray());
    }
}
