using System.Text.Json.Nodes;

namespace Sanzen.Core.Save.Migrations;

/// <summary>
/// Dalla versione 2 alla 3 (T-015): ogni personaggio ha l'equipaggiamento, un'arma e un'armatura; nei
/// salvataggi delle versioni 1 e 2 non c'era, quindi il personaggio non indossa niente.
/// </summary>
public sealed class CampaignV2ToV3 : IMigration
{
    public int From => 2;

    public void Apply(JsonObject root)
    {
        ArgumentNullException.ThrowIfNull(root);
        if (root["characters"] is not JsonArray characters)
        {
            return;
        }

        foreach (var character in characters)
        {
            if (character is JsonObject fields && !fields.ContainsKey("equipment"))
            {
                fields["equipment"] = new JsonObject { ["weapon"] = null, ["armor"] = null };
            }
        }
    }
}
