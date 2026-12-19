using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Definitions.Handwork;

namespace Sanzen.Core.Rules.Crafting;

/// <summary>
/// La schermata che spiega il minigioco prima del lavoro a mano (SNZ-377): ogni fase che si gioca in quella struttura, una volta sola, prima
/// quelle della ricetta che si lavora, nel suo ordine, poi quelle delle altre ricette della struttura, nell'ordine in cui compaiono. Due fasi
/// sono la stessa se sono dello stesso tipo e, nella sequenza, dello stesso strumento (<see cref="KindOf"/>).
/// </summary>
public static class HandworkTutorial
{
    /// <summary>Il genere di una fase: il suo tipo (<c>hammer</c>), o per la sequenza il suo strumento (<c>rivets</c>).</summary>
    public static string KindOf(HandworkPhaseDef phase)
    {
        ArgumentNullException.ThrowIfNull(phase);
        return phase is SequencePhaseDef sequence ? sequence.Tool.ToString().ToLowerInvariant() : phase.TypeName;
    }

    /// <summary>
    /// Le fasi da spiegare per chi lavora <paramref name="recipe"/>, fra tutte le ricette <paramref name="recipes"/>: le sue, poi quelle delle
    /// altre ricette a mano della stessa struttura, ognuna una volta.
    /// </summary>
    public static IReadOnlyList<HandworkPhaseDef> PhasesOf(RecipeDef recipe, IEnumerable<RecipeDef> recipes)
    {
        ArgumentNullException.ThrowIfNull(recipe);
        ArgumentNullException.ThrowIfNull(recipes);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var phases = new List<HandworkPhaseDef>();
        foreach (var one in recipes.Where(other => other.StructureId == recipe.StructureId && other != recipe).Prepend(recipe))
        {
            foreach (var phase in one.Handwork?.Phases ?? [])
            {
                if (seen.Add(KindOf(phase)))
                {
                    phases.Add(phase);
                }
            }
        }

        return phases;
    }
}
