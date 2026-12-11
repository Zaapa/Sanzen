namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Il controllo dell'ingresso fatto dall'ospite (ARCHITETTURA §6.5, RF-02, RF-08, D-51), nell'ordine
/// del criterio di T-009: prima la versione (del gioco o del protocollo), poi i dati di gioco, poi i
/// posti. Una richiesta che non si legge è di un'altra versione.
/// </summary>
public static class JoinPolicy
{
    /// <param name="request">La richiesta del client; <c>null</c> se non si è letta.</param>
    /// <param name="host">Versioni e impronta dei dati dell'ospite.</param>
    /// <param name="playersInSession">I giocatori già dentro o già accolti, ospite compreso.</param>
    /// <returns><c>null</c> se il client è accolto, altrimenti il motivo del rifiuto.</returns>
    public static JoinRejection? Check(JoinRequest? request, HostIdentity host, int playersInSession)
    {
        ArgumentNullException.ThrowIfNull(host);
        if (request is null
            || !string.Equals(request.GameVersion, host.GameVersion, StringComparison.Ordinal)
            || request.ProtocolVersion != host.ProtocolVersion)
        {
            return JoinRejection.VersionMismatch;
        }

        if (!string.Equals(request.ContentHash, host.ContentHash, StringComparison.Ordinal))
        {
            return JoinRejection.ContentMismatch;
        }

        return playersInSession >= NetProtocol.MaxPlayers ? JoinRejection.SessionFull : null;
    }
}
