using System.Text.Json.Nodes;

namespace Sanzen.Core.Save.Migrations;

/// <summary>
/// Dalla versione 19 alla 20 (SNZ-366): ogni personaggio ha le sue quest della bacheca personale (<c>quests</c>), e quelli di prima non hanno
/// ancora guardato la bacheca: nessuna settimana, nessun annuncio, niente di preso né di consegnato.
/// </summary>
public sealed class CampaignV19ToV20 : IMigration
{
    public int From => 19;

    public void Apply(JsonObject root)
    {
        ArgumentNullException.ThrowIfNull(root);
        foreach (var character in root["characters"]!.AsArray())
        {
            character!.AsObject().TryAdd("quests", new JsonObject
            {
                ["week"] = null,
                ["board"] = new JsonArray(),
                ["active"] = new JsonArray(),
                ["done"] = new JsonArray(),
            });
        }
    }
}
