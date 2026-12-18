namespace Sanzen.Core.Rules.Crafting;

/// <summary>
/// Un gesto del lavoro a mano che vedono gli altri (SNZ-275, MINIGIOCO_FABBRO §6, «Gli altri vedono»): chi lavora lo dice all'ospite e
/// l'ospite lo passa a chi è nello stesso luogo, per le animazioni, le scintille, il vapore e i suoni. Non conta per il punteggio. I gesti
/// dell'alchimista (SNZ-283) sono gli ultimi tre; il soffietto del calderone è <see cref="Bellows"/> e il versamento nel calderone
/// <see cref="Pour"/>, come alla Fucina. Il cambio di stadio del calderone, col colore, viaggia a parte (<see cref="HandworkRules.BrewColorOf"/>).
/// </summary>
public enum HandworkGesture
{
    /// <summary>Una pressione del mantice.</summary>
    Bellows,

    /// <summary>La colata versata.</summary>
    Pour,

    /// <summary>Un colpo di martello, col suo esito (le scintille).</summary>
    Strike,

    /// <summary>L'immersione nell'acqua (il vapore).</summary>
    Dip,

    /// <summary>Un segno della sequenza alla mola, ai ribattini o alla corda, col suo esito.</summary>
    Sign,

    /// <summary>Un battito del pestello nel mortaio, col suo esito (SNZ-283, MINIGIOCO_ALCHIMISTA §3.1: lo schizzo e il «toc»).</summary>
    Beat,

    /// <summary>Un taglio all'alambicco, la boccetta messa sotto il becco o tolta, col suo esito (§3.3).</summary>
    Cut,

    /// <summary>La boccetta riempita e tappata, col suo esito (§3.3).</summary>
    Fill,
}

/// <summary>I gesti che si vedono, come viaggiano: due numeri piccoli (SNZ-275).</summary>
public static class HandworkGestures
{
    /// <summary>Vero se <paramref name="gesture"/> e <paramref name="hit"/> sono un gesto e un esito che esistono.</summary>
    public static bool IsValid(int gesture, int hit) =>
        Enum.IsDefined((HandworkGesture)gesture) && Enum.IsDefined((HandworkHit)hit);
}
