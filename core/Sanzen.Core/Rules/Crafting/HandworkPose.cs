namespace Sanzen.Core.Rules.Crafting;

/// <summary>
/// La posa del lavoro a mano (SNZ-276, le clip <c>forge_</c> di SNZ-277): dice la clip del corpo e dove guarda la camera della prima persona.
/// </summary>
public enum HandworkPose
{
    /// <summary>Il mantice.</summary>
    Bellows,

    /// <summary>La colata.</summary>
    Pour,

    /// <summary>La martellatura.</summary>
    Hammer,

    /// <summary>La tempra.</summary>
    Quench,

    /// <summary>L'affilatura alla mola.</summary>
    Grind,

    /// <summary>La rivettatura all'incudine.</summary>
    Rivet,

    /// <summary>L'incordatura al banco.</summary>
    String,
}
