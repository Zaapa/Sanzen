using System.Text.Json.Nodes;

namespace Sanzen.Core.Save.Migrations;

/// <summary>
/// Dalla versione 9 alla 10 (SNZ-216): la partita salva i depositi delle strutture di lavorazione. Quello di una struttura costruita sta
/// col suo lotto (<c>baseCamp.plots[].store</c>, che può mancare), quelli delle altre in <c>structureStores</c>. Prima il prodotto andava
/// nello zaino: nessun deposito. (La raccolta, SNZ-34, che portava anche lei una versione nuova, si rinumera dopo questa.)
/// </summary>
public sealed class CampaignV9ToV10 : IMigration
{
    public int From => 9;

    public void Apply(JsonObject root)
    {
        ArgumentNullException.ThrowIfNull(root);
        root.TryAdd("structureStores", new JsonArray());
    }
}
