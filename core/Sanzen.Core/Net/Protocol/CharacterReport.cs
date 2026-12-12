namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Dal client all'ospite (T-011): il suo personaggio com'è ora (livello, esperienza, inventario,
/// equipaggiamento), a ogni salvataggio del client. Il combattimento e l'inventario restano locali (T-018,
/// T-015): l'ospite tiene il rapporto solo se il personaggio è di quel membro e non cambia nome, razza,
/// classe o job, e lo salva quando il membro esce; un rapporto che non torna si scarta in silenzio.
/// </summary>
public sealed record CharacterReport(NetCharacter Character)
{
    /// <summary>Il numero di tipo stabile del messaggio.</summary>
    public const byte TypeId = 5;

    public byte[] ToBytes() => NetMessage.Write(TypeId, this);

    /// <summary>Il rapporto letto dai byte, o <c>null</c> se non si legge (l'ospite lo scarta).</summary>
    public static CharacterReport? FromBytes(byte[]? data) => NetMessage.Read<CharacterReport>(TypeId, data, NetMessage.MaxCharacterLength);
}
