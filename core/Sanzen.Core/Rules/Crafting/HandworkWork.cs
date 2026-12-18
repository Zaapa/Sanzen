using System.Globalization;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Definitions.Handwork;

namespace Sanzen.Core.Rules.Crafting;

/// <summary>
/// Un lavoro a mano in corso (SNZ-274, MINIGIOCO_FABBRO §4 e §6): le fasi della ricetta una dopo l'altra, coi loro punteggi. La fine della
/// prima fase è la colata: lì si tolgono i materiali, meno il risparmio. Smettere prima della colata non toglie niente e non dà niente;
/// dopo, il pezzo esce Comune con l'esperienza del clic (D-1). Un lavoro finito non dà mai meno di un Comune (D-2).
/// <para>Non tocca i contenitori: dice che cosa togliere e che cosa dare, e lo fa chi decide (l'ospite, SNZ-275: <see cref="Pour(HandworkPhaseReport, double)"/> e <see cref="Finish(IReadOnlyList{HandworkPhaseReport}, double)"/> coi tempi misurati da lui).</para>
/// </summary>
public sealed class HandworkWork
{
    // I secondi misurati da chi decide e il minimo delle regole si confrontano a meno di un microsecondo.
    private const double Tolerance = 1e-6;

    private readonly HandworkRules _rules;
    private readonly HandworkDef _handwork;
    private readonly List<int> _scores = [];

    /// <summary>
    /// Un lavoro a mano della ricetta <paramref name="recipe"/>, che deve avere il suo <c>handwork</c>, col seme <paramref name="seed"/> che
    /// l'ospite ha dato a chi gioca: decide la boccetta in più di un lavoro che imbottiglia (SNZ-281). Il seme lo tira sempre chi decide, e non
    /// ha un valore di ripiego (SNZ-283): un lavoro senza il suo seme avrebbe sempre la stessa sorte.
    /// </summary>
    public HandworkWork(RecipeDef recipe, HandworkRules rules, long seed)
    {
        ArgumentNullException.ThrowIfNull(recipe);
        _rules = rules ?? throw new ArgumentNullException(nameof(rules));
        _handwork = recipe.Handwork ?? throw new ArgumentException($"La ricetta {recipe.Id.Value} non si lavora a mano.", nameof(recipe));
        Recipe = recipe;
        Seed = seed;
    }

    /// <summary>La ricetta.</summary>
    public RecipeDef Recipe { get; }

    /// <summary>Il seme del lavoro, quello che l'ospite ha dato a chi gioca.</summary>
    public long Seed { get; }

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

    /// <summary>
    /// La colata, come la decide chi decide (SNZ-275, §6): la prima fase finisce coi gesti di <paramref name="report"/>, giocata in
    /// <paramref name="seconds"/> secondi misurati col suo orologio. Il punteggio lo calcolano le regole; se i gesti non sono possibili o la
    /// fase è durata meno del suo minimo (<see cref="HandworkRules.LeastSeconds"/>), il no è <see cref="CraftingErrorCodes.HandworkRejected"/> e
    /// il lavoro resta com'era. Se no l'esito sono i materiali da togliere, come <see cref="CompletePhase"/>.
    /// </summary>
    public Result<IReadOnlyList<RecipeItem>> Pour(HandworkPhaseReport report, double seconds)
    {
        if (IsPoured)
        {
            return Result<IReadOnlyList<RecipeItem>>.Failure([new Error(CraftingErrorCodes.HandworkNotOpen, $"{Recipe.Id.Value}: la colata c'è già stata")]);
        }

        var phase = _handwork.Phases[0];
        if (Judge(phase, report, seconds) is { } refused)
        {
            return Result<IReadOnlyList<RecipeItem>>.Failure([refused]);
        }

        return Result<IReadOnlyList<RecipeItem>>.Success(CompletePhase(_rules.ScoreOf(phase, report)!.Value));
    }

