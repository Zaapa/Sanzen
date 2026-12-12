using System.Text.Json.Nodes;

namespace Sanzen.Core.Save.Migrations;

/// <summary>
/// Versione 2 → 3 delle impostazioni locali (T-067, RF-102): le scelte della camera, coi valori di chi non ha
/// ancora scelto. Scritti qui e non presi da <see cref="CameraSettings.Default"/>: una migrazione non cambia
/// quando cambia il gioco. Le migrazioni non si cancellano.
/// </summary>
public sealed class SettingsV2ToV3 : IMigration
{
    public int From => 2;

    public void Apply(JsonObject root)
    {
        ArgumentNullException.ThrowIfNull(root);
        root["camera"] = new JsonObject
        {
            ["mouseSensitivity"] = 1,
            ["stickSensitivity"] = 1,
            ["invertY"] = false,
            ["shoulder"] = "right",
        };
    }
}
