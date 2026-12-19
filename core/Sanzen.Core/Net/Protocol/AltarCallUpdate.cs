namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Dall'ospite a tutti (SNZ-409, <c>protocolVersion</c> 51): la chiamata all'altare (<c>Rules/Characters/AltarCall</c>). <paramref name="Waiting"/> sono
/// i personaggi che non hanno ancora scelto la classe della run, e <paramref name="SecondsLeft"/> i secondi al tempo massimo; senza nessuno da
/// aspettare la chiamata è chiusa. Chi è fra quelli aspettati apre la scelta della classe; tutti vedono «in attesa di…». Una lista che manca o dei
/// secondi negativi non si leggono.
/// </summary>
public sealed record AltarCallUpdate(IReadOnlyList<Guid> Waiting, int SecondsLeft)
{
    /// <summary>Il numero di tipo stabile del messaggio.</summary>
    public const byte TypeId = 47;

    /// <summary>La chiamata chiusa: nessuno da aspettare.</summary>
    public static AltarCallUpdate Closed { get; } = new([], 0);

    /// <summary>Se la chiamata è aperta.</summary>
    public bool IsOpen => Waiting.Count > 0;

    public byte[] ToBytes() => NetMessage.Write(TypeId, this);

    /// <summary>Lo stato letto dai byte, o <c>null</c> se non si legge.</summary>
    public static AltarCallUpdate? FromBytes(byte[]? data) =>
        NetMessage.Read<AltarCallUpdate>(TypeId, data) is { Waiting: not null, SecondsLeft: >= 0 } update ? update : null;
}
