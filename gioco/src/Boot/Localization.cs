using System;
using Godot;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Save;
using Sanzen.Net;
using CoreError = Sanzen.Core.Common.Error;

namespace Sanzen.Boot;

/// <summary>
/// Le traduzioni del gioco (T-003, RNF-01), caricate come autoload prima della scena principale:
/// legge <c>res://testi/testi.csv</c> con <see cref="TranslationTable"/>, le registra nel motore (così
/// <c>Tr()</c> e le etichette si traducono da sole, e una chiave senza testo si vede come chiave),
/// sceglie la lingua (salvata, poi quella del sistema se italiano o inglese, altrimenti inglese) e,
/// cambiandola dalle opzioni con <see cref="SetLanguage"/>, aggiorna subito ciò che è a schermo e
/// la salva nelle impostazioni locali (<c>settings.json</c>, il cui solo proprietario è
/// <see cref="SettingsStore"/>, nella cartella di <see cref="SaveLocation"/>). Le regole stanno in Sanzen.Core.
/// </summary>
public partial class Localization : Node
{
    private const string TablePath = "res://testi/testi.csv";

    /// <summary>La tabella caricata; <c>null</c> se il file non si legge (allora ogni testo si vede come chiave).</summary>
    public static TranslationTable? Table { get; private set; }

    /// <summary>La lingua in uso: <c>it</c> o <c>en</c>.</summary>
    public static string Language { get; private set; } = Languages.English;

    /// <summary>Scatta dopo ogni cambio di lingua, per chi compone testi a mano.</summary>
    public static event Action? LanguageChanged;

    /// <summary>
    /// Perché le impostazioni locali non si sono lette all'avvio (<c>settings_unreadable</c>,
    /// <c>settings_newer_version</c>…), o <c>null</c> se si sono lette: il menu lo mostra alla persona.
    /// </summary>
    public static CoreError? SettingsError { get; private set; }

    public override void _EnterTree()
    {
        var parsed = TranslationTable.Parse(FileAccess.GetFileAsString(TablePath));
        if (!parsed.IsSuccess)
        {
            GD.PrintErr($"[Sanzen] traduzioni non caricate ({TablePath}): {string.Join("; ", parsed.Errors)}");
            return;
        }

        Table = parsed.Value;
        foreach (var language in Languages.Supported)
        {
            var translation = new Translation { Locale = language };
            foreach (var (key, text) in Table.TextsOf(language))
            {
                translation.AddMessage(key, text);
            }

            TranslationServer.AddTranslation(translation);
        }

        ReloadSettings();
    }

    /// <summary>
    /// Rilegge le impostazioni locali: la lingua salvata e, se il file non si legge, il motivo in
    /// <see cref="SettingsError"/>. Si chiama all'avvio; le prove la richiamano dopo aver cambiato il file.
    /// </summary>
    public static void ReloadSettings()
    {
        if (ServerOptions.IsRequested(OS.GetCmdlineUserArgs()))
        {
            // Il server dedicato non scrive settings.json (ARCHITETTURA §8.2, SNZ-292): la lingua del sistema.
            SettingsError = null;
            Apply(Languages.Resolve(null, OS.GetLocale()));
            return;
        }

        var settings = LoadSettings();
        SettingsError = settings.IsSuccess ? null : settings.Errors[0];
        Apply(Languages.Resolve(settings.IsSuccess ? settings.Value.Language : null, OS.GetLocale()));
    }

    /// <summary>
    /// Cambia la lingua senza riavviare e, con <paramref name="persist"/>, la salva; una lingua che il
    /// gioco non ha è ignorata. Le prove la cambiano senza salvarla.
    /// </summary>
    public static void SetLanguage(string language, bool persist = true)
    {
        if (!Languages.IsSupported(language))
        {
            return;
        }

        Apply(language);
        if (!persist)
        {
            return;
        }

        // Un file delle impostazioni che non si legge non si sovrascrive: la lingua vale fino all'uscita.
        var settings = LoadSettings();
        if (settings.IsSuccess)
        {
            var saved = new SettingsStore(SaveLocation.OpenStorage()).Save(settings.Value with { Language = language });
            if (!saved.IsSuccess)
            {
                GD.PrintErr($"[Sanzen] lingua non salvata: {saved.Errors[0]}");
            }
        }
    }

    private static void Apply(string language)
    {
        Language = language;
        TranslationServer.SetLocale(language);
        LanguageChanged?.Invoke();
    }

    private static Result<LocalSettings> LoadSettings()
    {
        var settings = new SettingsStore(SaveLocation.OpenStorage()).LoadOrCreate(Guid.NewGuid);
        if (!settings.IsSuccess)
        {
            GD.PrintErr($"[Sanzen] impostazioni locali non lette: {settings.Errors[0]}");
        }

        return settings;
    }
}
