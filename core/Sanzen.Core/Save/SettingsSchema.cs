namespace Sanzen.Core.Save;

/// <summary>
/// La versione corrente dello schema delle impostazioni locali (<c>settings.json</c>, ARCHITETTURA
/// §11.5): la stessa regola del salvataggio, con le migrazioni in
/// <see cref="Migrations.SettingsMigrations"/> e i campioni <c>settings.v&lt;N&gt;.json</c>.
/// </summary>
public static class SettingsSchema
{
    /// <summary>1: T-008 (memberId, nome, lingua); 2: R-3 (la chiave del gruppo, <c>groupKey</c>); 3: T-067 (<c>camera</c>); 4: SNZ-96 (<c>graphics</c>); 5: SNZ-220 (<c>quickBars</c>, facoltativo); 6: SNZ-225 (<c>damageNumbers</c>); 7: SNZ-377 (<c>hiddenTutorials</c>, facoltativo).</summary>
    public const int CurrentVersion = 7;
}
