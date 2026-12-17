namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Dall'ospite al client (SNZ-254): arrivato nel luogo della grande cassa <paramref name="Key"/>, dal suo zaino vi sono andati da soli
/// <paramref name="Deposited"/>, e <paramref name="Left"/> non vi è entrato ed è rimasto nello zaino. I cambi dello zaino arrivano a parte,
/// come <see cref="InventoryUpdate"/>, e la cassa com'è con <see cref="ChestContents"/>: questo è solo l'avviso a schermo.
/// </summary>
/// <param name="Key">La chiave della grande cassa.</param>
/// <param name="Deposited">Quanti oggetti sono entrati nella cassa, per oggetto.</param>
/// <param name="Left">Quanti non sono entrati, per oggetto.</param>
public sealed record DepositNotice(string Key, IReadOnlyList<NetItemCount> Deposited, IReadOnlyList<NetItemCount> Left)
{
    /// <summary>Il numero di tipo stabile del messaggio.</summary>
    public const byte TypeId = 31;

    public byte[] ToBytes() => NetMessage.Write(TypeId, this);

    /// <summary>L'avviso letto dai byte, o <c>null</c> se non si legge, non nomina la cassa, è vuoto o ha un oggetto senza nome o senza quantità.</summary>
    public static DepositNotice? FromBytes(byte[]? data) =>
        NetMessage.Read<DepositNotice>(TypeId, data, NetMessage.MaxCharacterLength) is { Key.Length: > 0, Deposited: not null, Left: not null } notice
        && notice.Deposited.Count + notice.Left.Count > 0
        && notice.Deposited.Concat(notice.Left).All(count => count is { ItemId.Length: > 0, Quantity: > 0 })
            ? notice
            : null;
}
