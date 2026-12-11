using System.Text.Json;
using Sanzen.Core.Net.Protocol;

namespace Sanzen.Tests.Net;

/// <summary>
/// L'ingresso della prova T-059: la richiesta vera del gioco (<see cref="JoinRequest"/>) e, in più, il
/// luogo in cui il client della prova vuole stare. Il controllo resta quello del gioco (<see cref="JoinPolicy"/>).
/// </summary>
public sealed record ProbeJoin(JoinRequest Request, string Location)
{
    public byte[] ToBytes() => JsonSerializer.SerializeToUtf8Bytes(this);

    public static ProbeJoin? FromBytes(byte[] data)
    {
        try
        {
            return JsonSerializer.Deserialize<ProbeJoin>(data);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>Il messaggio che la persona vede per un rifiuto, per il log della prova.</summary>
    public static string ReasonText(string code) => code switch
    {
        JoinRejectionCodes.VersionMismatch => "Versione diversa",
        JoinRejectionCodes.ContentMismatch => "Dati di gioco diversi",
        JoinRejectionCodes.SessionFull => "Partita piena",
        _ => code,
    };
}
