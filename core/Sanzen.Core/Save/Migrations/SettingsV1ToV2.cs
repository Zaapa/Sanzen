using System.Text.Json.Nodes;

namespace Sanzen.Core.Save.Migrations;

/// <summary>
/// Versione 1 → 2 delle impostazioni locali (R-3, ARCHITETTURA §6.2): il campo della chiave del gruppo,
/// vuoto (<c>null</c>): chi ospita la scrive nelle Opzioni. Le migrazioni non si cancellano.
/// </summary>
public sealed class SettingsV1ToV2 : IMigration
{
    public int From => 1;

    public void Apply(JsonObject root)
    {
        ArgumentNullException.ThrowIfNull(root);
        root["groupKey"] = null;
    }
}
