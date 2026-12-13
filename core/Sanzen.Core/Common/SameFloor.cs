namespace Sanzen.Core.Common;

/// <summary>
/// Che cosa sta sullo stesso piano (SNZ-110): un colpo in mischia, raccogliere, dare e ogni altro gesto a portata di mano
/// arrivano solo fin dove la differenza d'altezza fra i piedi è al più <see cref="MaxHeight"/>. È la stessa regola per
/// tutti, sull'ospite e sui client, e non attraversa un solaio: fra due piani ci sono almeno 3 m (ARCHITETTURA §7.5).
/// Su una scala, entro la portata di un'arma, la differenza è minore.
/// </summary>
public static class SameFloor
{
    /// <summary>In metri, dai piedi ai piedi (o all'oggetto a terra).</summary>
    public const float MaxHeight = 1.8f;

    public static bool Includes(float fromY, float toY) => MathF.Abs(toY - fromY) <= MaxHeight;
}
