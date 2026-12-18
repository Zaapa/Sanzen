using System.Text.Json.Nodes;

namespace Sanzen.Core.Save.Migrations;

/// <summary>
/// Versione 6 → 7 delle impostazioni locali (SNZ-377): i minigiochi del lavoro a mano di cui non si mostra più la spiegazione,
/// <c>hiddenTutorials</c>. È un campo facoltativo e chi viene dalla 6 le vede tutte: non si scrive. Le migrazioni non si cancellano.
/// </summary>
public sealed class SettingsV6ToV7 : IMigration
{
    public int From => 6;

    public void Apply(JsonObject root) => ArgumentNullException.ThrowIfNull(root);
}
