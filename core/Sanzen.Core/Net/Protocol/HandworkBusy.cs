namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Dall'ospite a tutti (SNZ-275, §6): chi lavora a mano a una struttura, e che cosa. Finché ci lavora uno, nessun altro usa la struttura né
/// il suo deposito («Fucina occupata»), e sopra la struttura si legge che cosa si lavora. Arriva a ogni cambio, e a chi entra in partita.
/// </summary>
/// <param name="StructureId">La struttura, come in <c>strutture.json</c>.</param>
/// <param name="Peer">Il peer di chi ci lavora; 0 se è libera.</param>
/// <param name="RecipeId">La ricetta che si lavora; <c>null</c> se è libera.</param>
public sealed record HandworkBusy(string StructureId, int Peer, string? RecipeId)
{
    /// <summary>Il numero di tipo stabile del messaggio.</summary>
    public const byte TypeId = 37;

    public byte[] ToBytes() => NetMessage.Write(TypeId, this);

    /// <summary>Lo stato letto dai byte, o <c>null</c> se non si legge, non nomina la struttura o nomina solo uno fra chi lavora e la ricetta.</summary>
    public static HandworkBusy? FromBytes(byte[]? data) =>
        NetMessage.Read<HandworkBusy>(TypeId, data) is { StructureId.Length: > 0 } busy && (busy.Peer == 0) == string.IsNullOrEmpty(busy.RecipeId)
            ? busy
            : null;
}
