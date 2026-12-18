using System.Text.Json.Nodes;

namespace Sanzen.Core.Save.Migrations;

/// <summary>
/// Dalla versione 18 alla 19 (SNZ-345): ogni personaggio ha le sue classi, coi punti non spesi e i nodi sbloccati del loro albero
/// (<c>classes</c>), e quelli di prima non ne hanno. Livelli ed esperienza restano com'erano: che cosa diventano lo dice ND-05 (PA-37).
/// </summary>
public sealed class CampaignV18ToV19 : IMigration
{
    public int From => 18;

    public void Apply(JsonObject root)
    {
        ArgumentNullException.ThrowIfNull(root);
        foreach (var character in root["characters"]!.AsArray())
        {
            character!.AsObject().TryAdd("classes", new JsonArray());
        }
    }
}
