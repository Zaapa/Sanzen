namespace Sanzen.Core.Levels;

/// <summary>Un lato, nell'ordine in cui un giro di 90° (antiorario, visto dall'alto) porta dall'uno all'altro.</summary>
public enum LevelSide
{
    /// <summary>Verso −Z.</summary>
    North,

    /// <summary>Verso −X.</summary>
    West,

    /// <summary>Verso +Z.</summary>
    South,

    /// <summary>Verso +X.</summary>
    East,
}
