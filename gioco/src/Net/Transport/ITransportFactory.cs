using Godot;
using Sanzen.Core.Data.Parameters;
using Sanzen.Core.Net.Protocol;

namespace Sanzen.Net.Transport;

/// <summary>
/// L'unico punto in cui nasce il trasporto (ARCHITETTURA §6.2): il peer della <c>MultiplayerAPI</c> per
/// l'ospite o per il client, l'apertura della porta sul router e, dalla 1.3 (A-27), il relay. Due
/// implementazioni: <see cref="EnetUpnpTransport"/> (solo il diretto) e <see cref="RelayTransport"/> (lo
/// stesso ENet più i messaggi del relay). Steam sarà un'altra, senza toccare <see cref="Session"/>.
/// </summary>
public interface ITransportFactory
{
    /// <summary>Un apritore nuovo per una partita ospitata: ognuna toglie solo la sua mappatura.</summary>
    IPortOpener CreatePortOpener();

    /// <summary>Un peer che ascolta su <paramref name="bindAddress"/> (<c>*</c> = tutte le interfacce) e <paramref name="port"/>.</summary>
    Error CreateHost(string bindAddress, int port, int maxClients, out MultiplayerPeer? peer);

    /// <summary>
    /// Un peer che si collega a <paramref name="destination"/>: diretto all'ospite o, se la destinazione è
    /// via relay, alla porta client del relay col <c>JOIN</c> mandato dal suo socket. <paramref name="bindAddress"/>
    /// e <paramref name="localPort"/> li fissano le prove sul loopback; <paramref name="relayControlPort"/>
    /// (0 = nessuna) è la porta di controllo del relay, a cui il trasporto chiede la versione per dire perché
    /// l'ingresso non riesce (<see cref="JoinFailureCode"/>). Un trasporto senza relay rifiuta una
    /// destinazione via relay con <see cref="Error.Unavailable"/>.
    /// </summary>
    Error CreateClient(JoinDestination destination, string? bindAddress, int localPort, int relayControlPort, out MultiplayerPeer? peer);

    /// <summary>
    /// Sull'ospite, dopo <see cref="CreateHost"/>: apre la partita sul relay col peer <paramref name="hostPeer"/>
    /// (i <c>BIND</c> partono dal suo socket), dal canale di controllo legato a <paramref name="bindAddress"/>.
    /// <c>null</c> se questo trasporto non ha il relay. L'esito arriva dal passo per fotogramma (<see cref="Poll"/>).
    /// Con <paramref name="fixedMatch"/> diverso da 0 (il server dedicato, SNZ-295) la chiave è quella del server e la partita è la
    /// partita fissa di quel numero: <c>CLAIM</c> invece di <c>OPEN</c>, rinnovo ogni ora e tentativi senza fine; con 0, <c>OPEN</c> con la
    /// chiave del gruppo, come l'ospite di oggi.
    /// </summary>
    IRelayHost? OpenRelay(MultiplayerPeer hostPeer, RelayParameters relay, byte[] key, string bindAddress, uint fixedMatch = 0);

    /// <summary>
    /// Il passo per fotogramma (indicazione della prova R-1): sull'ospite il canale di controllo del relay
    /// (apertura, <c>POLL</c>, <c>BIND</c>); sul client il <c>JOIN</c> ripetuto finché ENet non si collega e
    /// la domanda della versione al relay. Lo chiama <see cref="Session"/> a ogni fotogramma.
    /// </summary>
    void Poll();

    /// <summary>
    /// Perché l'ultimo ingresso via relay non è riuscito, come codice da tradurre con <c>error.&lt;codice&gt;</c>
    /// (relay irraggiungibile, relay da aggiornare, partita chiusa), o <c>null</c> se non lo sa.
    /// </summary>
    string? JoinFailureCode();

    /// <summary>
    /// Chiude ciò che il trasporto tiene aperto per la sessione finita: sul client il lavoro dell'ingresso
    /// via relay (il socket del <c>PROBE</c>), sull'ospite il canale di controllo del relay. Lo chiama
    /// <see cref="Session.Leave"/> (anche dopo un ingresso non riuscito). <see cref="JoinFailureCode"/> va letto prima.
    /// </summary>
    void Close();
}
