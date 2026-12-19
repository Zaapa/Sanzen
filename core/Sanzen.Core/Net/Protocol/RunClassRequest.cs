using Sanzen.Core.Common;

namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Dal client all'ospite (SNZ-350, <c>protocolVersion</c> 51): all'altare il suo personaggio sceglie <paramref name="Class"/> per la prossima run. Decide
/// l'ospite, con <c>Rules/Characters/RunClassChoice</c> sulle classi che il personaggio ha nella partita; risponde con <see cref="RunClassAnswer"/>, anche
/// se è un no. Una classe che non ha la forma di un ID non si legge.
/// </summary>
public sealed record RunClassRequest(string Class)
{
    /// <summary>Il numero di tipo stabile del messaggio.</summary>
    public const byte TypeId = 45;

    public byte[] ToBytes() => NetMessage.Write(TypeId, this);

    /// <summary>La richiesta letta dai byte, o <c>null</c> se non si legge o la classe non è un ID.</summary>
    public static RunClassRequest? FromBytes(byte[]? data) =>
        NetMessage.Read<RunClassRequest>(TypeId, data) is { } request && ContentIdFormat.IsValid(request.Class) ? request : null;
}
