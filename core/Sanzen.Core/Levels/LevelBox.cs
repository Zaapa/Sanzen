namespace Sanzen.Core.Levels;

/// <summary>
/// Una scatola che ferma qualcosa, dritta, in metri dall'angolo del luogo; y = 0 è dove si cammina (ARCHITETTURA §7.3, gli
/// strati <c>corpi</c> e <c>camera</c>).
/// </summary>
/// <param name="X0">Il lato ovest.</param>
/// <param name="Y0">La base.</param>
/// <param name="Z0">Il lato nord.</param>
/// <param name="X1">Il lato est.</param>
/// <param name="Y1">La cima.</param>
/// <param name="Z1">Il lato sud.</param>
/// <param name="Walk">Se ferma chi cammina.</param>
/// <param name="Camera">Se ferma la camera e i colpi.</param>
/// <param name="Breakable">Se è di un pezzo che si rompe.</param>
/// <param name="SeeThrough">Se ci si vede attraverso.</param>
public readonly record struct LevelBox(float X0, float Y0, float Z0, float X1, float Y1, float Z1, bool Walk, bool Camera, bool Breakable, bool SeeThrough)
{
    public bool Contains(float x, float y, float z) => x > X0 && x < X1 && y > Y0 && y < Y1 && z > Z0 && z < Z1;
}
