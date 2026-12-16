namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Il primo messaggio del client (l'ingresso, ARCHITETTURA §6.5): viaggia come dati
/// dell'autenticazione di <c>SceneMultiplayer</c>, prima che il client sia un peer collegato. Porta le
/// versioni, l'impronta dei dati di gioco e il <c>memberId</c> delle impostazioni locali
/// (<c>settings.json</c>); <c>campaignId</c> e <c>revision</c> della copia del client li aggiunge T-012,
/// alzando <see cref="NetProtocol.Version"/>. <see cref="DebugCommands"/> dice se il client ha i comandi di prova (SNZ-213): senza,
/// l'ospite non gli esegue i comandi della console (<see cref="DebugCommandPolicy"/>).
/// </summary>
public sealed record JoinRequest(string GameVersion, int ProtocolVersion, string ContentHash, Guid MemberId, string? DisplayName, bool DebugCommands = false)
{
    /// <summary>Il numero di tipo stabile del messaggio.</summary>
    public const byte TypeId = 1;

    public static JoinRequest From(HostIdentity identity, Guid memberId, string? displayName, bool debugCommands = false)
    {
        ArgumentNullException.ThrowIfNull(identity);
        return new JoinRequest(identity.GameVersion, identity.ProtocolVersion, identity.ContentHash, memberId, displayName, debugCommands);
    }

    public byte[] ToBytes() => NetMessage.Write(TypeId, this);

    /// <summary>La richiesta letta dai byte, o <c>null</c> se non è una richiesta di questa versione.</summary>
    public static JoinRequest? FromBytes(byte[]? data) => NetMessage.Read<JoinRequest>(TypeId, data);
}
