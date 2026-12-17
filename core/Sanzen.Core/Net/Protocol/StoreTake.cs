namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Dal client all'ospite (SNZ-216): il suo personaggio prende dal deposito della struttura <paramref name="StructureId"/> la pila del posto
/// <paramref name="Slot"/>, vista come <paramref name="Quantity"/> oggetti <paramref name="ItemId"/>, e la mette nello zaino. Decide
/// l'ospite: se la pila non è più quella vista (l'ha presa un altro) o nello zaino non entra niente, la risposta è un no e niente cambia.
/// La risposta è un <see cref="InventoryUpdate"/>, anche se è un no; il deposito cambiato lo sanno tutti con <see cref="StoreContents"/>.
/// </summary>
/// <param name="StructureId">La struttura del deposito, come in <c>strutture.json</c>.</param>
/// <param name="Slot">Il posto della pila nella griglia del deposito.</param>
/// <param name="ItemId">Che cosa c'è nella pila, come lo vede il client.</param>
/// <param name="Quantity">Quanti ne ha visti.</param>
public sealed record StoreTake(string StructureId, int Slot, string ItemId, int Quantity)
{
    /// <summary>Il numero di tipo stabile del messaggio.</summary>
    public const byte TypeId = 24;

    public byte[] ToBytes() => NetMessage.Write(TypeId, this);

    /// <summary>La richiesta letta dai byte, o <c>null</c> se non si legge o non nomina una struttura e un oggetto (l'ospite risponde di no).</summary>
    public static StoreTake? FromBytes(byte[]? data) =>
        NetMessage.Read<StoreTake>(TypeId, data) is { StructureId.Length: > 0, ItemId.Length: > 0 } take ? take : null;
}
