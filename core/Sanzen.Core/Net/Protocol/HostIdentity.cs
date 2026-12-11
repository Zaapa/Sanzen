namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Ciò che una copia del gioco deve avere uguale all'ospite per entrare (ARCHITETTURA §6.5, D-51):
/// la versione del gioco, quella del protocollo e l'impronta dei dati di gioco (<c>contentHash</c>,
/// §11.5, i testi esclusi).
/// </summary>
public sealed record HostIdentity(string GameVersion, int ProtocolVersion, string ContentHash);
