using System.Net;
using Sanzen.Core.Net.Relay;

namespace Sanzen.Relay.Tests.Support;

/// <summary>
/// Il relay senza socket, con orologio finto, caso ripetibile e mittente che ricorda: le prove mandano
/// datagrammi alle sue porte e leggono che cosa manda.
/// </summary>
internal sealed class RelayHarness
{
    public static readonly byte[] Key = Convert.FromHexString("0F1E2D3C4B5A69788796A5B4C3D2E1F0");

    public static readonly IPEndPoint HostControl = new(IPAddress.Parse("203.0.113.10"), 50123);
    public static readonly IPEndPoint HostEnet = new(IPAddress.Parse("203.0.113.10"), 27450);

    private ulong _nonce;

    public RelayHarness(RelayLimits? limits = null)
    {
        Options = new RelayOptions
        {
            ListenAddress = "0.0.0.0",
            ClientPort = 27450,
            ControlPort = 27451,
            LinkPortFirst = 27460,
            LinkPortLast = 27475,
            GroupKeyFile = "chiave-di-prova",
            Limits = limits ?? new RelayLimits(),
        };
        Engine = new RelayEngine(Options, Key, Time, new SequenceRandom(), Sender, Log);
    }

    public RelayOptions Options { get; }

    public FakeTime Time { get; } = new();

    public RecordingSender Sender { get; } = new();

    public ListLog Log { get; } = new();

    public RelayEngine Engine { get; }

    public static IPEndPoint Client(int n) => new(IPAddress.Parse($"198.51.100.{20 + n}"), 40000 + n);

    /// <summary>Un datagramma che sembra ENet (peerID basso): il relay non lo legge.</summary>
    public static byte[] Enet(int length, byte tag = 1)
    {
        var bytes = new byte[length];
        bytes[0] = 0x00;
        bytes[1] = tag;
        for (var i = 2; i < length; i++)
        {
            bytes[i] = (byte)(i * 7);
        }

        return bytes;
    }

    public void Advance(TimeSpan by)
    {
        Time.Advance(by);
        Engine.Tick();
    }

    public void Control(IPEndPoint from, byte[] data) => Engine.OnDatagram(Options.ControlPort, from, data);

    public void FromClient(IPEndPoint client, byte[] data) => Engine.OnDatagram(Options.ClientPort, client, data);

    public void FromHost(IPEndPoint host, int linkPort, byte[] data) => Engine.OnDatagram(linkPort, host, data);

    public byte[] OpenRequest(byte[]? key = null, long? unixSeconds = null) =>
        RelayOpenRequest.Create(key ?? Key, ++_nonce, unixSeconds ?? Time.GetUtcNow().ToUnixTimeSeconds()).Encode();

    /// <summary>Apre una partita dall'indirizzo dato; la risposta, o <c>null</c> se il relay non risponde o rifiuta.</summary>
    public RelayOpened? Open(IPEndPoint? from = null)
    {
        from ??= HostControl;
        Control(from, OpenRequest());
        return RelayOpened.TryDecode(LastTo(from) ?? [], out var opened) ? opened : null;
    }

    public void Join(IPEndPoint client, RelayOpened match) => FromClient(client, new RelayJoin(match.MatchId, match.MatchSecret).Encode());

    public IReadOnlyList<int> Poll(RelayOpened match, IPEndPoint? from = null)
    {
        from ??= HostControl;
        Sender.Sent.Clear();
        Control(from, new RelayPoll(match.MatchId, match.HostToken).Encode());
        return RelayPending.TryDecode(LastTo(from) ?? [], out var pending) ? pending!.Ports : [];
    }

    public void Bind(RelayOpened match, int port, IPEndPoint? host = null) =>
        FromHost(host ?? HostEnet, port, new RelayBind(match.MatchId, match.MatchSecret, match.HostToken, port).Encode());

    /// <summary>Apre una partita e lega i client dati; le porte di legame, nell'ordine dei client.</summary>
    public (RelayOpened Match, int[] Ports) OpenWithClients(params IPEndPoint[] clients)
    {
        var match = Open() ?? throw new InvalidOperationException("partita non aperta");
        var ports = new int[clients.Length];
        for (var i = 0; i < clients.Length; i++)
        {
            Join(clients[i], match);
            ports[i] = Poll(match).Except(ports).Single();
            Bind(match, ports[i]);
        }

        Sender.Sent.Clear();
        return (match, ports);
    }

    public byte[]? LastTo(IPEndPoint to) => Sender.Sent.LastOrDefault(s => s.To.Equals(to))?.Data;
}
