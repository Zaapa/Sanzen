using System.Text.Json.Serialization;

namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// La risposta dell'ospite all'ingresso: accolto (<see cref="Rejection"/> <c>null</c>) o il codice del
/// rifiuto (<see cref="JoinRejectionCodes"/>), e col rifiuto per versione la versione del gioco dell'ospite
/// (<see cref="ServerGameVersion"/>, ARCHITETTURA §12.2, A-47). Si legge prima del confronto delle versioni,
/// quindi la sua forma vale fra versioni diverse e non cambia più: il campo nuovo non alza
/// <c>protocolVersion</c>. Un campo <c>null</c> non si scrive, così l'ingresso accolto e gli altri rifiuti
/// restano byte per byte quelli di prima; un client che non conosce il campo legge «Versione diversa».
/// </summary>
public sealed record JoinReply(
    string? Rejection,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? ServerGameVersion = null)
{
    /// <summary>Il numero di tipo stabile del messaggio.</summary>
    public const byte TypeId = 2;

    /// <summary>Il tetto di una versione mostrata: tre parti da al più 4 cifre e i loro punti (§12.2, M-2).</summary>
    public const int MaxVersionLength = 14;

    public static JoinReply Accepted { get; } = new((string?)null);

    [JsonIgnore]
    public bool IsAccepted => Rejection is null;

    /// <summary>
    /// La risposta dell'ospite (giocatore o server) al controllo di <see cref="JoinPolicy"/>: col rifiuto per
    /// versione porta <see cref="HostIdentity.GameVersion"/>, negli altri casi nessuna versione.
    /// </summary>
    public static JoinReply For(JoinRejection? rejection, HostIdentity host)
    {
        ArgumentNullException.ThrowIfNull(host);
        return rejection switch
        {
            null => Accepted,
            JoinRejection.VersionMismatch => new JoinReply(JoinRejectionCodes.VersionMismatch, host.GameVersion),
            { } value => new JoinReply(value.Code()),
        };
    }

    public byte[] ToBytes() => NetMessage.Write(TypeId, this);

    /// <summary>La risposta letta dai byte; una risposta che non si legge vale «Versione diversa», senza versione.</summary>
    public static JoinReply FromBytes(byte[]? data) =>
        NetMessage.Read<JoinReply>(TypeId, data) ?? new JoinReply(JoinRejectionCodes.VersionMismatch);

    /// <summary>Il motivo del rifiuto, o <c>null</c> se accolto.</summary>
    [JsonIgnore]
    public JoinRejection? Reason => Rejection is null ? null : JoinRejectionCodes.Parse(Rejection);

    /// <summary>
    /// La versione dell'ospite da mostrare accanto a «Versione diversa» a chi ha <paramref name="ownVersion"/>, o
    /// <c>null</c> per il solo «Versione diversa» (§12.2): se il rifiuto non è per versione, se la versione manca
    /// (un ospite di prima), se non è fatta di sole cifre e punti entro <see cref="MaxVersionLength"/> caratteri
    /// (arriva dalla rete, G-7), o se è uguale alla propria (è il protocollo a essere diverso).
    /// </summary>
    public string? ShownServerVersion(string ownVersion)
    {
        if (Reason != JoinRejection.VersionMismatch || ServerGameVersion is not { Length: > 0 and <= MaxVersionLength } version
            || string.Equals(version, ownVersion, StringComparison.Ordinal))
        {
            return null;
        }

        foreach (var c in version)
        {
            if (c is not (>= '0' and <= '9') and not '.')
            {
                return null;
            }
        }

        return version;
    }
}
