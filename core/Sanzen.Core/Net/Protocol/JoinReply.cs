using System.Text.Json.Serialization;

namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// La risposta dell'ospite all'ingresso: accolto (<see cref="Rejection"/> <c>null</c>) o il codice del
/// rifiuto (<see cref="JoinRejectionCodes"/>). La sua forma non cambia fra le versioni, così anche un
/// client di un'altra versione legge «Versione diversa».
/// </summary>
public sealed record JoinReply(string? Rejection)
{
    /// <summary>Il numero di tipo stabile del messaggio.</summary>
    public const byte TypeId = 2;

    public static JoinReply Accepted { get; } = new((string?)null);

    [JsonIgnore]
    public bool IsAccepted => Rejection is null;

    public static JoinReply For(JoinRejection? rejection) => rejection is { } value ? new JoinReply(value.Code()) : Accepted;

    public byte[] ToBytes() => NetMessage.Write(TypeId, this);

    /// <summary>La risposta letta dai byte; una risposta che non si legge vale «Versione diversa».</summary>
    public static JoinReply FromBytes(byte[]? data) =>
        NetMessage.Read<JoinReply>(TypeId, data) ?? new JoinReply(JoinRejectionCodes.VersionMismatch);

    /// <summary>Il motivo del rifiuto, o <c>null</c> se accolto.</summary>
    [JsonIgnore]
    public JoinRejection? Reason => Rejection is null ? null : JoinRejectionCodes.Parse(Rejection);
}