    /// <summary>
    /// La fine, come la decide chi decide (SNZ-275, §6): le fasi dopo la colata finiscono coi gesti di <paramref name="reports"/>, uno per
    /// fase e in ordine, giocate tutte in <paramref name="seconds"/> secondi dalla colata, misurati col suo orologio. Se manca una fase, ce
    /// n'è una in più, un gesto non è possibile o le fasi sono durate meno dei loro minimi messi insieme, il no è
    /// <see cref="CraftingErrorCodes.HandworkRejected"/> e il lavoro resta com'era; se no è <see cref="Finish()"/>.
    /// </summary>
    public Result<HandworkOutcome> Finish(IReadOnlyList<HandworkPhaseReport> reports, double seconds)
    {
        ArgumentNullException.ThrowIfNull(reports);
        if (!IsPoured)
        {
            return Result<HandworkOutcome>.Failure([new Error(CraftingErrorCodes.HandworkNotOpen, $"{Recipe.Id.Value}: prima viene la colata")]);
        }

        var left = _handwork.Phases.Count - PhaseIndex;
        if (reports.Count != left)
        {
            return Result<HandworkOutcome>.Failure([new Error(CraftingErrorCodes.HandworkRejected, $"{Recipe.Id.Value}: {reports.Count} fasi, ne restano {left}")]);
        }

        var scores = new int[left];
        var least = 0.0;
        for (var index = 0; index < left; index++)
        {
            var phase = _handwork.Phases[PhaseIndex + index];
            if (reports[index] is not { } report || _rules.ScoreOf(phase, report) is not { } score)
            {
                return Result<HandworkOutcome>.Failure([new Error(CraftingErrorCodes.HandworkRejected, $"{Recipe.Id.Value}: la fase {PhaseIndex + index + 1} ({phase.TypeName}) non è possibile")]);
            }

            scores[index] = score;
            least += _rules.LeastSeconds(phase, report);
        }

        if (TooFast(seconds, least) is { } fast)
        {
            return Result<HandworkOutcome>.Failure([fast]);
        }

        foreach (var score in scores)
        {
            CompletePhase(score);
        }

        return Result<HandworkOutcome>.Success(Finish());
    }

    /// <summary>
    /// Il lavoro finito: il punteggio, il grado (da Comune in su), l'esperienza del grado e, se imbottiglia, la boccetta in più del grado
    /// (<see cref="HandworkRules.ExtraProductsOf"/>).
    /// </summary>
    public HandworkOutcome Finish()
    {
        if (!IsComplete)
        {
            throw new InvalidOperationException($"Il lavoro è alla fase {PhaseIndex + 1} di {_handwork.Phases.Count}.");
        }

        var score = _rules.TotalScore(_handwork, _scores);
        var grade = _rules.GradeOf(score);
        return new HandworkOutcome(true, grade, score, _rules.Parameters.ExperienceOf(grade), _rules.ExtraProductsOf(_handwork, grade, Seed));
    }

    /// <summary>
    /// Il lavoro smesso (§6): prima della colata niente (<see cref="HandworkOutcome.Nothing"/>); dopo, il pezzo si finisce come Comune,
    /// con l'esperienza del clic. Un lavoro già finito finisce come <see cref="Finish"/>.
    /// </summary>
    public HandworkOutcome Abandon() =>
        IsComplete ? Finish()
        : IsPoured ? new HandworkOutcome(true, ItemGrade.Common, null, _rules.Parameters.QuickCraftExperience)
        : HandworkOutcome.Nothing;

    // Il no di una fase sola: i gesti non possibili, o troppo in fretta.
    private Error? Judge(HandworkPhaseDef phase, HandworkPhaseReport report, double seconds) =>
        report is null || _rules.ScoreOf(phase, report) is null
            ? new Error(CraftingErrorCodes.HandworkRejected, $"{Recipe.Id.Value}: la fase {PhaseIndex + 1} ({phase.TypeName}) non è possibile")
            : TooFast(seconds, _rules.LeastSeconds(phase, report));

    private Error? TooFast(double seconds, double least) =>
        double.IsFinite(seconds) && seconds + Tolerance >= least
            ? null
            : new Error(CraftingErrorCodes.HandworkRejected, string.Create(CultureInfo.InvariantCulture, $"{Recipe.Id.Value}: {seconds:0.###} s, ne servono almeno {least:0.###}"));
}
