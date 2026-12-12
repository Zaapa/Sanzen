namespace Sanzen.Core.Levels;

/// <summary>
/// La collisione di una scala (SNZ-108): un cuneo pieno, in metri dall'angolo del luogo, che sale da <paramref name="Y0"/> a
/// <paramref name="Y1"/> verso <paramref name="Up"/>.
/// </summary>
/// <param name="X0">Il lato ovest.</param>
/// <param name="Y0">La base.</param>
/// <param name="Z0">Il lato nord.</param>
/// <param name="X1">Il lato est.</param>
/// <param name="Y1">La cima.</param>
/// <param name="Z1">Il lato sud.</param>
/// <param name="Up">Il lato in cui si arriva in cima.</param>
/// <param name="Walk">Se ferma chi cammina, che quindi ci sale sopra.</param>
/// <param name="Camera">Se ferma la camera e i colpi.</param>
public readonly record struct LevelRamp(float X0, float Y0, float Z0, float X1, float Y1, float Z1, LevelSide Up, bool Walk, bool Camera)
{
    /// <summary>Quanto è lunga in pianta, nel verso in cui sale.</summary>
    public float Length => Up is LevelSide.North or LevelSide.South ? Z1 - Z0 : X1 - X0;

    /// <summary>Quanto è larga.</summary>
    public float Width => Up is LevelSide.North or LevelSide.South ? X1 - X0 : Z1 - Z0;

    /// <summary>Se un punto della pianta ci sta sopra.</summary>
    public bool Covers(float x, float z) => x > X0 && x < X1 && z > Z0 && z < Z1;

    /// <summary>L'altezza del piano inclinato in un punto della pianta.</summary>
    public float HeightAt(float x, float z)
    {
        var part = Up switch
        {
            LevelSide.North => (Z1 - z) / (Z1 - Z0),
            LevelSide.West => (X1 - x) / (X1 - X0),
            LevelSide.South => (z - Z0) / (Z1 - Z0),
            _ => (x - X0) / (X1 - X0),
        };
        return Y0 + (part * (Y1 - Y0));
    }
}
