using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Parameters;

namespace Sanzen.Core.Rules.Guild;

/// <summary>
/// Gli annunci della bacheca di un giocatore per una settimana (SNZ-366, docs/BACHECA_QUEST.md §1): la bacheca è personale (D1), e i suoi annunci
/// escono dal seme del giocatore e della settimana, quindi sono gli stessi su ogni PC e a ogni lettura, e cambiano al reset settimanale. Per ogni
/// posto della bacheca (<see cref="QuestBand"/>, nell'ordine annunci, taglie, contratti) se ne scelgono quanti ne dicono i parametri
/// <c>guild.boardNotices</c>, <c>boardBounties</c> e <c>boardContracts</c>, diversi, fra quelli di <c>quest.json</c> di quel posto (meno, se il
/// catalogo ne ha meno: lo vieta la validazione all'avvio). Nessuna scelta sugli ID (E-1): un annuncio nuovo nei dati entra da sé.
/// </summary>
public static class QuestBoard
{
    private static readonly QuestBand[] Bands = [QuestBand.Notice, QuestBand.Bounty, QuestBand.Contract];

    /// <summary>Gli annunci di <paramref name="characterId"/> nella settimana <paramref name="week"/>, scelti fra <paramref name="catalog"/>.</summary>
    public static IReadOnlyList<QuestId> Draw(IEnumerable<QuestDef> catalog, GuildParameters guild, Guid characterId, long week)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(guild);
        var all = catalog.ToList();
        var random = new QuestRandom(characterId, week);
        var board = new List<QuestId>();
        foreach (var band in Bands)
        {
            // In ordine di ID, così la scelta non dipende dall'ordine del file.
            var pool = all.Where(quest => quest.Band == band).Select(quest => quest.Id).OrderBy(id => id.Value, StringComparer.Ordinal).ToList();
            var wanted = Math.Min(WantedOf(guild, band), pool.Count);
            for (var index = 0; index < wanted; index++)
            {
                var pick = index + random.Below(pool.Count - index);
                (pool[index], pool[pick]) = (pool[pick], pool[index]);
                board.Add(pool[index]);
            }
        }

        return board;
    }

    /// <summary>Quanti annunci di <paramref name="band"/> ha la bacheca di ogni giocatore.</summary>
    public static int WantedOf(GuildParameters guild, QuestBand band)
    {
        ArgumentNullException.ThrowIfNull(guild);
        return band switch
        {
            QuestBand.Notice => guild.BoardNotices,
            QuestBand.Bounty => guild.BoardBounties,
            QuestBand.Contract => guild.BoardContracts,
            _ => 0,
        };
    }
}
