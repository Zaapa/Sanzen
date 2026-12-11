using Godot;

namespace Sanzen.Net.Transport;

/// <summary>
/// L'unico punto in cui nasce il trasporto (ARCHITETTURA §6.2): il peer della <c>MultiplayerAPI</c> per
/// l'ospite o per il client, e l'apertura della porta sul router. Steam o un relay saranno altre
/// implementazioni, senza toccare <see cref="Session"/>.
/// </summary>
public interface ITransportFactory
{
    /// <summary>Un apritore nuovo per una partita ospitata: ognuna toglie solo la sua mappatura.</summary>
    IPortOpener CreatePortOpener();

    /// <summary>Un peer che ascolta su <paramref name="bindAddress"/> (<c>*</c> = tutte le interfacce) e <paramref name="port"/>.</summary>
    Error CreateHost(string bindAddress, int port, int maxClients, out MultiplayerPeer? peer);

    /// <summary>Un peer che si collega a <paramref name="address"/>:<paramref name="port"/>; <paramref name="bindAddress"/> e <paramref name="localPort"/> li fissano le prove sul loopback.</summary>
    Error CreateClient(string address, int port, string? bindAddress, int localPort, out MultiplayerPeer? peer);
}
