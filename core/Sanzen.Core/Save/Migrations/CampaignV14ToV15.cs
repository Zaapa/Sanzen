using System.Text.Json.Nodes;

namespace Sanzen.Core.Save.Migrations;

/// <summary>
/// Dalla versione 14 alla 15 (SNZ-241): la partita salva le casse che si aprono, con ciò che c'è dentro (<c>chests</c>). Prima una cassa si
/// rompeva come un barile: nessuna cassa.
/// </summary>
public sealed class CampaignV14ToV15 : IMigration
{
    public int From => 14;

    public void Apply(JsonObject root)
    {
        ArgumentNullException.ThrowIfNull(root);
        root.TryAdd("chests", new JsonArray());
    }
}
