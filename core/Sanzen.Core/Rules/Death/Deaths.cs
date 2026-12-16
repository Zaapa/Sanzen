using Sanzen.Core.Events;

namespace Sanzen.Core.Rules.Death;

/// <summary>
/// Chi è morto e aspetta di rinascere (SNZ-42, D-05): dalla morte (<see cref="PlayerKilled"/>) passano i secondi del parametro, poi
/// <see cref="RespawnDue"/>, una volta sola. Lo stato è solo di chi decide; non si salva, perché chi esce da morto rientra già rinato
/// (ARCHITETTURA §6.5). Chi muore di nuovo mentre aspetta non ricomincia a contare.
/// </summary>
public sealed class Deaths
{
    private readonly Dictionary<Guid, double> _left = [];
    private readonly List<Guid> _due = [];

    /// <summary>Quanti aspettano.</summary>
    public int Count => _left.Count;

    /// <summary>Il personaggio <paramref name="characterId"/> è morto: rinasce fra <paramref name="seconds"/> secondi.</summary>
    public void Die(Guid characterId, double seconds) => _left.TryAdd(characterId, Math.Max(0, seconds));

    /// <summary>Se il personaggio è morto e aspetta di rinascere.</summary>
    public bool IsWaiting(Guid characterId) => _left.ContainsKey(characterId);

    /// <summary>Quanti secondi mancano alla rinascita, o <c>null</c> se non è morto.</summary>
    public double? SecondsLeft(Guid characterId) => _left.TryGetValue(characterId, out var left) ? left : null;

    /// <summary>Il personaggio non c'è più (è uscito): non aspetta più niente, e rientrando è già rinato.</summary>
    public void Forget(Guid characterId) => _left.Remove(characterId);

    /// <summary>Passano <paramref name="seconds"/> secondi: per chi ha finito di aspettare, <see cref="RespawnDue"/>.</summary>
    public void Step(double seconds, Action<IDomainEvent> publish)
    {
        ArgumentNullException.ThrowIfNull(publish);
        if (_left.Count == 0)
        {
            return;
        }

        _due.Clear();
        foreach (var (characterId, left) in _left)
        {
            if (left - seconds <= 0)
            {
                _due.Add(characterId);
            }
        }

        foreach (var characterId in _left.Keys.ToList())
        {
            _left[characterId] -= seconds;
        }

        foreach (var characterId in _due)
        {
            _left.Remove(characterId);
            publish(new RespawnDue(characterId));
        }
    }
}
