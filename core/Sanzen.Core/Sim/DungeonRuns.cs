using System.Numerics;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Events;
using Sanzen.Core.Rules.Characters;

namespace Sanzen.Core.Sim;

/// <summary>
/// Le run nel dungeon e i loro punti di classe (SNZ-347, D-90, RF-138). Chi decide dice, per ogni personaggio presente e dopo averne detto il posto
/// (<see cref="CharacterProgression.MoveTo"/>), con quale classe gioca (<see cref="Follow"/>): in un piano del dungeon, senza una run aperta, la
/// run comincia con quella classe; fuori dal dungeon, con una run aperta, la run finisce con l'uscita (dall'ingresso del piano 1, dopo il boss o
/// con l'estrazione: tutte portano fuori). La morte la chiude subito (<see cref="OnPlayerKilled"/>), come il reset che divora chi è dentro
/// (<see cref="End"/>). Nel frattempo la run conta i piani raggiunti dalla scala (<see cref="FloorReached"/>), i nemici abbattuti nel piano da chi
/// era vicino, entro <c>progression.shareRadius</c> (<see cref="EnemyKilledOnFloor"/>), e il boss vinto (<see cref="BossDefeated"/>).
/// <para>La fine pubblica <see cref="ClassRunEnded"/> coi punti di <see cref="ClassRunPoints"/>, una volta sola: la run si chiude prima. Chi esce
/// dalla partita a metà run non è più seguito e la ritrova rientrando (<see cref="ClassRuns.Resume"/>). Sta in Sim perché unisce i piani del
/// dungeon (<c>Rules/Dungeon</c>, come <see cref="DungeonDeeds"/>) e la crescita dei personaggi (<c>Rules/Characters</c>). Solo chi decide la usa:
/// le run non viaggiano in rete.</para>
/// </summary>
public sealed class DungeonRuns
{
    private readonly ContentDb _content;
    private readonly CharacterProgression _progression;
    private readonly ClassRuns _runs;
    private readonly Action<IDomainEvent> _publish;

    public DungeonRuns(ContentDb content, CharacterProgression progression, ClassRuns runs, Action<IDomainEvent> publish)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(progression);
        ArgumentNullException.ThrowIfNull(runs);
        ArgumentNullException.ThrowIfNull(publish);
        (_content, _progression, _runs, _publish) = (content, progression, runs, publish);
    }

    /// <summary>
    /// Il personaggio presente <paramref name="characterId"/> gioca con la classe <paramref name="runClass"/> nel posto che il gioco ha appena detto:
    /// in un piano del dungeon la sua run comincia, se non ne ha una; fuori la sua run, se ne ha una, finisce con l'uscita. Senza un posto, niente.
    /// </summary>
    public void Follow(Guid characterId, ClassId runClass)
    {
        if (_progression.PlaceOf(characterId) is not { } at)
        {
            return;
        }

        if (DungeonDeeds.FloorOf(_content, at.LocationId) is not null)
        {
            _runs.Begin(characterId, runClass);
            return;
        }

        _runs.Outside(characterId);
        End(characterId, RunEnding.Exit);
    }

    /// <summary>
    /// La run di <paramref name="characterId"/> finisce come dice <paramref name="ending"/>: si chiude, e <see cref="ClassRunEnded"/> dice i punti
    /// della sua classe. Torna l'evento, o <c>null</c> se il personaggio non era in una run.
    /// </summary>
    public ClassRunEnded? End(Guid characterId, RunEnding ending)
    {
        if (_runs.Close(characterId, ending != RunEnding.Exit) is not { } run)
        {
            return null;
        }

        var ended = new ClassRunEnded(characterId, run.Class, ClassRunPoints.Of(run, ending, _content.Parameters.ClassPoints), ending);
        _publish(ended);
        return ended;
    }

    /// <summary>Un personaggio è morto: se era in una run, la run finisce con la morte.</summary>
    public void OnPlayerKilled(PlayerKilled kill)
    {
        ArgumentNullException.ThrowIfNull(kill);
        End(kill.CharacterId, RunEnding.Death);
    }

    /// <summary>Chi scende dalla scala al piano dopo ha un piano nuovo nella sua run.</summary>
    public void OnFloorReached(FloorReached reached)
    {
        ArgumentNullException.ThrowIfNull(reached);
        foreach (var characterId in reached.Present)
        {
            _runs.Count(characterId, floors: 1);
        }
    }

    /// <summary>Un nemico abbattuto nel piano conta nella run di chi c'era ed era vicino, entro <c>progression.shareRadius</c>.</summary>
    public void OnEnemyKilledOnFloor(EnemyKilledOnFloor kill)
    {
        ArgumentNullException.ThrowIfNull(kill);
        var radius = _content.Parameters.Progression.ShareRadius;
        foreach (var characterId in kill.Present)
        {
            if (_progression.PlaceOf(characterId) is { } place && string.Equals(place.LocationId, kill.LocationId, StringComparison.Ordinal)
                && Vector3.Distance(place.Position, kill.Position) <= radius)
            {
                _runs.Count(characterId, kills: 1);
            }
        }
    }

    /// <summary>Il boss vinto conta nella run di chi era nel piano.</summary>
    public void OnBossDefeated(BossDefeated defeated)
    {
        ArgumentNullException.ThrowIfNull(defeated);
        foreach (var characterId in defeated.Present)
        {
            _runs.Count(characterId, boss: true);
        }
    }
}
