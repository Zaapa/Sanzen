using System.Text.Json.Nodes;

namespace Sanzen.Core.Save.Migrations;

/// <summary>
/// Dalla versione 3 alla 4 (SNZ-121): ogni personaggio ha l'aspetto. Quelli di prima non l'hanno scelto: resta
/// <c>null</c>, e la lettura gli dà quello di partenza, che viene dai dati del gioco.
/// </summary>
public sealed class CampaignV3ToV4 : IMigration
{
    public int From => 3;

    public void Apply(JsonObject root)
    {
        ArgumentNullException.ThrowIfNull(root);
        if (root["characters"] is not JsonArray characters)
        {
            return;
        }

        foreach (var character in characters)
        {
            if (character is JsonObject fields)
            {
                fields.TryAdd("appearance", null);
            }
        }
    }
}
