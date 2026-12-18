namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// I posti della partita ospitata (RF-02): l'ospite ne occupa uno, ogni client accolto ne prende uno
/// dal momento in cui l'ospite lo accoglie (prima ancora che il collegamento sia completo, così due
/// ingressi insieme non superano il tetto) e lo lascia quando esce o cade. Il conteggio è quello che
/// <see cref="JoinPolicy"/> confronta con <see cref="NetProtocol.MaxPlayers"/>. Dalla T-011 un membro
/// (<c>memberId</c>) occupa un posto solo: chi si presenta con l'identità di un membro già dentro, l'ospite
/// compreso, trova «Questo membro è già in partita» e non prende il suo personaggio (RF-04).
/// </summary>
public sealed class SessionRoster(Guid hostMemberId = default)
{
    private readonly Dictionary<int, SessionSeat> _seats = [];
    private readonly Guid _hostMemberId = hostMemberId;
    private IReadOnlyList<SessionSeat>? _joined;

    /// <summary>Il membro dell'ospite: nessun client entra con la sua identità.</summary>
    public Guid HostMemberId => _hostMemberId;

    /// <summary>I giocatori della partita, ospite compreso.</summary>
    public int PlayerCount => 1 + _seats.Count;

    /// <summary>
    /// I client entrati, cioè accolti e col collegamento completo. L'elenco si rifà solo quando un posto cambia: l'ospite lo legge
    /// a ogni passo di fisica, e costruirlo ogni volta allocava a ogni passo (SNZ-296).
    /// </summary>
    public IReadOnlyList<SessionSeat> Joined => _joined ??= [.. _seats.Values.Where(seat => seat.Connected).OrderBy(seat => seat.PeerId)];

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

        // T-011, RF-04: un membro gioca da un posto solo, così nessuno prende il personaggio di chi è dentro.
        if (rejection is null && IsPresent(request!.MemberId))
        {
            rejection = JoinRejection.MemberInGame;
        }

        if (rejection is null)
        {
            _seats[peerId] = new SessionSeat(peerId, request!.MemberId, request.DisplayName, false, request.DebugCommands);
        }

        return rejection;
    }

    /// <summary>Il posto del peer, accolto o collegato; <c>null</c> se non ne ha.</summary>
    public SessionSeat? SeatOf(int peerId) => _seats.GetValueOrDefault(peerId);

    /// <summary>Il collegamento del client accolto è completo; <c>false</c> se non era accolto.</summary>
    public bool Confirm(int peerId)
    {
        if (!_seats.TryGetValue(peerId, out var seat))
        {
            return false;
        }

        _seats[peerId] = seat with { Connected = true };
        _joined = null;
        return true;
    }

    /// <summary>Se il membro è già in partita: l'ospite, o un client accolto (collegato o no).</summary>
    public bool IsPresent(Guid memberId) =>
        (_hostMemberId != Guid.Empty && memberId == _hostMemberId) || _seats.Values.Any(seat => seat.MemberId == memberId);

    /// <summary>Il client è uscito, caduto o non ha completato l'ingresso: il posto torna libero.</summary>
    public bool Release(int peerId)
    {
        _joined = null;
        return _seats.Remove(peerId);
    }
}
