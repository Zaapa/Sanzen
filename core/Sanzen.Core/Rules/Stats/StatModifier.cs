using Sanzen.Core.Data.Definitions;

namespace Sanzen.Core.Rules.Stats;

/// <summary>
/// Un modificatore di una statistica con la sua fonte (ARCHITETTURA §11.1 E-2): razza, classe, livello,
/// equipaggiamento, un effetto attivo… La fonte serve a sostituire tutti i modificatori di una fonte insieme
/// (cambiando arma, salendo di livello) senza toccare gli altri.
/// </summary>
/// <param name="Source">La fonte, una delle <see cref="ModifierSources"/>.</param>
public sealed record StatModifier(StatId Stat, ModifierKind Kind, double Value, string Source)
{
    /// <summary>Il modificatore di una definizione, con la fonte <paramref name="source"/>.</summary>
    public static StatModifier From(StatModifierDef definition, string source)
    {
        ArgumentNullException.ThrowIfNull(definition);
        return new StatModifier(definition.Stat, definition.Kind, definition.Value, source);
    }
}
