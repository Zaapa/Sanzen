namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Dal client all'ospite (SNZ-275, §6, «Smettere a metà»): chi lavora smette, confermato. Prima della colata niente è stato tolto e niente
/// si dà; dopo, il pezzo si finisce come Comune, coi materiali già tolti e l'esperienza del clic. L'ospite libera la struttura e risponde con
/// <see cref="HandworkAnswer"/>.
/// </summary>
public sealed record HandworkAbort
{
    /// <summary>Il numero di tipo stabile del messaggio.</summary>
    public const byte TypeId = 35;

    public byte[] ToBytes() => NetMessage.Write(TypeId, this);

    /// <summary>La richiesta letta dai byte, o <c>null</c> se non si legge.</summary>
    public static HandworkAbort? FromBytes(byte[]? data) => NetMessage.Read<HandworkAbort>(TypeId, data);
}
