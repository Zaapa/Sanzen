using System.Numerics;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Parameters;

namespace Sanzen.Core.Rules.Ai;

/// <summary>
/// I rumori dei giocatori (SNZ-21): quanto è forte quello che fa un corpo, e se arriva a chi ascolta. I raggi sono in <c>noise</c> di
/// <c>parametri.json</c>; l'udito di chi ascolta è del suo stadio (<c>senses.hearing</c>). Accovacciati i passi si sentono appena: è il
/// gancio della furtività (SNZ-185).
/// </summary>
public static class Noise
{
    // Sotto questa velocità, in m/s, il corpo è fermo; sopra il passo di chi cammina di questo tanto, corre.
    private const double StillSpeed = 0.3;
    private const double RunMargin = 0.1;

    /// <summary>
    /// Il raggio del rumore di un corpo in questo passo, in metri; 0 se non ne fa.
    /// </summary>
    /// <param name="speed">La sua velocità sul piano, in m/s.</param>
    /// <param name="walkSpeed">La velocità di chi cammina (<c>player.moveSpeed</c>): oltre, corre.</param>
    /// <param name="isLow">Se è accovacciato.</param>
    /// <param name="impulse">Lo slancio che sta facendo: lo scatto si sente, e la scivolata come una corsa.</param>
    /// <param name="hasLanded">Se in questo passo è atterrato da un salto.</param>
    /// <param name="noise">I raggi.</param>
    public static double OfBody(double speed, double walkSpeed, bool isLow, ImpulseKind impulse, bool hasLanded, NoiseParameters noise)
    {
        ArgumentNullException.ThrowIfNull(noise);
        var steps = speed <= StillSpeed ? 0 : speed > walkSpeed + RunMargin ? noise.Run : noise.Step;
        var loud = (isLow ? noise.CrouchShare : 1) * Math.Max(steps, hasLanded ? noise.Landing : 0);
        return impulse switch
        {
            ImpulseKind.Dash => Math.Max(loud, noise.Dash),
            ImpulseKind.Slide => Math.Max(loud, noise.Run),
            _ => loud,
        };
    }

    /// <summary>Se <paramref name="heard"/> arriva a chi sta in <paramref name="listener"/> con l'udito <paramref name="hearing"/>.</summary>
    public static bool Reaches(HeardNoise heard, Vector3 listener, double hearing, NoiseParameters noise)
    {
        ArgumentNullException.ThrowIfNull(noise);
        var radius = heard.Radius * hearing * (heard.IsBehindWall ? noise.WallShare : 1);
        return radius > 0 && Vector3.DistanceSquared(heard.Position, listener) <= radius * radius;
    }
}
