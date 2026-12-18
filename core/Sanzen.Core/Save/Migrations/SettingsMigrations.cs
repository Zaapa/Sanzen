namespace Sanzen.Core.Save.Migrations;

/// <summary>
/// Le migrazioni delle impostazioni locali, una per passo, da 1 alla versione corrente
/// (<see cref="SettingsSchema.CurrentVersion"/>). Una versione nuova aggiunge qui la sua.
/// </summary>
public static class SettingsMigrations
{
    public static MigrationChain Chain { get; } = new(SettingsSchema.CurrentVersion, [new SettingsV1ToV2(), new SettingsV2ToV3(), new SettingsV3ToV4(), new SettingsV4ToV5(), new SettingsV5ToV6(), new SettingsV6ToV7()]);
}
