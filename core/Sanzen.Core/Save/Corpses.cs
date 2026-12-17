namespace Sanzen.Core.Save;

/// <summary>
/// La morte nella partita salvata (SNZ-42, D-05, D-22): tutto ciò che il personaggio ha addosso passa al suo corpo, nel punto della
/// morte; il livello, l'esperienza, gli altri personaggi e tutto il resto della partita non cambiano. Decide chi decide (da soli questo
/// PC, in rete l'ospite), che salva subito dopo.
/// </summary>
public static class Corpses
{
    /// <summary>I corpi della partita: nessuno in una partita mai letta né salvata dalla versione 7.</summary>
    public static IReadOnlyList<CampaignCorpse> Of(Campaign campaign)
    {
        ArgumentNullException.ThrowIfNull(campaign);
        return campaign.Corpses ?? [];
    }

    /// <summary>
    /// Il personaggio <paramref name="characterId"/> muore in <paramref name="where"/> il giorno <paramref name="gameDay"/>: un corpo nuovo,
    /// <paramref name="corpseId"/>, con tutto il suo inventario (i posti restano, vuoti) e il suo equipaggiamento (niente più indossato).
    /// Un personaggio che non c'è lascia la partita com'è.
    /// </summary>
    public static Campaign Die(Campaign campaign, Guid characterId, CharacterLocation where, int gameDay, Guid corpseId)
    {
        ArgumentNullException.ThrowIfNull(campaign);
        ArgumentNullException.ThrowIfNull(where);
        if (campaign.Characters.FirstOrDefault(character => character.CharacterId == characterId) is not { } dead)
        {
            return campaign;
        }

        var items = dead.Inventory.Select(placed => placed.Item).Concat(new[] { dead.Equipment.Weapon, dead.Equipment.Armor }.OfType<ItemStack>()).ToList();
        var stripped = dead with { Inventory = [], Equipment = CampaignEquipment.Empty };
        return campaign with
        {
            Characters = [.. campaign.Characters.Select(character => character.CharacterId == characterId ? stripped : character)],
            Corpses = [.. Of(campaign), new CampaignCorpse(corpseId, characterId, where, gameDay, items)],
        };
    }

    /// <summary>
    /// Il nemico <paramref name="enemyId"/>, della specie e dello stadio di <paramref name="enemy"/>, muore in <paramref name="where"/> il giorno
    /// <paramref name="gameDay"/> (SNZ-214): un corpo nuovo, <paramref name="corpseId"/>, con dentro il bottino <paramref name="items"/>, tirato
    /// alla sua morte. Senza bottino non resta niente da salvare: la partita è com'era.
    /// </summary>
    public static Campaign Fall(Campaign campaign, Guid enemyId, CorpseEnemy enemy, CharacterLocation where, int gameDay, Guid corpseId, IReadOnlyList<ItemStack> items)
    {
        ArgumentNullException.ThrowIfNull(campaign);
        ArgumentNullException.ThrowIfNull(enemy);
        ArgumentNullException.ThrowIfNull(where);
        ArgumentNullException.ThrowIfNull(items);
        return items.Count == 0
            ? campaign
            : campaign with { Corpses = [.. Of(campaign), new CampaignCorpse(corpseId, enemyId, where, gameDay, [.. items], enemy)] };
    }

    /// <summary>
    /// Qualcuno ha preso dal corpo <paramref name="corpseId"/> (SNZ-43): gli resta <paramref name="left"/>, e se non gli resta niente sparisce.
    /// Un corpo che non c'è lascia la partita com'è.
    /// </summary>
    public static Campaign Loot(Campaign campaign, Guid corpseId, IReadOnlyList<ItemStack> left)
    {
        ArgumentNullException.ThrowIfNull(campaign);
        ArgumentNullException.ThrowIfNull(left);
        if (!Of(campaign).Any(corpse => corpse.CorpseId == corpseId))
        {
            return campaign;
        }

        return campaign with
        {
            Corpses = [.. Of(campaign)
                .Where(corpse => corpse.CorpseId != corpseId || left.Count > 0)
                .Select(corpse => corpse.CorpseId == corpseId ? corpse with { Items = [.. left] } : corpse)],
        };
    }

    /// <summary>
    /// Il giorno <paramref name="today"/>: i corpi fuori dal dungeon morti da <paramref name="days"/> giorni o più spariscono, con ciò che
    /// portano, e quelli dei nemici da <paramref name="enemyDays"/> (SNZ-214); quelli nel dungeon restano fino al suo reset (T-041). L'esito è
    /// la partita e chi è sparito.
    /// </summary>
    public static (Campaign Campaign, IReadOnlyList<CampaignCorpse> Gone) Expire(Campaign campaign, int today, int days, int enemyDays, Func<string, bool> isDungeon)
    {
        ArgumentNullException.ThrowIfNull(campaign);
        ArgumentNullException.ThrowIfNull(isDungeon);
        var gone = Of(campaign).Where(corpse => today - corpse.GameDay >= (corpse.Enemy is null ? days : enemyDays) && !isDungeon(corpse.Location.LocationId)).ToList();
        return gone.Count == 0 ? (campaign, gone) : (campaign with { Corpses = [.. Of(campaign).Except(gone)] }, gone);
    }
}
