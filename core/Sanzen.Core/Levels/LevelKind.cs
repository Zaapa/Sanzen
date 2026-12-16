namespace Sanzen.Core.Levels;

/// <summary>Che cosa descrive un <c>.livello</c> (la riga <c>tipo</c>, ARCHITETTURA §7.5).</summary>
public enum LevelKind
{
    BaseCamp,
    Town,
    Region,
    EntranceRoom,
    Room,
    BossRoom,

    /// <summary>Un edificio, che un luogo mette dove vuole.</summary>
    Building,
}

/// <summary>Che cosa si sa di un <see cref="LevelKind"/>.</summary>
public static class LevelKinds
{
    /// <summary>Se è una stanza del dungeon: d'ingresso, una qualunque o del boss. Ognuna dice la sua tipologia (SNZ-168).</summary>
    public static bool IsDungeonRoom(this LevelKind kind) => kind is LevelKind.EntranceRoom or LevelKind.Room or LevelKind.BossRoom;
}
