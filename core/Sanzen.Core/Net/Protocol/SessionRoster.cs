namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// I posti della partita ospitata (RF-02): l'ospite ne occupa uno, ogni client accolto ne prende uno
/// dal momento in cui l'ospite lo accoglie (prima ancora che il collegamento sia completo, così due
/// ingressi insieme non superano il tetto) e lo lascia quando esce o cade. Il conteggio è quello che
/// <see cref="JoinPolicy"/> confronta con <see cref="NetProtocol.MaxPlayers"/>.
/// </summary>
public sealed class SessionRoster
{
    private readonly Dictionary<int, SessionSeat> _seats = [];

    /// <summary>I giocatori della partita, ospite compreso.</summary>
    public int PlayerCount => 1 + _seats.Count;

    /// <summary>I client entrati, cioè accolti e col collegamento completo.</summary>
    public IReadOnlyList<SessionSeat> Joined => [.. _seats.Values.Where(seat => seat.Connected).OrderBy(seat => seat.PeerId)];

    /// <summary>Se il peer ha già un posto (accolto, collegato o no).</summary>
    public bool Holds(int peerId) => _seats.ContainsKey(peerId);

    /// <summary>Controlla la richiesta e, se è accolta, le riserva un posto.</summary>
    public JoinRejection? Admit(int peerId, JoinRequest? request, HostIdentity host)
    {
        if (_seats.ContainsKey(peerId))
        {
            // La stessa richiesta due volte: il posto c'è già.
            return null;
        }

        var rejection = JoinPolicy.Check(request, host, PlayerCount);
        if (rejection is null)
        {
            _seats[peerId] = new SessionSeat(peerId, request!.MemberId, request.DisplayName, false);
        }

        return rejection;
    }

    /// <summary>Il collegamento del client accolto è completo; <c>false</c> se non era accolto.</summary>
    public bool Confirm(int peerId)
    {
        if (!_seats.TryGetValue(peerId, out var seat))
        {
            return false;
        }

        _seats[peerId] = seat with { Connected = true };
        return true;
    }

    /// <summary>Il client è uscito, caduto o non ha completato l'ingresso: il posto torna libero.</summary>
    public bool Release(int peerId) => _seats.Remove(peerId);
}
