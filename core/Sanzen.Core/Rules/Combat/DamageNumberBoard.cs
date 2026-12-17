namespace Sanzen.Core.Rules.Combat;

/// <summary>
/// I numeri del danno a schermo (SNZ-225), in posti fissi: niente nasce a ogni fotogramma. Ogni numero dura <c>seconds</c>. Più colpi ravvicinati
/// sullo stesso bersaglio prendono ognuno la sua corsia, la prima libera (<see cref="LaneOffset"/>); con tutte le corsie prese il più vecchio di quel
/// bersaglio lascia il posto al nuovo, così due numeri dello stesso bersaglio non stanno mai uno sull'altro. Con tutti i posti presi lo lascia il
/// più vecchio di tutti.
/// </summary>
public sealed class DamageNumberBoard
{
    private readonly ShownDamageNumber[] _numbers;
    private readonly int _lanes;
    private readonly double _seconds;

    /// <param name="capacity">Quanti numeri possono stare a schermo insieme, almeno 1.</param>
    /// <param name="lanes">Quante corsie ha ogni bersaglio, almeno 1.</param>
    /// <param name="seconds">Quanto dura un numero, più di 0.</param>
    public DamageNumberBoard(int capacity, int lanes, double seconds)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(capacity, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(lanes, 1);
        if (!double.IsFinite(seconds) || seconds <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(seconds), seconds, "La durata è più di 0 secondi.");
        }

        (_numbers, _lanes, _seconds) = (new ShownDamageNumber[capacity], lanes, seconds);
    }

    /// <summary>Quanti posti.</summary>
    public int Capacity => _numbers.Length;

    /// <summary>Quanti numeri sono a schermo.</summary>
    public int LiveCount
    {
        get
        {
            var count = 0;
            for (var slot = 0; slot < _numbers.Length; slot++)
            {
                count += _numbers[slot].IsLive ? 1 : 0;
            }

            return count;
        }
    }

    /// <summary>Il numero nel posto <paramref name="slot"/>; quello di un posto vuoto non è <see cref="ShownDamageNumber.IsLive"/>.</summary>
    public ShownDamageNumber this[int slot] => _numbers[slot];

    /// <summary>
    /// Dove sta la corsia <paramref name="lane"/> rispetto alla prima, in colonne (a destra positive) e righe (in su): la prima al centro, poi a
    /// destra e a sinistra un gradino sopra, poi di nuovo al centro, sopra a tutte, e così via.
    /// </summary>
    public static (int Column, int Row) LaneOffset(int lane)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(lane);
        var (round, place) = (lane / 3, lane % 3);
        return (place switch { 1 => 1, 2 => -1, _ => 0 }, (round * 2) + (place == 0 ? 0 : 1));
    }

    /// <summary>Mette a schermo <paramref name="number"/> sopra <paramref name="target"/>; l'esito è il posto.</summary>
    public int Add(Guid target, DamageNumber number)
    {
        var lane = FreeLane(target, out var oldestOfTarget);
        var slot = lane < 0 ? oldestOfTarget : FreeSlot();
        _numbers[slot] = new ShownDamageNumber(target, number, lane < 0 ? _numbers[oldestOfTarget].Lane : lane, 0, _seconds);
        return slot;
    }

    /// <summary>Fa passare <paramref name="seconds"/> secondi: i numeri salgono e svaniscono, e quelli finiti lasciano il posto.</summary>
    public void Advance(double seconds)
    {
        for (var slot = 0; slot < _numbers.Length; slot++)
        {
            var number = _numbers[slot];
            if (number.IsLive)
            {
                _numbers[slot] = number.Age + seconds < number.Seconds ? number with { Age = number.Age + seconds } : default;
            }
        }
    }

    /// <summary>Toglie tutti i numeri.</summary>
    public void Clear() => Array.Clear(_numbers);

    // La prima corsia libera del bersaglio, o -1 se sono tutte prese, e allora il posto del suo numero più vecchio.
    private int FreeLane(Guid target, out int oldestOfTarget)
    {
        oldestOfTarget = -1;
        var taken = 0UL;
        for (var slot = 0; slot < _numbers.Length; slot++)
        {
            var number = _numbers[slot];
            if (!number.IsLive || number.Target != target)
            {
                continue;
            }

            if (number.Lane < 64)
            {
                taken |= 1UL << number.Lane;
            }

            if (oldestOfTarget < 0 || number.Age > _numbers[oldestOfTarget].Age)
            {
                oldestOfTarget = slot;
            }
        }

        for (var lane = 0; lane < Math.Min(_lanes, 64); lane++)
        {
            if ((taken & (1UL << lane)) == 0)
            {
                return lane;
            }
        }

        return -1;
    }

    // Un posto vuoto, o quello del numero più vecchio.
    private int FreeSlot()
    {
        var oldest = 0;
        for (var slot = 0; slot < _numbers.Length; slot++)
        {
            if (!_numbers[slot].IsLive)
            {
                return slot;
            }

            if (_numbers[slot].Age > _numbers[oldest].Age)
            {
                oldest = slot;
            }
        }

        return oldest;
    }
}
