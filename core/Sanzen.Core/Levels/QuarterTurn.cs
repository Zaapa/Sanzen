namespace Sanzen.Core.Levels;

/// <summary>
/// I giri di 90° di celle, punti, lati e scatole: conti esatti, senza seni e coseni, uguali su ogni PC. Il verso è quello
/// di Godot attorno a +Y: un quarto porta +X su −Z.
/// </summary>
internal static class QuarterTurn
{
    /// <summary>Il quarto più vicino a un giro in gradi, da 0 a 3.</summary>
    public static int Nearest(float degrees) => (((int)MathF.Round(degrees / 90f) % 4) + 4) % 4;

    /// <summary>Un punto girato attorno all'origine.</summary>
    public static (float X, float Z) Point(float x, float z, int quarter) => quarter switch
    {
        1 => (z, -x),
        2 => (-x, -z),
        3 => (-z, x),
        _ => (x, z),
    };

    /// <summary>Un punto di una pianta larga <paramref name="width"/> e profonda <paramref name="depth"/>, girata e riportata con l'angolo in (0, 0).</summary>
    public static (float X, float Z) InPlan(float x, float z, int width, int depth, int quarter)
    {
        var (turnedX, turnedZ) = Point(x, z, quarter);
        return (turnedX + (quarter is 2 ? width : quarter is 3 ? depth : 0), turnedZ + (quarter is 1 ? width : quarter is 2 ? depth : 0));
    }

    /// <summary>Una cella della stessa pianta.</summary>
    public static (int X, int Z) CellInPlan(int x, int z, int width, int depth, int quarter)
    {
        var (middleX, middleZ) = InPlan(x + 0.5f, z + 0.5f, width, depth, quarter);
        return ((int)middleX, (int)middleZ);
    }

    public static LevelSide Side(LevelSide side, int quarter) => (LevelSide)(((int)side + quarter) % 4);
}
