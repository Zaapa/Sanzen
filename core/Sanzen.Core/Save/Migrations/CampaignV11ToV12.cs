using System.Text.Json.Nodes;

namespace Sanzen.Core.Save.Migrations;

/// <summary>
/// Dalla versione 11 alla 12 (SNZ-214): un corpo può essere di un nemico, con la sua specie e il suo stadio (<c>corpses[].enemy</c>, che
/// può mancare). Prima i nemici spargevano il bottino a terra: ogni corpo salvato è di un personaggio, e resta com'è.
/// </summary>
public sealed class CampaignV11ToV12 : IMigration
{
    public int From => 11;

    public void Apply(JsonObject root) => ArgumentNullException.ThrowIfNull(root);
}
