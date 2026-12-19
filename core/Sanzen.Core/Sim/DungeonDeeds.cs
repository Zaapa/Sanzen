using Sanzen.Core.Data.Registries;
using Sanzen.Core.Events;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Rules.Dungeon;

namespace Sanzen.Core.Sim;

/// <summary>
/// Le gesta del dungeon che le quest ascoltano (SNZ-365, BACHECA_QUEST §7 Q-2): un nemico ucciso in un piano (<see cref="EnemyKilledOnFloor"/>),
/// un boss vinto, che nell'ultimo piano completa il dungeon (<see cref="BossDefeated"/>), e un piano raggiunto dalla scala (<see cref="FloorReached"/>).
/// Ognuna dice il piano e chi era nel piano, per il conto del gruppo (§1, «Col gruppo»): i personaggi il cui ultimo posto detto dal gioco
/// (<see cref="CharacterProgression.PlaceOf"/>) è quel piano, nell'ordine in cui sono entrati in partita.
/// <para>Il piano di un luogo lo dice il bioma che lo ha fra i suoi (<see cref="DungeonFloors.FloorOf"/>); fuori dal dungeon non c'è gesta. Sta in
/// Sim perché unisce i piani (<c>Rules/Dungeon</c>) e i posti dei personaggi (<c>Rules/Characters</c>), come <see cref="ChestFill"/>. Solo chi
/// decide la usa: le gesta non viaggiano in rete.</para>
/// </summary>
public sealed class DungeonDeeds
{
    private readonly ContentDb _content;
    private readonly CharacterProgression _progression;
    private readonly Action<IDomainEvent> _publish;

    public DungeonDeeds(ContentDb content, CharacterProgression progression, Action<IDomainEvent> publish)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(progression);
        ArgumentNullException.ThrowIfNull(publish);
        (_content, _progression, _publish) = (content, progression, publish);
    }

    /// <summary>
    /// Un nemico ucciso (sottoscritto in <see cref="SimulationBuilder"/>): in un piano del dungeon è un <see cref="EnemyKilledOnFloor"/> e, se il suo
    /// stadio è di rango boss (<see cref="EnemyKilled.IsBoss"/>), anche un <see cref="BossDefeated"/>. Fuori dal dungeon niente.
    /// </summary>
    public void OnEnemyKilled(EnemyKilled kill)
    {
        ArgumentNullException.ThrowIfNull(kill);
        if (FloorOf(kill.LocationId) is not { } at)
        {
            return;
        }

        var present = PresentOn(kill.LocationId);
        _publish(new EnemyKilledOnFloor(kill.LocationId, at.Floor, kill.Species, kill.Stage, present) { EnemyId = kill.EnemyId, KillerId = kill.KillerId, Position = kill.Position });
        if (kill.IsBoss)
        {
            _publish(new BossDefeated(kill.LocationId, at.Floor, kill.Species, kill.Stage, present)
            {
                ClearsDungeon = at.Floors.IsLast(at.Floor),
                EnemyId = kill.EnemyId,
                KillerId = kill.KillerId,
            });
        }
    }

    /// <summary>
    /// Chi decide usa la discesa del piano <paramref name="from"/> verso <paramref name="to"/>: se <paramref name="to"/> è il piano dopo, dello stesso
    /// dungeon, è un <see cref="FloorReached"/> per chi era in <paramref name="from"/>, e torna vero. Se no niente, e torna falso.
    /// </summary>
    public bool Descend(string from, string to)
    {
        ArgumentNullException.ThrowIfNull(from);
        ArgumentNullException.ThrowIfNull(to);
        if (FloorOf(from) is not { } left || left.Floors.FloorOf(to) is not { } floor || left.Floors.After(left.Floor) != floor)
        {
            return false;
        }

        _publish(new FloorReached(to, floor, PresentOn(from)));
        return true;
    }

    /// <summary>
    /// Chi decide estrae <paramref name="characterId"/> dalla stanza di riposo del piano <paramref name="place"/> (SNZ-171): è un <see cref="FloorExtracted"/>,
    /// il suo punto di rientro (DG-19), e torna vero. Fuori dal dungeon niente, e torna falso.
    /// </summary>
    public bool Extract(Guid characterId, string place)
    {
        ArgumentNullException.ThrowIfNull(place);
        if (FloorOf(place) is not { } at)
        {
            return false;
        }

        _publish(new FloorExtracted(characterId, place, at.Floor));
        return true;
    }

    // Il piano del luogo, coi piani del bioma che lo ha fra i suoi; null fuori dal dungeon.
    private (DungeonFloors Floors, int Floor)? FloorOf(string place) => FloorOf(_content, place);

    /// <summary>Il piano del luogo <paramref name="place"/>, coi piani del bioma che lo ha fra i suoi; <c>null</c> fuori dal dungeon.</summary>
    internal static (DungeonFloors Floors, int Floor)? FloorOf(ContentDb content, string place)
    {
        foreach (var biome in content.Biomes.All)
        {
            var floors = new DungeonFloors(biome);
            if (floors.FloorOf(place) is { } floor)
            {
                return (floors, floor);
            }
        }

        return null;
    }

    // Chi è nel luogo, secondo l'ultimo posto detto dal gioco, nell'ordine in cui è entrato in partita.
    private List<Guid> PresentOn(string place) =>
        [.. _progression.Characters.Where(character => _progression.PlaceOf(character) is { } at && string.Equals(at.LocationId, place, StringComparison.Ordinal))];
}
