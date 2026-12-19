using System.Text.Json.Nodes;

namespace Sanzen.Core.Save.Migrations;

/// <summary>
/// Dalla versione 20 alla 21 (SNZ-347): ogni personaggio può avere la sua run aperta nel dungeon (<c>run</c>); prima le run non c'erano, quindi
/// nessuno ne ha una.
/// </summary>
public sealed class CampaignV20ToV21 : IMigration
{
    public int From => 20;

    public void Apply(JsonObject root)
    {
        ArgumentNullException.ThrowIfNull(root);
        foreach (var character in root["characters"]!.AsArray())
        {
            character!.AsObject().TryAdd("run", null);
        }
    }
}
