namespace Sanzen.Core.Rules.Crafting;

/// <summary>La postazione della Fucina dove si gioca una fase (SNZ-276, MINIGIOCO_FABBRO §3): la camera ci va da sola.</summary>
public enum HandworkStation
{
    /// <summary>La forgia col mantice: la fusione.</summary>
    Forge,

    /// <summary>L'incudine: la martellatura e la rivettatura.</summary>
    Anvil,

    /// <summary>La vasca o il secchio: la tempra.</summary>
    Tub,

    /// <summary>La mola: l'affilatura.</summary>
    Grindstone,

    /// <summary>Il banco: l'incordatura.</summary>
    Bench,
}
