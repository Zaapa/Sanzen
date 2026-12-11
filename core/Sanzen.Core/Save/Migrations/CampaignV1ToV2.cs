using System.Text.Json.Nodes;

namespace Sanzen.Core.Save.Migrations;

/// <summary>
/// Dalla versione 1 alla 2 (T-015): ogni personaggio ha l'equipaggiamento, un'arma e un'armatura; nei
/// salvataggi della versione 1 non c'era, quindi il personaggio non indossa niente.
/// </summary>
public sealed class CampaignV1ToV2 : IMigration
{
    public int From => 1;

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
