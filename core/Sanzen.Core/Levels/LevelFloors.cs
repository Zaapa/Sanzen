using System.Numerics;

namespace Sanzen.Core.Levels;

/// <summary>
/// I pavimenti di un luogo come sono adesso (SNZ-114). Un punto salvato quando il luogo era un altro può non averne più sotto: chi ricomincia
/// lì cadrebbe senza fine, e lo si riporta in un punto sicuro (<see cref="Save.MemberCharacters.StartFrom"/>).
/// </summary>
public static class LevelFloors
{
    // Quanto sopra la cima di un pavimento può stare chi ci è in piedi, senza che le misure della fisica lo sollevino da un'altra parte.
    private const float Slack = 0.2f;

    /// <summary>
    /// Se sotto <paramref name="at"/> (metri dall'angolo del luogo) c'è un pavimento: una scatola del luogo (come per i letti, <see cref="BedSpots"/>) che copre il punto
    /// in pianta e ha la cima non più in alto di lui. Chi è per aria sopra un pavimento ce l'ha: cadrà lì.
    /// </summary>
    public static bool HasUnder(LevelPlan plan, Vector3 at)
    {
        ArgumentNullException.ThrowIfNull(plan);
        return float.IsFinite(at.X) && float.IsFinite(at.Y) && float.IsFinite(at.Z)
            && plan.Boxes.Any(box => box.Y1 <= at.Y + Slack && at.X >= box.X0 && at.X <= box.X1 && at.Z >= box.Z0 && at.Z <= box.Z1);
    }
}
