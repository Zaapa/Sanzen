using Sanzen.Core.Common;
using Sanzen.Core.Data.Registries;

namespace Sanzen.Core.Save;

/// <summary>
/// Il personaggio di ogni membro nella partita dell'ospite (T-011, RF-03, RF-04, D-42, ARCHITETTURA §6.5,
/// §6.6). Il personaggio è legato al <c>memberId</c>: l'ospite dà a ogni membro il suo, o gli chiede di
/// crearlo (con <see cref="CharacterCreation"/>) se in questa partita non ne ha; nessun membro tocca il
/// personaggio di un altro. Chi entra compare al campo base (<see cref="Arrive"/>); il rapporto del client
/// (<see cref="Report"/>) aggiorna livello, esperienza, inventario ed equipaggiamento, che il client gioca da
/// sé finché il combattimento in rete non c'è; chi esce è salvato dove l'ospite l'ha visto l'ultima volta
/// (<see cref="Leave"/>), o al campo base con ciò che ha addosso se era in un dungeon (D-42).
/// </summary>
public static class MemberCharacters
{
    /// <summary>Il personaggio del membro in questa partita, o <c>null</c> se non ne ha ancora uno.</summary>
    public static CampaignCharacter? Of(Campaign campaign, Guid memberId)
    {
        ArgumentNullException.ThrowIfNull(campaign);
        return campaign.Characters.FirstOrDefault(character => character.MemberId == memberId);
    }

    /// <summary>Il membro entra nella partita: il suo personaggio compare al campo base, tutto il resto com'era.</summary>
    public static Campaign Arrive(Campaign campaign, Guid memberId, CharacterLocation baseCamp)
    {
        ArgumentNullException.ThrowIfNull(baseCamp);
        return Replace(campaign, memberId, character => character with { Location = baseCamp });
    }

    /// <summary>
    /// Il rapporto del client sul personaggio del membro <paramref name="memberId"/>: rifiutato con
    /// <see cref="SaveErrorCodes.CharacterNotYours"/> se il personaggio non è suo (o non c'è), con
    /// <see cref="SaveErrorCodes.CharacterIdentityChanged"/> se cambia nome, razza, classe o job, con
    /// <see cref="SaveErrorCodes.SaveUnreadable"/> se il salvataggio che ne verrebbe non si rileggerebbe
    /// (un oggetto che i registri non hanno, una pila sbagliata, un livello sotto 1). La posizione non la
    /// prende dal rapporto: la sa l'ospite.
    /// </summary>
    public static Result<Campaign> Report(Campaign campaign, ContentDb content, Guid memberId, CampaignCharacter reported)
    {
        ArgumentNullException.ThrowIfNull(campaign);
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(reported);
        var own = Of(campaign, memberId);
        if (own is null || own.CharacterId != reported.CharacterId)
        {
            return Result<Campaign>.Failure([new Error(SaveErrorCodes.CharacterNotYours,
                $"il personaggio {reported.CharacterId:D} non è del membro {memberId:D}")]);
        }

        if (reported.MemberId != own.MemberId || reported.Name != own.Name || reported.Race != own.Race
            || reported.CharacterClass != own.CharacterClass || reported.Job != own.Job)
        {
            return Result<Campaign>.Failure([new Error(SaveErrorCodes.CharacterIdentityChanged,
                $"il rapporto sul personaggio {own.CharacterId:D} cambia nome, razza, classe o job")]);
        }

        var updated = Replace(campaign, memberId, character => character with
        {
            Inventory = [.. reported.Inventory],
            Equipment = reported.Equipment,
            Level = reported.Level,
            Experience = reported.Experience,
        });

        // Le regole della lettura del salvataggio valgono anche qui: ciò che l'ospite tiene si rilegge.
        var check = CampaignCodec.Read(CampaignCodec.Write(updated), content);
        return check.IsSuccess ? Result<Campaign>.Success(updated) : Result<Campaign>.Failure(check.Errors);
    }

    /// <summary>Il membro ha addosso <paramref name="inventory"/>, per ciò che l'ospite gli ha tolto o dato; tutto il resto com'era.</summary>
    public static Campaign Carry(Campaign campaign, Guid memberId, IReadOnlyList<ItemStack?> inventory)
    {
        ArgumentNullException.ThrowIfNull(inventory);
        return Replace(campaign, memberId, character => character with { Inventory = inventory });
    }

    /// <summary>
    /// Il membro esce (o cade): il suo personaggio resta com'è, nel punto <paramref name="lastSeen"/> (se
    /// l'ospite non l'ha visto, dove era); se quel luogo è un dungeon (<paramref name="isDungeon"/>), al campo
    /// base con ciò che ha addosso (D-42).
    /// </summary>
    public static Campaign Leave(Campaign campaign, Guid memberId, CharacterLocation? lastSeen, Func<string, bool> isDungeon, CharacterLocation baseCamp)
    {
        ArgumentNullException.ThrowIfNull(isDungeon);
        ArgumentNullException.ThrowIfNull(baseCamp);
        return Replace(campaign, memberId, character =>
        {
            var where = lastSeen ?? character.Location;
            return character with { Location = isDungeon(where.LocationId) ? baseCamp : where };
        });
    }

    private static Campaign Replace(Campaign campaign, Guid memberId, Func<CampaignCharacter, CampaignCharacter> change)
    {
        ArgumentNullException.ThrowIfNull(campaign);
        if (Of(campaign, memberId) is null)
        {
            return campaign;
        }

        var characters = campaign.Characters.Select(character => character.MemberId == memberId ? change(character) : character).ToList();
        return characters.SequenceEqual(campaign.Characters) ? campaign : campaign with { Characters = characters };
    }
}
