using Sanzen.Core.Common;

namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Gli stati di un'entità mobile, in ordine di istante (T-010, ARCHITETTURA §6.3). Chi li riceve li
/// mostra con <see cref="Sample"/> un po' indietro nel tempo, interpolando fra i due campioni intorno
/// all'istante (l'imbardata per la via corta, il corpo basso o in piedi, lo slancio e il salto, come nel primo dei due; un dash, veloce com'è, già da dove comincia); prima del primo e dopo l'ultimo vale il più vicino, senza
/// indovinare il futuro. Uno stato vecchio, ripetuto o fuori ordine si scarta, uno con numeri non finiti
/// anche; si tiene solo il passato di <see cref="NetTiming.HistoryMsec"/>. L'ospite ci tiene gli stati che
/// manda, così una prova può controllare che ciò che ha un client sia proprio ciò che l'ospite ha deciso.
/// </summary>
public sealed class InterpolationBuffer
{
    /// <summary>Oltre quanti metri fra due stati non si è camminato ma viaggiato (SNZ-24): in mezzo non c'è niente da mostrare.</summary>
    public const float TravelDistance = 100f;

    private readonly List<BodyState> _states = [];

    /// <summary>L'ultimo stato ricevuto, o <c>null</c> se non ne è arrivato nessuno.</summary>
    public BodyState? Latest => _states.Count == 0 ? null : _states[^1];

    public int Count => _states.Count;

    /// <summary>Aggiunge uno stato; restituisce <c>false</c> (e lo scarta) se è vecchio, ripetuto o non finito.</summary>
    public bool Add(BodyState state)
    {
        if (!state.IsFinite || (_states.Count > 0 && state.Stamp <= _states[^1].Stamp))
        {
            return false;
        }

        _states.Add(state);
        var oldest = state.Stamp - NetTiming.HistoryMsec;
        var drop = 0;
        while (drop < _states.Count - 1 && _states[drop].Stamp < oldest)
        {
            drop++;
        }

        _states.RemoveRange(0, drop);
        return true;
    }

    /// <summary>Lo stato da mostrare all'istante <paramref name="stamp"/>, o <c>null</c> se non c'è niente.</summary>
    public BodyState? Sample(long stamp)
    {
        if (_states.Count == 0)
        {
            return null;
        }

        if (stamp <= _states[0].Stamp)
        {
            return _states[0];
        }

        if (stamp >= _states[^1].Stamp)
        {
            return _states[^1];
        }

        var after = FirstAfter(stamp);
        var a = _states[after - 1];
        var b = _states[after];
        if (a.DistanceTo(b) > TravelDistance)
        {
            return a;
        }

        var t = (float)(stamp - a.Stamp) / (b.Stamp - a.Stamp);
        return new BodyState(
            stamp,
            Lerp(a.X, b.X, t),
            Lerp(a.Y, b.Y, t),
            Lerp(a.Z, b.Z, t),
            LerpAngle(a.Yaw, b.Yaw, t),
            a.IsLow,
            b.Impulse == ImpulseKind.Dash ? b.Impulse : a.Impulse,
            a.IsAirborne,
            a.Jumps,
            a.IsDrawn,
            a.IsGuarding,
            a.IsReadingMap);
    }

    /// <summary>L'ultimo stato ricevuto con istante non dopo <paramref name="stamp"/>.</summary>
    public BodyState? LatestAtOrBefore(long stamp)
    {
        var after = FirstAfter(stamp);
        return after == 0 ? null : _states[after - 1];
    }

    /// <summary>Lo stato con proprio quell'istante, se è fra quelli tenuti.</summary>
    public bool TryGetExact(long stamp, out BodyState state)
    {
        var after = FirstAfter(stamp);
        if (after > 0 && _states[after - 1].Stamp == stamp)
        {
            state = _states[after - 1];
            return true;
        }

        state = default;
        return false;
    }

    // L'indice del primo stato con istante dopo stamp (Count se nessuno).
    private int FirstAfter(long stamp)
    {
        int low = 0, high = _states.Count;
        while (low < high)
        {
            var middle = (low + high) / 2;
            if (_states[middle].Stamp <= stamp)
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        return low;
    }

    private static float Lerp(float a, float b, float t) => a + ((b - a) * t);

    private static float LerpAngle(float a, float b, float t)
    {
        var difference = (b - a) % MathF.Tau;
        var shortest = ((2 * difference) % MathF.Tau) - difference;
        return a + (shortest * t);
    }
}
