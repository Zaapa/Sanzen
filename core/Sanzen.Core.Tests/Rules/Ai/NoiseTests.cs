using System.Numerics;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Parameters;
using Sanzen.Core.Rules.Ai;

namespace Sanzen.Core.Tests.Rules.Ai;

// SNZ-21: quanto rumore fa un corpo. Correre più che camminare, lo scatto e l'atterraggio si sentono; fermi niente; accovacciati i
// passi quasi niente (il gancio della furtività, SNZ-185). Un muro lascia passare la sua parte.
public class NoiseTests
{
    private const double Walk = 5;
    private static readonly NoiseParameters Sounds = new(Step: 4, Run: 10, Dash: 9, Landing: 8, Blow: 14, Impact: 9, CrouchShare: 0.25, WallShare: 0.5);

    [Theory]
    [InlineData(0, false, ImpulseKind.None, false, 0)] // fermo
    [InlineData(4.5, false, ImpulseKind.None, false, 4)] // cammina
    [InlineData(8, false, ImpulseKind.None, false, 10)] // corre
    [InlineData(2.5, true, ImpulseKind.None, false, 1)] // accovacciato
    [InlineData(4.5, false, ImpulseKind.Dash, false, 9)] // scatta
    [InlineData(7, true, ImpulseKind.Slide, false, 10)] // scivola: è una corsa
    [InlineData(0, false, ImpulseKind.None, true, 8)] // atterra
    [InlineData(0, true, ImpulseKind.None, true, 2)] // atterra accovacciato
    public void OfBody_EveryActionHasItsRadius(double speed, bool isLow, ImpulseKind impulse, bool landed, double radius) =>
        Assert.Equal(radius, Noise.OfBody(speed, Walk, isLow, impulse, landed, Sounds), 6);

    [Theory]
    [InlineData(9.9f, false, 1, true)]
    [InlineData(10.1f, false, 1, false)]
    [InlineData(4.9f, true, 1, true)]
    [InlineData(5.1f, true, 1, false)]
    [InlineData(12f, false, 1.5, true)] // un orecchio fino sente più lontano
    public void Reaches_WithinTheRadiusTimesTheHearing_LessThroughAWall(float distance, bool wall, double hearing, bool reaches) =>
        Assert.Equal(reaches, Noise.Reaches(new HeardNoise(Vector3.Zero, Sounds.Run, wall), new Vector3(distance, 0, 0), hearing, Sounds));
}
