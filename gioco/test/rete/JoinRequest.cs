using System.Text;
using System.Text.Json;

namespace Sanzen.Tests.Net;

/// <summary>
/// Primo messaggio del client nella prova T-059 (l'ingresso di ARCHITETTURA §6.5, ridotto ai campi
/// che la card chiede): viaggia come dati dell'autenticazione di <c>SceneMultiplayer</c>, prima che
/// il client sia un peer collegato. Codice puro: in T-009 va in Sanzen.Core/Net/Protocol, coi campi
/// che mancano (gameVersion, memberId, campaignId, revision).
/// </summary>
public sealed record JoinRequest(int ProtocolVersion, string ContentHash, string Name, string Location)
{
    public const string Accepted = "ok";
    public const string RejectPrefix = "reject:";
    public const string VersionMismatch = "version_mismatch";
    public const string ContentMismatch = "content_mismatch";

    public byte[] ToBytes() => JsonSerializer.SerializeToUtf8Bytes(this);

    public static JoinRequest? FromBytes(byte[] data)
    {
        try
        {
            return JsonSerializer.Deserialize<JoinRequest>(data);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// Il controllo dell'ospite, nell'ordine di §6.5: prima la versione del protocollo, poi i dati
    /// di gioco. Restituisce null se il client e' accolto, altrimenti il codice del rifiuto.
    /// </summary>
    public static string? Check(JoinRequest? request, int hostProtocolVersion, string hostContentHash)
    {
        if (request is null || request.ProtocolVersion != hostProtocolVersion)
        {
            return VersionMismatch;
        }

        return request.ContentHash == hostContentHash ? null : ContentMismatch;
    }

    /// <summary>Il messaggio che la persona vedrebbe (in T-009 dalla tabella dei testi).</summary>
    public static string ReasonText(string code) => code switch
    {
        VersionMismatch => "Versione diversa",
        ContentMismatch => "Dati di gioco diversi",
        _ => code,
    };

    public static byte[] Reply(string? rejection) =>
        Encoding.UTF8.GetBytes(rejection is null ? Accepted : RejectPrefix + rejection);
}
