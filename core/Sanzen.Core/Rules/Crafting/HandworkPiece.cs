namespace Sanzen.Core.Rules.Crafting;

/// <summary>Lo stadio del pezzo che si lavora (SNZ-276, i modelli <c>mod_pezzo_</c> di SNZ-277), dal peggio al meglio.</summary>
public enum HandworkPiece
{
    /// <summary>Non c'è ancora: nel crogiolo c'è il minerale.</summary>
    None,

    /// <summary>Il lingotto colato.</summary>
    Raw,

    /// <summary>Sbozzato, rovente.</summary>
    Hot,

    /// <summary>La forma finita, giallo paglia.</summary>
    Straw,

    /// <summary>La forma finita, temprata.</summary>
    Tempered,
}
