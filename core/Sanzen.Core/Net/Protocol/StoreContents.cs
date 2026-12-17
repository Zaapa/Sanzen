namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Dall'ospite ai client (SNZ-216): il deposito della struttura <paramref name="StructureId"/> com'è adesso, con le pile ai loro posti.
/// L'ospite lo manda a chi entra, per ogni deposito, e a tutti quando un deposito cambia; il client lo mostra così com'è.
/// </summary>
/// <param name="StructureId">La struttura del deposito.</param>
/// <param name="Items">Le pile coi loro posti nella griglia del deposito.</param>
public sealed record StoreContents(string StructureId, IReadOnlyList<NetPlacedItem> Items)
{
    /// <summary>Il numero di tipo stabile del messaggio.</summary>
    public const byte TypeId = 25;

    public byte[] ToBytes() => NetMessage.Write(TypeId, this);

    /// <summary>Il deposito letto dai byte, o <c>null</c> se non si legge, non nomina una struttura o ha una pila vuota.</summary>
    public static StoreContents? FromBytes(byte[]? data) =>
        NetMessage.Read<StoreContents>(TypeId, data, NetMessage.MaxCharacterLength) is { StructureId.Length: > 0 } contents
        && contents.Items is not null && contents.Items.All(placed => placed?.Item is { ItemId.Length: > 0 })
            ? contents
            : null;
}
