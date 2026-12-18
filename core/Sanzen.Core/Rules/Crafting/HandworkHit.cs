namespace Sanzen.Core.Rules.Crafting;

/// <summary>
/// Com'è andato un gesto del lavoro a mano (SNZ-274, MINIGIOCO_FABBRO §3): un colpo, un segno, la colata, l'immersione. Il perfetto vale
/// 100, il buono <c>crafting.handwork.goodScore</c>, il fuori 0 (<see cref="HandworkRules.ScoreOf"/>).
/// </summary>
public enum HandworkHit
{
    /// <summary>Fuori: troppo presto, troppo tardi, il segno sbagliato o nessun gesto.</summary>
    Miss,

    /// <summary>Buono.</summary>
    Good,

    /// <summary>Perfetto.</summary>
    Perfect,
}
