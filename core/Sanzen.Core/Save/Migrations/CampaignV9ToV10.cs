using System.Text.Json.Nodes;

namespace Sanzen.Core.Save.Migrations;

/// <summary>
/// Dalla versione 9 alla 10 (SNZ-34): i nodi di risorse consumati e gli oggetti distruttibili rotti (<c>spentSpots</c>), che
/// nascono vuoti: prima della 10 ogni nodo era intero.
/// </summary>
public sealed class CampaignV9ToV10 : IMigration
{
    public int From => 9;

    public void Apply(JsonObject root)
    {
        ArgumentNullException.ThrowIfNull(root);
        root.TryAdd("spentSpots", new JsonArray());
    }
}
