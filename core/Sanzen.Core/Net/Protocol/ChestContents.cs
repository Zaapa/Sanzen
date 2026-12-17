namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Dall'ospite ai client (SNZ-241): la cassa <paramref name="Key"/> com'è adesso, una griglia di <paramref name="Width"/> ×
/// <paramref name="Height"/> con le pile ai loro posti, della voce <paramref name="GatheringId"/>. L'ospite la manda a chi la apre e, quando
/// cambia, a tutti; il client la mostra così com'è.
/// </summary>
/// <param name="Key">La chiave della cassa.</param>
/// <param name="GatheringId">La voce di <c>raccolta.json</c> della cassa.</param>
/// <param name="Width">Le colonne della griglia.</param>
/// <param name="Height">Le righe.</param>
/// <param name="Items">Le pile coi loro posti.</param>
public sealed record ChestContents(string Key, string GatheringId, int Width, int Height, IReadOnlyList<NetPlacedItem> Items)
{
    /// <summary>Il numero di tipo stabile del messaggio.</summary>
    public const byte TypeId = 30;

    public byte[] ToBytes() => NetMessage.Write(TypeId, this);

    /// <summary>La cassa letta dai byte, o <c>null</c> se non si legge, non nomina una cassa, ha una griglia vuota o una pila vuota.</summary>
    public static ChestContents? FromBytes(byte[]? data) =>
        NetMessage.Read<ChestContents>(TypeId, data, NetMessage.MaxCharacterLength) is { Key.Length: > 0, GatheringId.Length: > 0, Width: > 0, Height: > 0 } contents
        && contents.Items is not null && contents.Items.All(placed => placed?.Item is { ItemId.Length: > 0 })
            ? contents
            : null;
}
