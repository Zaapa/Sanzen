namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Dall'ospite al client: la richiesta <paramref name="Number"/> (<see cref="AbilityRequest"/>) non è passata e niente
/// è cambiato; il client si rimette la ricarica com'era.
/// </summary>
/// <param name="Number">Il numero della richiesta; 0 se non si è letta.</param>
/// <param name="Code">Il motivo, per il registro: a schermo non c'è niente da dire.</param>
public sealed record AbilityRefusal(int Number, string Code)
{
    /// <summary>Il numero di tipo stabile del messaggio.</summary>
    public const byte TypeId = 10;

    public byte[] ToBytes() => NetMessage.Write(TypeId, this);

    /// <summary>Il no letto dai byte, o <c>null</c> se non si legge.</summary>
    public static AbilityRefusal? FromBytes(byte[]? data) => NetMessage.Read<AbilityRefusal>(TypeId, data);
}
