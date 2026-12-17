using System.Text.Json.Nodes;

namespace Sanzen.Core.Save.Migrations;

/// <summary>
/// Versione 5 → 6 delle impostazioni locali (SNZ-225): i numeri del danno, <c>damageNumbers</c>, che si possono spegnere nelle Opzioni. Chi viene dalla
/// 5 li ha accesi, come chi gioca la prima volta. Le migrazioni non si cancellano.
/// </summary>
public sealed class SettingsV5ToV6 : IMigration
{
    public int From => 5;

    public void Apply(JsonObject root)
    {
        ArgumentNullException.ThrowIfNull(root);
        root["damageNumbers"] = true;
    }
}
