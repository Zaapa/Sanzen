namespace Sanzen.Core.Rules.Stats;

/// <summary>
/// Le fonti dei modificatori (ARCHITETTURA §11.1 E-2). Sottoclasse, stadio e mutazioni si aggiungono qui
/// con le loro card; gli effetti attivi hanno la loro fonte, <see cref="Effect"/>.
/// </summary>
public static class ModifierSources
{
    public const string Race = "race";
    public const string Class = "class";
    public const string Level = "level";

    /// <summary>I potenziamenti sbloccati nell'albero della classe della run (SNZ-345).</summary>
    public const string ClassTree = "class_tree";
    public const string Equipment = "equipment";
    public const string Effect = "effect";
}
