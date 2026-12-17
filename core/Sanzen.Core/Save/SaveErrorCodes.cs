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

    /// <summary>Il nome del personaggio nuovo è vuoto (T-013).</summary>
    public const string CharacterNameEmpty = "character_name_empty";

    /// <summary>Il nome del personaggio nuovo è più lungo di <see cref="CharacterName.MaxLength"/> caratteri (T-013).</summary>
    public const string CharacterNameTooLong = "character_name_too_long";

    /// <summary>Razza, classe o job del personaggio nuovo non sono nei registri (T-013).</summary>
    public const string CharacterChoiceUnknown = "character_choice_unknown";

    /// <summary>Il membro ha già il suo personaggio in questa partita: classe e job non si cambiano (T-013).</summary>
    public const string CharacterAlreadyCreated = "character_already_created";

    /// <summary>Il personaggio non è del membro che lo chiede, o non c'è in questa partita (T-011, RF-04).</summary>
    public const string CharacterNotYours = "character_not_yours";

    /// <summary>Il rapporto del client cambia nome, razza, classe o job del personaggio (T-011, T-013).</summary>
    public const string CharacterIdentityChanged = "character_identity_changed";

    /// <summary>
    /// Il rapporto del client indossa un pezzo fuori dal suo posto, o uno che la sua classe non porta (SNZ-209): decide l'ospite, e il
    /// rapporto non si tiene.
    /// </summary>
    public const string EquipmentRefused = "character_equipment_refused";

    /// <summary>Le impostazioni locali non sono leggibili.</summary>
    public const string SettingsUnreadable = "settings_unreadable";

    /// <summary>Le impostazioni locali vengono da una versione più recente del gioco.</summary>
    public const string SettingsNewerVersion = "settings_newer_version";

    /// <summary>Le impostazioni locali non si sono potute scrivere.</summary>
    public const string SettingsWriteFailed = "settings_write_failed";
}
