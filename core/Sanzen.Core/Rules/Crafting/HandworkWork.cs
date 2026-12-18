using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Definitions.Handwork;

namespace Sanzen.Core.Rules.Crafting;

/// <summary>
/// Un lavoro a mano in corso (SNZ-274, MINIGIOCO_FABBRO §4 e §6): le fasi della ricetta una dopo l'altra, coi loro punteggi. La fine della
/// prima fase è la colata: lì si tolgono i materiali, meno il risparmio. Smettere prima della colata non toglie niente e non dà niente;
/// dopo, il pezzo esce Comune con l'esperienza del clic (D-1). Un lavoro finito non dà mai meno di un Comune (D-2).
/// <para>Non tocca i contenitori: dice che cosa togliere e che cosa dare, e lo fa chi decide (l'ospite, SNZ-276).</para>
/// </summary>
public sealed class HandworkWork
{
    private readonly HandworkRules _rules;
    private readonly HandworkDef _handwork;
    private readonly List<int> _scores = [];

    /// <summary>Un lavoro a mano della ricetta <paramref name="recipe"/>, che deve avere il suo <c>handwork</c>.</summary>
    public HandworkWork(RecipeDef recipe, HandworkRules rules)
    {
        ArgumentNullException.ThrowIfNull(recipe);
        _rules = rules ?? throw new ArgumentNullException(nameof(rules));
        _handwork = recipe.Handwork ?? throw new ArgumentException($"La ricetta {recipe.Id.Value} non si lavora a mano.", nameof(recipe));
        Recipe = recipe;
    }

    /// <summary>La ricetta.</summary>
    public RecipeDef Recipe { get; }

    /// <summary>La fase in corso, dalla prima (0); quando il lavoro è finito, il numero delle fasi.</summary>
    public int PhaseIndex => _scores.Count;

    /// <summary>La fase in corso; <c>null</c> a lavoro finito.</summary>
    public HandworkPhaseDef? CurrentPhase => PhaseIndex < _handwork.Phases.Count ? _handwork.Phases[PhaseIndex] : null;

    /// <summary>Vero dopo la colata, la fine della prima fase: i materiali sono stati tolti.</summary>
    public bool IsPoured => _scores.Count > 0;

    /// <summary>Vero quando tutte le fasi hanno il loro punteggio.</summary>
    public bool IsComplete => _scores.Count == _handwork.Phases.Count;

    /// <summary>I punteggi delle fasi finite, fra 0 e 100.</summary>
    public IReadOnlyList<int> Scores => _scores;

    /// <summary>
    /// La fase in corso finisce col punteggio <paramref name="score"/>, tenuto fra 0 e 100. Se è la prima, è la colata, e l'esito sono i
    /// materiali da togliere (<see cref="HandworkRules.MaterialsToTake"/>); se no non si toglie niente.
    /// </summary>
    public IReadOnlyList<RecipeItem> CompletePhase(int score)
    {
        if (IsComplete)
        {
            throw new InvalidOperationException("Il lavoro è già finito.");
        }

        var kept = Math.Clamp(score, 0, HandworkRules.MostScore);
        _scores.Add(kept);
        return _scores.Count == 1 ? _rules.MaterialsToTake(Recipe, kept) : [];
    }

    /// <summary>Il lavoro finito: il punteggio, il grado (da Comune in su) e l'esperienza del grado.</summary>
    public HandworkOutcome Finish()
    {
        if (!IsComplete)
        {
            throw new InvalidOperationException($"Il lavoro è alla fase {PhaseIndex + 1} di {_handwork.Phases.Count}.");
        }

        var score = _rules.TotalScore(_handwork, _scores);
        var grade = _rules.GradeOf(score);
        return new HandworkOutcome(true, grade, score, _rules.Parameters.ExperienceOf(grade));
    }

    /// <summary>
    /// Il lavoro smesso (§6): prima della colata niente (<see cref="HandworkOutcome.Nothing"/>); dopo, il pezzo si finisce come Comune,
    /// con l'esperienza del clic. Un lavoro già finito finisce come <see cref="Finish"/>.
    /// </summary>
    public HandworkOutcome Abandon() =>
        IsComplete ? Finish()
        : IsPoured ? new HandworkOutcome(true, ItemGrade.Common, null, _rules.Parameters.QuickCraftExperience)
        : HandworkOutcome.Nothing;
}
