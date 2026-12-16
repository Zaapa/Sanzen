namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// L'esito di un comando della console di prova (SNZ-213), da mostrare a chi l'ha scritto: la chiave del testo e i suoi valori, che chi
/// lo legge traduce nella sua lingua. Dall'ospite al client che l'ha chiesto; da soli resta su questo PC.
/// </summary>
/// <param name="Done">Se il comando è stato eseguito; se no, la chiave dice perché.</param>
/// <param name="Key">La chiave del testo in <c>testi.csv</c>.</param>
/// <param name="Values">I valori dei marcatori del testo.</param>
public sealed record DebugCommandOutcome(bool Done, string Key, IReadOnlyDictionary<string, string> Values)
{
    /// <summary>Il numero di tipo stabile del messaggio.</summary>
    public const byte TypeId = 23;

    public byte[] ToBytes() => NetMessage.Write(TypeId, this);

    /// <summary>L'esito letto dai byte, o <c>null</c> se non si legge.</summary>
    public static DebugCommandOutcome? FromBytes(byte[]? data) => NetMessage.Read<DebugCommandOutcome>(TypeId, data);
}
