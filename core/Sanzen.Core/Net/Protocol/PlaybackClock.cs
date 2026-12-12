namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// L'istante da mostrare degli stati di chi li manda (T-010, ARCHITETTURA §6.3): l'orologio di chi manda,
/// stimato da questo PC, meno <see cref="NetTiming.InterpolationDelayMsec"/>. La distanza fra i due
/// orologi è quella del campione arrivato più in fretta (il ritardo di rete più piccolo visto): un
/// campione in ritardo non fa tornare indietro ciò che si mostra, uno più svelto lo porta avanti. La
/// stima vale per due finestre di <see cref="WindowMsec"/> (quella in corso e la precedente), così segue
/// anche la deriva fra gli orologi di due PC in una partita lunga.
/// </summary>
public sealed class PlaybackClock
{
    /// <summary>La finestra della stima: si tiene il migliore della finestra in corso e della precedente.</summary>
    public const long WindowMsec = 5000;

    private long? _current;
    private long? _previous;
    private long _windowStart;

    /// <summary>Un campione con l'istante <paramref name="remoteStamp"/> è arrivato all'istante locale <paramref name="localNow"/>.</summary>
    public void Observe(long remoteStamp, long localNow)
    {
        var offset = remoteStamp - localNow;
        if (_current is null)
        {
            _current = offset;
            _windowStart = localNow;
            return;
        }

        if (localNow - _windowStart >= WindowMsec)
        {
            _previous = _current;
            _current = offset;
            _windowStart = localNow;
            return;
        }

        if (offset > _current)
        {
            _current = offset;
        }
    }

    /// <summary>L'istante da mostrare, sull'orologio di chi manda; <c>null</c> finché non è arrivato niente.</summary>
    public long? RenderStamp(long localNow)
    {
        if (_current is not { } current)
        {
            return null;
        }

        var offset = _previous is { } previous && previous > current ? previous : current;
        return localNow + offset - NetTiming.InterpolationDelayMsec;
    }
}
