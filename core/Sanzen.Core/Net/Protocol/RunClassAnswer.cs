namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Dall'ospite al client (SNZ-350, <c>protocolVersion</c> 51): la risposta a <see cref="RunClassRequest"/>. <paramref name="Code"/> <c>null</c> è il sì,
/// e da allora il personaggio gioca con <paramref name="Class"/>; se no è il motivo (<c>RunClassErrorCodes</c>).
/// </summary>
public sealed record RunClassAnswer(string Class, string? Code)
{
    /// <summary>Il numero di tipo stabile del messaggio.</summary>
    public const byte TypeId = 46;

    public byte[] ToBytes() => NetMessage.Write(TypeId, this);

    /// <summary>La risposta letta dai byte, o <c>null</c> se non si legge.</summary>
    public static RunClassAnswer? FromBytes(byte[]? data) => NetMessage.Read<RunClassAnswer>(TypeId, data);
}
