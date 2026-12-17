using Sanzen.Core.Data.Definitions;

namespace Sanzen.Core.Data.Parameters;

/// <summary>
/// Il lavoro alla Fucina e al Laboratorio (<c>crafting</c> in <c>parametri.json</c>, SNZ-273, MINIGIOCO_FABBRO §4.3 e §5.3): quanta esperienza
/// del job dà un lavoro riuscito. Ogni lavoro la dà a chi lo fa, qualunque sia il job.
/// </summary>
/// <param name="GradeExperience">L'esperienza del lavoro a mano, uno per grado dell'oggetto nell'ordine di <see cref="ItemGrade"/> (Comune, Buono, Fine,
/// Capolavoro), mai sotto 0 e mai sotto quella del grado prima; li usa il lavoro a mano (SNZ-270), non ancora fatto.</param>
/// <param name="QuickCraftExperience">L'esperienza di «Forgia» (e «Prepara») col clic, che non ha un punteggio; maggiore di 0.</param>
public sealed record CraftingParameters(IReadOnlyList<int> GradeExperience, int QuickCraftExperience)
{
    /// <summary>L'esperienza del lavoro a mano che dà un oggetto di grado <paramref name="grade"/>.</summary>
    public int ExperienceOf(ItemGrade grade) => (int)grade < GradeExperience.Count ? GradeExperience[(int)grade] : 0;
}
