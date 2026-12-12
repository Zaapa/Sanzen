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
    public const string Equipment = "equipment";
    public const string Effect = "effect";
}
