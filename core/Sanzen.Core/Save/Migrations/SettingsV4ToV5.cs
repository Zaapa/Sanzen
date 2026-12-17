using System.Text.Json.Nodes;

namespace Sanzen.Core.Save.Migrations;

/// <summary>
/// Versione 4 → 5 delle impostazioni locali (SNZ-220): il rombo delle scorciatoie dei personaggi, <c>quickBars</c>. È un campo
/// facoltativo e chi viene dalla 4 non ha sistemato niente: non si scrive. Le migrazioni non si cancellano.
/// </summary>
public sealed class SettingsV4ToV5 : IMigration
{
    public int From => 4;

    public void Apply(JsonObject root) => ArgumentNullException.ThrowIfNull(root);
}
