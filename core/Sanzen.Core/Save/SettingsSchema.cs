namespace Sanzen.Core.Save;

/// <summary>
/// La versione corrente dello schema delle impostazioni locali (<c>settings.json</c>, ARCHITETTURA
/// §11.5): la stessa regola del salvataggio, con le migrazioni in
/// <see cref="Migrations.SettingsMigrations"/> e i campioni <c>settings.v&lt;N&gt;.json</c>.
/// </summary>
public static class SettingsSchema
{
    public const int CurrentVersion = 1;
}
