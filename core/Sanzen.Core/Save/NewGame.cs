using System.Globalization;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Data.Registries;

namespace Sanzen.Core.Save;

/// <summary>
/// «Nuova partita» con la creazione del personaggio (T-008, T-013): una partita col suo nome e il primo
/// personaggio, scritta una volta sola, già completa, così in «Continua» non compare mai una partita
/// senza il personaggio di chi l'ha creata. Se qualcosa non va non si scrive niente.
/// </summary>
public static class NewGame
{
    private const string NumberMarker = "{n}";

    /// <summary>«Crea» è attivo solo coi due nomi validi e con almeno una razza, una classe e un job da scegliere.</summary>
    public static bool CanCreate(string? campaignName, string? characterName, CharacterChoices choices)
    {
        ArgumentNullException.ThrowIfNull(choices);
        return CampaignStore.IsValidName(campaignName) && CharacterName.IsValid(characterName) && choices.IsComplete;
    }

    /// <summary>
    /// «Crea» per chi entra nella partita di un altro (T-011): c'è solo il nome del personaggio, la partita
    /// esiste già.
    /// </summary>
    public static bool CanCreateCharacter(string? characterName, CharacterChoices choices)
    {
        ArgumentNullException.ThrowIfNull(choices);
        return CharacterName.IsValid(characterName) && choices.IsComplete;
    }

    /// <summary>
    /// Il nome proposto per la partita nuova (SNZ-195): il modello tradotto col numero <c>{n}</c>, dal primo che nessuna
    /// partita di questo PC porta già. Un modello senza il numero si propone così com'è.
    /// </summary>
    public static string ProposedName(string template, IEnumerable<string?> takenNames)
    {
        ArgumentNullException.ThrowIfNull(template);
        ArgumentNullException.ThrowIfNull(takenNames);
        if (!template.Contains(NumberMarker, StringComparison.Ordinal))
        {
            return NameText.Clean(template);
        }

        var taken = takenNames.Select(NameText.Clean).ToHashSet(StringComparer.OrdinalIgnoreCase);
        for (var number = 1; ; number++)
        {
            var name = NameText.Clean(TextTemplate.Fill(template, new Dictionary<string, string> { ["n"] = number.ToString(CultureInfo.InvariantCulture) }));
            if (!taken.Contains(name))
            {
                return name;
            }
        }
    }

    public static Result<Campaign> Create(
        CampaignStore store,
        ContentDb content,
        Guid campaignId,
        string campaignName,
        NewCharacter character,
        string gameVersion,
        DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(store);
        var campaign = store.New(campaignId, campaignName, gameVersion, now);
        if (!campaign.IsSuccess)
        {
            return campaign;
        }

        var withCharacter = CharacterCreation.Add(campaign.Value, content, character);
        return withCharacter.IsSuccess ? store.Save(withCharacter.Value, now) : withCharacter;
    }
}
