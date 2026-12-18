using System.Text.Json.Nodes;

namespace Sanzen.Core.Save.Migrations;

/// <summary>
/// Dalla versione 16 alla 17 (SNZ-273): ogni personaggio ha la sua esperienza del job (<c>jobExperience</c>), e quelli di prima partono da 0.
/// </summary>
public sealed class CampaignV16ToV17 : IMigration
{
    public int From => 16;

    public void Apply(JsonObject root)
    {
        ArgumentNullException.ThrowIfNull(root);
        foreach (var character in root["characters"]!.AsArray())
        {
            character!.AsObject().TryAdd("jobExperience", 0);
        }
    }
}
