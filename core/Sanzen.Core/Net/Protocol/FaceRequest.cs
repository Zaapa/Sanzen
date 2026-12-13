using Sanzen.Core.Common;

namespace Sanzen.Core.Net.Protocol;

/// <summary>Dal client all'ospite: la faccia che il suo personaggio vuole fare (SNZ-147). Decide l'ospite, e la dice a tutti con <see cref="FaceShown"/>.</summary>
/// <param name="Expression">L'espressione, come testo; <c>null</c> se parla soltanto.</param>
/// <param name="Seconds">Per quanto; 0 finché non ne arriva un'altra.</param>
/// <param name="Look">Dove guarda.</param>
/// <param name="TalkSeconds">Per quanto parla; 0 se non parla.</param>
public sealed record FaceRequest(string? Expression, double Seconds, FaceLook Look, double TalkSeconds)
{
    /// <summary>Il numero di tipo stabile del messaggio.</summary>
    public const byte TypeId = 15;

    public byte[] ToBytes() => NetMessage.Write(TypeId, this);

    /// <summary>La richiesta letta dai byte, o <c>null</c> se non si legge.</summary>
    public static FaceRequest? FromBytes(byte[]? data) => NetMessage.Read<FaceRequest>(TypeId, data);
}
