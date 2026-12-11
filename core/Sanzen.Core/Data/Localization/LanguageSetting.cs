namespace Sanzen.Core.Data.Localization;

/// <summary>
/// Il campo della lingua scelta nelle impostazioni locali (<c>settings.json</c>, ARCHITETTURA §8.2). Il
/// file lo legge e lo scrive solo <c>Sanzen.Core.Save.SettingsStore</c>, con versione e scrittura
/// atomica; la lingua salvata è <c>LocalSettings.Language</c>.
/// </summary>
public static class LanguageSetting
{
    public const string Field = "language";
}
