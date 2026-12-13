using System.Text.Json.Nodes;

namespace Sanzen.Core.Save.Migrations;

/// <summary>
/// Dalla versione 4 alla 5 (SNZ-147): l'aspetto ha la forma e il colore degli occhi. Chi c'era prima non li ha scelti: restano
/// <c>null</c>, e la lettura dà quelli di partenza, che vengono dai dati del gioco, senza toccare il resto.
/// </summary>
public sealed class CampaignV4ToV5 : IMigration
{
    public int From => 4;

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
                appearance.TryAdd("eyes", null);
                appearance.TryAdd("eyesDye", null);
            }
        }
    }
}
