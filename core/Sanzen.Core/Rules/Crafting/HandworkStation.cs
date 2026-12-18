namespace Sanzen.Core.Rules.Crafting;

/// <summary>La postazione della Fucina (SNZ-276, MINIGIOCO_FABBRO §3) o del Laboratorio (SNZ-284) dove si gioca una fase: la camera ci va da sola.</summary>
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

    /// <summary>Il mortaio sul banco del Laboratorio: le erbe pestate (SNZ-284, MINIGIOCO_ALCHIMISTA §3.1).</summary>
    Mortar,

    /// <summary>Il calderone: scaldare e mescolare (§3.2).</summary>
    Cauldron,

    /// <summary>L'alambicco: distillare e imbottigliare (§3.3).</summary>
    Alembic,
}
