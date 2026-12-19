using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Parameters;
using Sanzen.Core.Data.Registries;

namespace Sanzen.Core.Save;

/// <summary>
/// Il personaggio di ogni membro nella partita dell'ospite (T-011, RF-03, RF-04, D-42, ARCHITETTURA §6.5,
/// §6.6). Il personaggio è legato al <c>memberId</c>: l'ospite dà a ogni membro il suo, o gli chiede di
/// crearlo (con <see cref="CharacterCreation"/>) se in questa partita non ne ha; nessun membro tocca il
/// personaggio di un altro. Chi rientra ricomincia dall'ultimo punto in cui era (<see cref="Arrive"/>), e se
/// è in un dungeon è protetto per qualche secondo (<see cref="ProtectionSeconds"/>); il rapporto del client
/// (<see cref="Report"/>) aggiorna inventario ed equipaggiamento, mai livello ed esperienza, che dà l'ospite
/// (SNZ-92); chi esce è salvato dove l'ospite l'ha visto l'ultima volta
/// (<see cref="Leave"/>), in qualunque luogo.
/// </summary>
public static class MemberCharacters
{
    /// <summary>Il personaggio del membro in questa partita, o <c>null</c> se non ne ha ancora uno.</summary>
    public static CampaignCharacter? Of(Campaign campaign, Guid memberId)
    {
        ArgumentNullException.ThrowIfNull(campaign);
        return campaign.Characters.FirstOrDefault(character => character.MemberId == memberId);
    }

    /// <summary>
    /// Da dove ricomincia chi era in <paramref name="last"/>: da lì, in qualunque luogo (D-42); se quel punto non
    /// è più valido (il luogo non c'è, le coordinate non sono numeri finiti), dal campo base. È anche la conversione dei salvataggi di
    /// prima della ND-01 (D-50): chi era nella regione, o in un altro luogo uscito dal gioco, ricomincia davanti al portale della città
    /// (<see cref="WorldPlaces.Altar"/>), se c'è.
    /// </summary>
    public static CharacterLocation StartFrom(CharacterLocation last, WorldPlaces places)
    {
        ArgumentNullException.ThrowIfNull(last);
        ArgumentNullException.ThrowIfNull(places);
        if (float.IsFinite(last.X) && float.IsFinite(last.Y) && float.IsFinite(last.Z) && places.Exists(last))
        {
            return last;
        }

        return places.Altar is { } altar && places.Knows?.Invoke(last.LocationId) == false ? altar : places.BaseCamp;
    }

    /// <summary>
    /// Il membro comincia a giocare nella partita (l'ospite e chi gioca da solo come chi si unisce): il suo
    /// personaggio è nel punto di <see cref="StartFrom"/>, tutto il resto com'era.
    /// </summary>
    public static Campaign Arrive(Campaign campaign, Guid memberId, WorldPlaces places) =>
        Replace(campaign, memberId, character => character with { Location = StartFrom(character.Location, places) });

    /// <summary>Per quanti secondi chi ricomincia da <paramref name="start"/> non subisce danni: quelli del parametro in un dungeon, 0 altrove (D-42).</summary>
    public static double ProtectionSeconds(CharacterLocation start, WorldPlaces places, DungeonParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(start);
        ArgumentNullException.ThrowIfNull(places);
        ArgumentNullException.ThrowIfNull(parameters);
        return places.IsDungeon(start.LocationId) ? parameters.ReturnProtectionSeconds : 0;
    }

    /// <summary>
    /// Il rapporto del client sul personaggio del membro <paramref name="memberId"/>: rifiutato con
    /// <see cref="SaveErrorCodes.CharacterNotYours"/> se il personaggio non è suo (o non c'è), con
    /// <see cref="SaveErrorCodes.CharacterIdentityChanged"/> se cambia nome, razza, classe o job, con
    /// <see cref="SaveErrorCodes.EquipmentRefused"/> se indossa un pezzo fuori dal posto dei suoi dati o uno che la sua classe non porta
    /// (SNZ-209: decide l'ospite, e la lettura che rimetterebbe a posto non basta), con
    /// <see cref="SaveErrorCodes.SaveUnreadable"/> se il salvataggio che ne verrebbe non si rileggerebbe
    /// (un oggetto che i registri non hanno, una pila sbagliata). La posizione, il livello e l'esperienza non li
    /// prende dal rapporto: li sa l'ospite.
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

        var refused = RefusedEquipment(content, reported);
        if (refused.Count > 0)
        {
            return Result<Campaign>.Failure(refused);
        }

        var updated = Replace(campaign, memberId, character => character with
        {
            Inventory = [.. reported.Inventory],
            Equipment = reported.Equipment,
        });

        // Le regole della lettura del salvataggio valgono anche qui: ciò che l'ospite tiene si rilegge.
        var check = CampaignCodec.Read(CampaignCodec.Write(updated), content);
        return check.IsSuccess ? Result<Campaign>.Success(updated) : Result<Campaign>.Failure(check.Errors);
    }

    /// <summary>SNZ-209: ogni pezzo indossato nel posto dei suoi dati, e per la classe che lo indossa; un errore per pezzo che non lo è.</summary>
    private static List<Error> RefusedEquipment(ContentDb content, CampaignCharacter reported)
    {
        var tags = content.Classes.TryGet(reported.CharacterClass, out var characterClass) ? characterClass.Tags : [];
        var refused = new List<Error>();
        foreach (var (slot, stack) in reported.Equipment.Worn)
        {
            if (!content.Items.TryGet(stack.ItemId, out var item))
            {
                continue; // un oggetto che non c'è lo dice la lettura
            }

            var field = $"equipment.{EquipmentSlots.Name(slot)}";
            if (item.Slot != slot)
            {
                refused.Add(new Error(SaveErrorCodes.EquipmentRefused, $"{field}: '{item.Id.Value}' non si indossa in questo posto"));
            }
            else if (item.ClassTags.Count > 0 && !item.ClassTags.Any(tags.Contains))
            {
                refused.Add(new Error(SaveErrorCodes.EquipmentRefused, $"{field}: '{item.Id.Value}' non è per la classe {reported.CharacterClass.Value}"));
            }
        }

        return refused;
    }

    /// <summary>Il membro ha addosso <paramref name="inventory"/>, per ciò che l'ospite gli ha tolto o dato; tutto il resto com'era.</summary>
    public static Campaign Carry(Campaign campaign, Guid memberId, IReadOnlyList<PlacedStack> inventory)
    {
        ArgumentNullException.ThrowIfNull(inventory);
        return Replace(campaign, memberId, character => character with { Inventory = inventory });
    }

    /// <summary>
    /// Il membro esce (o cade): il suo personaggio resta com'è, nel punto <paramref name="lastSeen"/> (se
    /// l'ospite non l'ha visto, dove era), anche in un dungeon (D-42).
    /// </summary>
    public static Campaign Leave(Campaign campaign, Guid memberId, CharacterLocation? lastSeen) =>
        Replace(campaign, memberId, character => character with { Location = lastSeen ?? character.Location });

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
