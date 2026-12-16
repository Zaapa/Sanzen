namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Dal client all'ospite: una riga della console di prova (SNZ-213), così come è stata scritta. La legge e la esegue l'ospite, se il
/// client è entrato coi comandi di prova (<see cref="DebugCommandPolicy"/>); la risposta torna con <see cref="DebugCommandOutcome"/>.
/// </summary>
public sealed record DebugCommandRequest(string Line)
{
    /// <summary>Il numero di tipo stabile del messaggio.</summary>
    public const byte TypeId = 20;

    public byte[] ToBytes() => NetMessage.Write(TypeId, this);

    /// <summary>La richiesta letta dai byte, o <c>null</c> se non si legge.</summary>
    public static DebugCommandRequest? FromBytes(byte[]? data) => NetMessage.Read<DebugCommandRequest>(TypeId, data);
}
