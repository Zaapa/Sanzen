using System.Numerics;
using Sanzen.Core.Models;

namespace Sanzen.Core.Tests.Models;

public sealed partial class CharacterMotionTests
{
    // Le giunture delle gambe (cosce, stinchi, piedi) restano vicine al suolo: la schiena, la parte più alta del corpo steso, è a 0,52 m.
    private const float MostLegHeight = 0.32f;

    // SNZ-211: da KO, fermo e strisciando, il corpo sta disteso: le gambe lungo il terreno, senza il ginocchio o il piede che puntano in alto (con le gambe «a rana»
    // strisciando il piede saliva a 0,5 m). Le quote sono sopra il punto più basso del corpo, in metri di scena.
    [Fact]
    public void IsDown_LiesFlat_StillAndCrawling_WithTheLegsAlongTheGround()
    {
        var motion = Create();
        motion.IsDown = true;
        var worst = ("", 0f, 0f);
        void Watch(string when)
        {
            var posed = Posed(motion);
            var low = Lowest(posed);
            foreach (var bone in new[] { "thigh_l", "shin_l", "foot_l", "thigh_r", "shin_r", "foot_r" })
            {
                var height = (posed[Rig.Find(bone)].Position.Y - low) * Scale;
                worst = height > worst.Item2 ? ($"{bone} {when}", height, 0f) : worst;
            }
        }

        Run(motion, 3f, 0f, 0f, () => { });
        Watch("fermo");
        Assert.True(worst.Item2 < MostLegHeight, $"da KO fermo {worst.Item1} è a {worst.Item2} m dal suolo");
        Run(motion, 2f * ClipOf(CharacterMotion.KoCrawl).Length, 0f, motion.CrawlSpeed, () => Watch("strisciando"));
        Assert.True(worst.Item2 < MostLegHeight, $"da KO {worst.Item1} è a {worst.Item2} m dal suolo, al più {MostLegHeight} m");
    }
}
