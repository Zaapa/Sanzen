namespace Sanzen.Core.Net.Protocol;

/// <summary>Le zone scritte nella mappa di un piano (SNZ-243).</summary>
public sealed record NetFloorMap(int Floor, IReadOnlyList<int> Areas);

/// <summary>La mappa del gruppo in un dungeon, nella settimana del seme con cui è scritta (SNZ-243).</summary>
public sealed record NetDungeonMap(string Dungeon, long Week, IReadOnlyList<NetFloorMap> Floors);

/// <summary>
/// Dall'ospite ai client (SNZ-243): la mappa del gruppo nei dungeon, tutta. La dice a chi entra e a tutti quando qualcuno entra in una zona
/// ancora da scrivere: il client tiene quella dell'ospite al posto della sua.
/// </summary>
public sealed record DungeonMapUpdate(IReadOnlyList<NetDungeonMap> Dungeons)
{
    /// <summary>Il numero di tipo stabile del messaggio.</summary>
    public const byte TypeId = 28;

    public byte[] ToBytes() => NetMessage.Write(TypeId, this);

    /// <summary>
    /// La mappa letta dai byte, o <c>null</c> se non si legge, se un dungeon non ha nome o se un piano non ha le zone o ne ha una negativa (il
    /// client tiene quella di prima).
    /// </summary>
    public static DungeonMapUpdate? FromBytes(byte[]? data) =>
        NetMessage.Read<DungeonMapUpdate>(TypeId, data) is { Dungeons: { } dungeons } update
        && dungeons.All(dungeon => dungeon is { Dungeon.Length: > 0, Floors: { } floors } && floors.All(floor => floor is { Areas: { } areas } && areas.All(area => area >= 0)))
            ? update
            : null;
}
