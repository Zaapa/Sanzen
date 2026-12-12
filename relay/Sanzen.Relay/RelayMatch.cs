using System.Net;

namespace Sanzen.Relay;

/// <summary>Una partita aperta sul relay: chi la ospita, i suoi legami e il traffico contato per verso.</summary>
internal sealed class RelayMatch(uint id, ulong secret, ulong hostToken, IPAddress hostAddress, long now)
{
    public uint Id { get; } = id;

    public ulong Secret { get; } = secret;

    public ulong HostToken { get; } = hostToken;

    /// <summary>L'IP da cui l'ospite ha aperto la partita (il limite di partite per indirizzo).</summary>
    public IPAddress HostAddress { get; } = hostAddress;

    public long OpenedAt { get; } = now;

    /// <summary>L'ultimo traffico dall'ospite (controllo o inoltro): l'inattività si conta da qui.</summary>
    public long LastHostActivity { get; set; } = now;

    public List<RelayLink> Links { get; } = [];

    /// <summary>
    /// Gli indirizzi dei client il cui <c>JOIN</c> è stato rifiutato da poco per partita al completo, con
    /// l'istante: la risposta all'<c>ASK</c> (SNZ-74).
    /// </summary>
    public Dictionary<IPAddress, long> FullRefusals { get; } = [];

    /// <summary>I client che sono stati legati almeno una volta (riga di chiusura).</summary>
    public int ClientsBound { get; set; }

    public long BytesUp { get; set; }

    public long PacketsUp { get; set; }

    public long BytesDown { get; set; }

    public long PacketsDown { get; set; }

    /// <summary>La banda client → ospite (limite di RELAY.md §5.1).</summary>
    public required TokenBucket Up { get; init; }

    /// <summary>La banda ospite → client.</summary>
    public required TokenBucket Down { get; init; }
}
