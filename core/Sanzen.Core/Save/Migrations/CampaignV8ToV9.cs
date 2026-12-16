using System.Text.Json.Nodes;

namespace Sanzen.Core.Save.Migrations;

/// <summary>
/// Dalla versione 8 alla 9 (SNZ-34): i nodi di risorse consumati e gli oggetti distruttibili rotti (<c>spentSpots</c>), che
/// nascono vuoti: prima della 9 ogni nodo era intero.
/// </summary>
public sealed class CampaignV8ToV9 : IMigration
{
    public int From => 8;

    public void Apply(JsonObject root)
    {
        ArgumentNullException.ThrowIfNull(root);
        root.TryAdd("spentSpots", new JsonArray());
    }
}
