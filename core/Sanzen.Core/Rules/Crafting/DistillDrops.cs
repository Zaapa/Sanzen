namespace Sanzen.Core.Rules.Crafting;

/// <summary>Come sono le gocce dell'alambicco (SNZ-284, MINIGIOCO_ALCHIMISTA §3.3).</summary>
public enum DistillDrops
{
    /// <summary>Non cadono: non si distilla.</summary>
    None,

    /// <summary>La testa: torbide.</summary>
    Head,

    /// <summary>Il cuore: limpide, del colore della pozione.</summary>
    Heart,

    /// <summary>La coda: di nuovo torbide.</summary>
    Tail,
}
