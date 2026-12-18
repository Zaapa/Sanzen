using System.Text.Json.Nodes;

namespace Sanzen.Core.Save.Migrations;

/// <summary>
/// Dalla versione 17 alla 18 (SNZ-275): la partita salva i lavori a mano rimasti aperti dopo la colata (<c>openHandwork</c>). Prima non ce
/// n'erano: nessuno.
/// </summary>
public sealed class CampaignV17ToV18 : IMigration
{
    public int From => 17;

    public void Apply(JsonObject root)
    {
        ArgumentNullException.ThrowIfNull(root);
        root.TryAdd("openHandwork", new JsonArray());
    }
}
