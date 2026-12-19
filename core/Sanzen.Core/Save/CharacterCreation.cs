using Sanzen.Core.Common;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Registries;

namespace Sanzen.Core.Save;

/// <summary>
/// La creazione del personaggio (T-013, RF-10, D-27, D-35, D-36): aggiunge alla partita il personaggio di
/// un membro, con razza, classe e job come ID dei registri, l'inventario vuoto e il luogo di partenza, e il
/// membro se non c'era. Un aspetto che non si può portare diventa quello di partenza, senza errori (SNZ-121). Un membro ha un personaggio solo per partita, e un personaggio non cambia classe né
/// job: qui non c'è altro modo di scriverli. Due membri possono scegliere la stessa classe e lo stesso job. Dalla SNZ-352 la classe non si sceglie:
/// è quella di partenza (<see cref="CharacterChoices.StartingClass"/>), e una sottoclasse non si accetta.
/// </summary>
public static class CharacterCreation
{
    public static Result<Campaign> Add(Campaign campaign, ContentDb content, NewCharacter character)
    {
        ArgumentNullException.ThrowIfNull(campaign);
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(character);

        var name = CharacterName.Validate(character.Name);
        if (!name.IsSuccess)
        {
            return Result<Campaign>.Failure(name.Errors);
        }

        var errors = new List<Error>();
        if (!content.Contains(character.Race))
        {
            errors.Add(Unknown("race", character.Race.Value, content.FileOf<RaceId>()));
        }

        if (!content.Classes.TryGet(character.CharacterClass, out var characterClass))
        {
            errors.Add(Unknown("characterClass", character.CharacterClass.Value, content.FileOf<ClassId>()));
        }
        else if (characterClass.Parent is not null)
        {
            // SNZ-352, RF-141: si nasce con una classe base; le sottoclassi si prendono coi punti (SNZ-346).
            errors.Add(new Error(SaveErrorCodes.CharacterChoiceUnknown, $"characterClass: '{character.CharacterClass.Value}' è una sottoclasse, non una classe base"));
        }

        if (!content.Contains(character.Job))
        {
            errors.Add(Unknown("job", character.Job.Value, content.FileOf<JobId>()));
        }

        if (campaign.Characters.Any(existing => existing.MemberId == character.Member.MemberId))
        {
            errors.Add(new Error(SaveErrorCodes.CharacterAlreadyCreated, $"il membro {character.Member.MemberId:D} ha già un personaggio in questa partita"));
        }

        if (errors.Count > 0)
        {
            return Result<Campaign>.Failure(errors);
        }

        var created = new CampaignCharacter(
            character.CharacterId,
            character.Member.MemberId,
            name.Value,
            character.Race,
            character.CharacterClass,
            character.Job,
            [],
            CampaignEquipment.Empty,
            character.Start,
            Appearances.OrStarting(content, character.Appearance));
        var members = campaign.Members.Any(member => member.MemberId == character.Member.MemberId)
            ? campaign.Members
            : [.. campaign.Members, character.Member];
        return Result<Campaign>.Success(campaign with { Members = members, Characters = [.. campaign.Characters, created] });
    }

    private static Error Unknown(string field, string id, string file) =>
        new(SaveErrorCodes.CharacterChoiceUnknown, $"{field}: '{id}' non è in {file}");
}
