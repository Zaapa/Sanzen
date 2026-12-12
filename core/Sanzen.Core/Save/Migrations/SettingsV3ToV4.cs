using System.Text.Json.Nodes;

namespace Sanzen.Core.Save.Migrations;

/// <summary>
/// Versione 3 → 4 delle impostazioni locali (SNZ-96, RF-105): le scelte di grafica, senza livello: lo sceglie il
/// gioco dalla scheda video, come al primo avvio. Le migrazioni non si cancellano.
/// </summary>
public sealed class SettingsV3ToV4 : IMigration
{
    public int From => 3;

    public void Apply(JsonObject root)
    {
        ArgumentNullException.ThrowIfNull(root);
        root["graphics"] = new JsonObject
        {
            ["level"] = null,
            ["custom"] = false,
            ["screenMode"] = "windowed",
            ["vSync"] = null,
            ["maxFps"] = null,
            ["renderScale"] = null,
            ["shadows"] = null,
            ["antialiasing"] = null,
            ["viewDistance"] = null,
            ["showPerformance"] = false,
        };
    }
}
