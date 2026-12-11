namespace Sanzen.Core.Save;

/// <summary>
/// I codici degli esiti attesi del salvataggio: stabili, la UI li traduce con la chiave
/// <c>error.&lt;codice&gt;</c> (ARCHITETTURA §9.2). Il dettaglio dell'errore, per il registro, dice il
/// file e il motivo.
/// </summary>
public static class SaveErrorCodes
{
    /// <summary>«Salvataggio non leggibile»: JSON rotto, forma sbagliata o un ID di contenuto sconosciuto.</summary>
    public const string SaveUnreadable = "save_unreadable";

    /// <summary>«Salvataggio di una versione più recente del gioco» (D-50, RNF-07).</summary>
    public const string SaveNewerVersion = "save_newer_version";

    /// <summary>Il salvataggio non si è potuto scrivere: quello precedente resta intatto.</summary>
    public const string SaveWriteFailed = "save_write_failed";

    /// <summary>Il nome della partita nuova è vuoto.</summary>
    public const string CampaignNameEmpty = "campaign_name_empty";

    /// <summary>Le impostazioni locali non sono leggibili.</summary>
    public const string SettingsUnreadable = "settings_unreadable";

    /// <summary>Le impostazioni locali vengono da una versione più recente del gioco.</summary>
    public const string SettingsNewerVersion = "settings_newer_version";

    /// <summary>Le impostazioni locali non si sono potute scrivere.</summary>
    public const string SettingsWriteFailed = "settings_write_failed";
}
