namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Il controllo dell'ospite sul movimento di un client (T-010, ARCHITETTURA §6.1, A-04). Il client muove
/// il proprio personaggio e manda posizione e direzione con l'istante del suo orologio; l'ospite tiene
/// l'ultima posizione buona e accetta uno stato nuovo se la distanza è plausibile per la velocità massima
/// (quella di <c>Movement.Velocity</c>, cioè il parametro <c>player.moveSpeed</c>) nel tempo passato, con
/// un margine per il ritmo d'invio.
/// <para>Il tempo passato è quello dichiarato dal client, ma non può correre più dell'orologio
/// dell'ospite: dal primo stato dell'epoca (l'ancora), il tempo del client non supera quello misurato
/// dall'ospite fra gli arrivi più <see cref="ClockMarginMsec"/> (il ritardo e il raggruppamento dei
/// pacchetti, che fanno arrivare tardi o insieme, ma mai prima) e <see cref="ClockRateTolerance"/> (la
/// deriva fra gli orologi di due PC). Un istante falsificato in avanti, o un orologio che corre più
/// veloce, non compra distanza: lo stato non passa.</para>
/// <para>Uno stato non plausibile non passa: l'epoca si alza e il client torna all'ultima posizione buona;
/// gli stati dell'epoca vecchia, partiti prima che la correzione arrivasse, si scartano in silenzio, come
/// quelli vecchi o fuori ordine. Il primo stato di un'epoca si confronta con l'ultima posizione buona
/// senza tempo, col solo margine fisso, e diventa l'ancora.</para>
/// </summary>
public sealed class MoveAuthority(BodyState start, float maxSpeed)
{
    /// <summary>Il margine sulla velocità: il ritmo d'invio e l'orologio del client non sono esatti.</summary>
    public const float SpeedTolerance = 0.25f;

    /// <summary>Il margine fisso sulla distanza, in metri (anche il primo passo di un'epoca).</summary>
    public const float DistanceSlack = 0.5f;

    /// <summary>Quanto il tempo del client può superare quello misurato dall'ospite (ritardi variabili di rete).</summary>
    public const long ClockMarginMsec = 250;

    /// <summary>Quanto più veloce dell'ospite può andare l'orologio del client (deriva fra due PC: 1 ms ogni secondo).</summary>
    public const double ClockRateTolerance = 0.001;

    private bool _hasClientStamp;
    private long _anchorStamp;
    private long _anchorHost;

    /// <summary>L'ultima posizione buona: dove l'ospite e gli altri vedono il personaggio.</summary>
    public BodyState LastGood { get; private set; } = start;

    /// <summary>Il numero di correzioni mandate; il client lo rimanda con ogni stato.</summary>
    public int Epoch { get; private set; }

    /// <summary>
    /// Uno stato del client dell'epoca <paramref name="epoch"/>, arrivato sull'ospite all'istante
    /// <paramref name="hostNow"/> (millisecondi dell'orologio dell'ospite).
    /// </summary>
    public MoveVerdict Submit(int epoch, BodyState state, long hostNow)
    {
        if (epoch != Epoch || (_hasClientStamp && state.Stamp <= LastGood.Stamp))
        {
            return MoveVerdict.Stale;
        }

        var elapsedSec = _hasClientStamp ? (state.Stamp - LastGood.Stamp) / 1000f : 0f;
        var allowed = (maxSpeed * elapsedSec * (1f + SpeedTolerance)) + DistanceSlack;
        if (!state.IsFinite || LastGood.DistanceTo(state) > allowed || (_hasClientStamp && RunsAhead(state.Stamp, hostNow)))
        {
            Epoch++;
            _hasClientStamp = false;
            return MoveVerdict.Rejected;
        }

        if (!_hasClientStamp)
        {
            _anchorStamp = state.Stamp;
            _anchorHost = hostNow;
        }

        LastGood = state;
        _hasClientStamp = true;
        return MoveVerdict.Accepted;
    }

    // Il tempo del client dall'ancora supera quello dell'ospite oltre i margini.
    private bool RunsAhead(long stamp, long hostNow)
    {
        var clientElapsed = stamp - _anchorStamp;
        var hostElapsed = Math.Max(0, hostNow - _anchorHost);
        return clientElapsed > (hostElapsed * (1 + ClockRateTolerance)) + ClockMarginMsec;
    }
}
