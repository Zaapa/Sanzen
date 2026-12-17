namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Dal client all'ospite (SNZ-241): il suo personaggio, accanto alla cassa <paramref name="Key"/>, la apre, ne prende la pila del posto
/// <paramref name="Slot"/> o tutto, o vi mette la pila del posto <paramref name="Slot"/> del suo zaino, vista come <paramref name="Quantity"/>
/// oggetti <paramref name="ItemId"/>. Decide l'ospite: se la pila non è più quella vista, la cassa è lontana o non entra niente, la risposta è
/// un no e niente cambia. La risposta è un <see cref="InventoryUpdate"/> (aprire non ne ha); la cassa com'è la sanno tutti con
/// <see cref="ChestContents"/>.
/// </summary>
/// <param name="Key">La chiave della cassa: il luogo e il marcatore.</param>
/// <param name="Act">Aprire, prendere una pila, prendere tutto o mettere.</param>
/// <param name="Slot">Il posto della pila nella cassa (<see cref="ChestAct.Take"/>) o nello zaino (<see cref="ChestAct.Put"/>).</param>
/// <param name="ItemId">Che cosa c'è nella pila, come lo vede il client.</param>
/// <param name="Quantity">Quanti ne ha visti.</param>
public sealed record ChestRequest(string Key, ChestAct Act, int Slot, string ItemId, int Quantity)
{
    /// <summary>Il numero di tipo stabile del messaggio.</summary>
    public const byte TypeId = 29;

    public byte[] ToBytes() => NetMessage.Write(TypeId, this);

    /// <summary>
    /// La richiesta letta dai byte, o <c>null</c> se non si legge, non nomina una cassa, chiede un gesto che non c'è o, per prendere una pila o
    /// metterla, non nomina un oggetto (l'ospite risponde di no).
    /// </summary>
    public static ChestRequest? FromBytes(byte[]? data) =>
        NetMessage.Read<ChestRequest>(TypeId, data) is { Key.Length: > 0 } request && Enum.IsDefined(request.Act)
        && (request.Act is ChestAct.Open or ChestAct.TakeAll || !string.IsNullOrEmpty(request.ItemId))
            ? request
            : null;
}
