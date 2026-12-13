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
