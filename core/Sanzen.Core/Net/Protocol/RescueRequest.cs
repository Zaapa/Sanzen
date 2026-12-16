namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Dal client all'ospite (SNZ-203): il suo personaggio comincia a rianimare un compagno KO, tenendo premuto il tasto d'interazione, o si stacca.
/// Il tempo lo conta l'ospite, e solo lui rialza: chi rianima se stesso, chi è KO o morto, o chi è lontano non comincia (<c>Knockouts.WhyNot</c>).
/// </summary>
/// <param name="TargetId">Il personaggio da rianimare, come il <c>characterId</c> dei presenti.</param>
/// <param name="IsHolding">Vero se tiene premuto, falso se si stacca.</param>
public sealed record RescueRequest(Guid TargetId, bool IsHolding)
{
    /// <summary>Il numero di tipo stabile del messaggio.</summary>
    public const byte TypeId = 17;

    public byte[] ToBytes() => NetMessage.Write(TypeId, this);

    /// <summary>La richiesta letta dai byte, o <c>null</c> se non si legge.</summary>
    public static RescueRequest? FromBytes(byte[]? data) => NetMessage.Read<RescueRequest>(TypeId, data);
}
