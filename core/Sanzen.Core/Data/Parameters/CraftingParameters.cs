using Sanzen.Core.Data.Definitions;

namespace Sanzen.Core.Data.Parameters;

/// <summary>
/// Il lavoro alla Fucina e al Laboratorio (<c>crafting</c> in <c>parametri.json</c>, SNZ-273 e SNZ-274, MINIGIOCO_FABBRO §4 e §5.3): quanta
/// esperienza del job dà un lavoro riuscito, da quale punteggio comincia ogni grado, quanto minerale risparmia una buona fusione e i numeri
/// delle fasi del lavoro a mano. Ogni lavoro dà l'esperienza a chi lo fa, qualunque sia il job.
/// </summary>
/// <param name="GradeExperience">L'esperienza del lavoro a mano, uno per grado dell'oggetto nell'ordine di <see cref="ItemGrade"/> (Comune, Buono, Fine,
/// Capolavoro), mai sotto 0 e mai sotto quella del grado prima.</param>
/// <param name="QuickCraftExperience">L'esperienza di «Forgia» (e «Prepara») col clic, che non ha un punteggio, e di un lavoro a mano smesso dopo la
/// colata; maggiore di 0.</param>
/// <param name="GradeMinScores">Il punteggio del lavoro da cui comincia ogni grado, uno per grado nell'ordine di <see cref="ItemGrade"/>: il primo è 0
/// (il Comune è il pavimento, D-2), poi sempre più alti, fino a 100.</param>
/// <param name="SmeltSavings">Il risparmio di minerale della fusione, dal punteggio più basso: sotto il primo niente.</param>
/// <param name="Handwork">I numeri delle fasi.</param>
/// <param name="GrindSavings">Il risparmio sugli ingredienti del mortaio dell'alchimista (SNZ-281, MINIGIOCO_ALCHIMISTA §5.2), come quello della
/// fusione: dal punteggio più basso, sotto il primo niente.</param>
/// <param name="ExtraBottleChance">Quante volte su una un lavoro che imbottiglia dà una boccetta in più (SNZ-281, §5.1), una per grado
/// nell'ordine di <see cref="ItemGrade"/>: fra 0 e 1, mai sotto quella del grado prima. La sorte la tira il seme dell'ospite.</param>
public sealed record CraftingParameters(
    IReadOnlyList<int> GradeExperience,
    int QuickCraftExperience,
    IReadOnlyList<int> GradeMinScores,
    IReadOnlyList<SmeltSavingParameters> SmeltSavings,
    HandworkParameters Handwork,
    IReadOnlyList<SmeltSavingParameters> GrindSavings,
    IReadOnlyList<double> ExtraBottleChance)
{
    /// <summary>Il risparmio di una fusione o di un mortaio, al più: il 30% di ogni ingrediente (MINIGIOCO_FABBRO §4.2, SNZ-274).</summary>
    public const double MostSmeltSaving = 0.30;

    /// <summary>L'esperienza del lavoro a mano che dà un oggetto di grado <paramref name="grade"/>.</summary>
    public int ExperienceOf(ItemGrade grade) => (int)grade < GradeExperience.Count ? GradeExperience[(int)grade] : 0;

    /// <summary>Quante volte su una un lavoro che imbottiglia, di grado <paramref name="grade"/>, dà una boccetta in più (SNZ-281).</summary>
    public double ExtraBottleChanceOf(ItemGrade grade) => (int)grade < ExtraBottleChance.Count ? ExtraBottleChance[(int)grade] : 0;
}

/// <summary>
/// Un gradino del risparmio della fusione (SNZ-274, §4.2) o del mortaio (SNZ-281, MINIGIOCO_ALCHIMISTA §5.2, con la stessa tabella): da
/// <paramref name="MinScore"/> in su si risparmia <paramref name="Share"/> di ogni ingrediente.
/// </summary>
/// <param name="MinScore">Il punteggio della fase da cui vale, da 1 a 100, più alto di quello del gradino prima.</param>
/// <param name="Share">La parte risparmiata, arrotondata per eccesso, in (0, <see cref="CraftingParameters.MostSmeltSaving"/>], più alta di quella del gradino prima.</param>
public sealed record SmeltSavingParameters(int MinScore, double Share);
