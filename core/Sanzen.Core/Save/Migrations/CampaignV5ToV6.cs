using System.Text.Json.Nodes;

namespace Sanzen.Core.Save.Migrations;

/// <summary>
/// Dalla versione 5 alla 6 (SNZ-151): l'aspetto ha la barba. Chi c'era prima non l'ha scelta: resta <c>null</c>, e la lettura dà nessuna
/// barba, senza toccare il resto.
/// </summary>
public sealed class CampaignV5ToV6 : IMigration
{
    public int From => 5;

    public void Apply(JsonObject root)
    {
        ArgumentNullException.ThrowIfNull(root);
        if (root["characters"] is not JsonArray characters)
        {
            return;
        }

        foreach (var character in characters)
        {
            if (character is JsonObject fields && fields["appearance"] is JsonObject appearance)
            {
                appearance.TryAdd("beard", null);
            }
        }
    }
}
