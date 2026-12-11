namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// I codici stabili dei rifiuti: viaggiano nella risposta all'ingresso e la UI li traduce con
/// <c>error.&lt;codice&gt;</c>. Non si cambiano: un client di un'altra versione deve poter leggere
/// almeno «Versione diversa».
/// </summary>
public static class JoinRejectionCodes
{
    public const string VersionMismatch = "join.version_mismatch";
    public const string ContentMismatch = "join.content_mismatch";
    public const string SessionFull = "join.session_full";

    public static string Code(this JoinRejection rejection) => rejection switch
    {
        JoinRejection.VersionMismatch => VersionMismatch,
        JoinRejection.ContentMismatch => ContentMismatch,
        JoinRejection.SessionFull => SessionFull,
        _ => throw new ArgumentOutOfRangeException(nameof(rejection), rejection, null),
    };

    /// <summary>Il rifiuto di un codice; un codice sconosciuto vale «Versione diversa».</summary>
    public static JoinRejection Parse(string? code) => code switch
    {
        ContentMismatch => JoinRejection.ContentMismatch,
        SessionFull => JoinRejection.SessionFull,
        _ => JoinRejection.VersionMismatch,
    };
}
