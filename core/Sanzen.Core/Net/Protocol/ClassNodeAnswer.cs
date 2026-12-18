namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Dall'ospite al client (SNZ-345): la risposta a <see cref="ClassNodeRequest"/>. <paramref name="Code"/> <c>null</c> è il sì; se no è il
/// motivo (<c>ClassTreeErrorCodes</c>), e <paramref name="Detail"/> il nodo di cui parla (per «Serve prima» quello che serve).
/// </summary>
public sealed record ClassNodeAnswer(string Class, string Node, string? Code, string? Detail)
{
    /// <summary>Il numero di tipo stabile del messaggio.</summary>
    public const byte TypeId = 40;

    public byte[] ToBytes() => NetMessage.Write(TypeId, this);

    /// <summary>La risposta letta dai byte, o <c>null</c> se non si legge.</summary>
    public static ClassNodeAnswer? FromBytes(byte[]? data) => NetMessage.Read<ClassNodeAnswer>(TypeId, data);
}
