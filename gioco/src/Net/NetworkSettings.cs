using Sanzen.Core.Net.Protocol;

namespace Sanzen.Net;

/// <summary>
/// Dove ascolta l'ospite e da dove parte il client. Il gioco ascolta su tutte le interfacce (<c>*</c>)
/// sulla porta di default; le prove mettono il loopback e porte proprie, così nessun processo di una
/// prova si apre alla rete né usa la porta del gioco.
/// </summary>
/// <param name="HostBindAddress">L'indirizzo d'ascolto dell'ospite: <c>*</c> o un IPv4.</param>
/// <param name="Port">La porta UDP dell'ospite.</param>
/// <param name="ClientBindAddress">L'indirizzo locale del client, o <c>null</c> per quello del sistema.</param>
/// <param name="ClientLocalPort">La porta locale del client, o 0 per una qualsiasi.</param>
public sealed record NetworkSettings(string HostBindAddress, int Port, string? ClientBindAddress, int ClientLocalPort)
{
    public const string AllInterfaces = "*";

    public static NetworkSettings Game { get; } = new(AllInterfaces, NetProtocol.DefaultPort, null, 0);

    /// <summary>Tutto sul loopback: l'ospite su <paramref name="port"/>, il client dalla porta locale <paramref name="clientLocalPort"/>.</summary>
    public static NetworkSettings Loopback(int port, int clientLocalPort) => new("127.0.0.1", port, "127.0.0.1", clientLocalPort);
}
