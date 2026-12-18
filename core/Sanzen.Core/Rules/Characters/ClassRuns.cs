using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Rules.Characters;

/// <summary>
/// Le run aperte dei personaggi in partita (SNZ-347), una per personaggio, dentro <c>GameState</c>. Una run comincia quando il personaggio è in un
/// piano del dungeon e non ne ha già una (<see cref="Begin"/>), conta piani, nemici e boss (<see cref="Count"/>) e finisce una volta sola
/// (<see cref="Close"/>). Chi muore non comincia una run nuova finché non è uscito dal dungeon (<see cref="Outside"/>): il suo corpo resta nel
/// piano fino alla rinascita. Le run vengono dal salvataggio (<see cref="Resume"/>) e ci tornano (<see cref="Of"/>). Le regole dei punti sono in
/// <see cref="ClassRunPoints"/>; quando una run comincia e finisce lo decide <c>Sim/DungeonRuns</c>.
/// </summary>
public sealed class ClassRuns
{
    private readonly Dictionary<Guid, ClassRun> _open = [];
    private readonly HashSet<Guid> _waitingExit = [];

    /// <summary>La run aperta del personaggio, o <c>null</c>.</summary>
    public ClassRun? Of(Guid characterId) => _open.TryGetValue(characterId, out var run) ? run : null;

    /// <summary>La run salvata del personaggio che entra in partita: <c>null</c> se non era in una run.</summary>
    public void Resume(Guid characterId, ClassRun? run)
    {
        _waitingExit.Remove(characterId);
        if (run is { } open)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(open.Floors, nameof(run));
            ArgumentOutOfRangeException.ThrowIfNegative(open.Kills, nameof(run));
            _open[characterId] = open;
        }
        else
        {
            _open.Remove(characterId);
        }
    }

    /// <summary>
    /// Comincia la run di <paramref name="characterId"/> con la classe <paramref name="runClass"/>; falso se ne ha già una (chi rientra continua
    /// la sua) o se è morto e non è ancora uscito dal dungeon.
    /// </summary>
    public bool Begin(Guid characterId, ClassId runClass)
    {
        if (_open.ContainsKey(characterId) || _waitingExit.Contains(characterId))
        {
            return false;
        }

        _open[characterId] = ClassRun.Begin(runClass);
        return true;
    }

    /// <summary>Conta nella run aperta di <paramref name="characterId"/>, se ce n'è una: piani nuovi, nemici abbattuti, il boss.</summary>
    public void Count(Guid characterId, int floors = 0, int kills = 0, bool boss = false)
    {
        if (_open.TryGetValue(characterId, out var run))
        {
            _open[characterId] = run with
            {
                Floors = (int)Math.Min((long)run.Floors + floors, int.MaxValue),
                Kills = (int)Math.Min((long)run.Kills + kills, int.MaxValue),
                Boss = run.Boss || boss,
            };
        }
    }

    /// <summary>
    /// Chiude la run di <paramref name="characterId"/> e la restituisce; <c>null</c> se non ne aveva una. Con <paramref name="untilOutside"/> (la
    /// morte) una run nuova non comincia finché il personaggio non è fuori dal dungeon.
    /// </summary>
    public ClassRun? Close(Guid characterId, bool untilOutside)
    {
        if (!_open.Remove(characterId, out var run))
        {
            return null;
        }

        if (untilOutside)
        {
            _waitingExit.Add(characterId);
        }

        return run;
    }

    /// <summary>Il personaggio è fuori dal dungeon: da ora, rientrando, comincia una run nuova.</summary>
    public void Outside(Guid characterId) => _waitingExit.Remove(characterId);
}
