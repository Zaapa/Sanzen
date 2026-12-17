using System.Text.Json.Nodes;

namespace Sanzen.Core.Save.Migrations;

/// <summary>
/// Dalla versione 13 alla 14: un segnaposto che non cambia niente. La 14 è di un'altra card (SNZ-243), che porta la sua migrazione: quando
/// le due si uniscono vale la sua, e questo file sparisce.
/// </summary>
public sealed class CampaignV13ToV14 : IMigration
{
    public int From => 13;

    public void Apply(JsonObject root) => ArgumentNullException.ThrowIfNull(root);
}
