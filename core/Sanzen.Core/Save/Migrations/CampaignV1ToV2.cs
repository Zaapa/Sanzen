using System.Text.Json.Nodes;

namespace Sanzen.Core.Save.Migrations;

/// <summary>
/// Versione 1 → 2 (T-014): ogni personaggio riceve il livello e l'esperienza, coi valori di un
/// personaggio nuovo (livello 1, nessuna esperienza). Le migrazioni non si cancellano.
/// </summary>
public sealed class CampaignV1ToV2 : IMigration
{
    public int From => 1;

    public void Apply(JsonObject root)
    {
        ArgumentNullException.ThrowIfNull(root);
        foreach (var character in root["characters"]!.AsArray())
        {
            var fields = character!.AsObject();
            fields["level"] = 1;
            fields["experience"] = 0;
        }
    }
}
