using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Definitions.Handwork;
using Sanzen.Core.Data.Parameters;

namespace Sanzen.Core.Rules.Crafting;

/// <summary>
/// Le regole del lavoro a mano (SNZ-274, MINIGIOCO_FABBRO §3-§6): com'è andato ogni gesto, il punteggio di ogni fase da 0 a 100, il
/// punteggio del lavoro (la media pesata delle fasi: la martellatura pesa 2, le altre 1, coi pesi in <c>parametri.json</c>), il grado
/// dell'oggetto, il minerale risparmiato dalla fusione e l'esperienza del job. Tutti i numeri vengono da <c>crafting</c> di
/// <c>parametri.json</c>; i tempi li misura chi gioca, e qui arrivano già misurati. Un lavoro in corso è <see cref="HandworkWork"/>.
/// <para>I punteggi sono interi: ogni conto si arrotonda al più vicino, e a metà in su.</para>
/// </summary>
/// <param name="crafting">I numeri del lavoro.</param>
public sealed class HandworkRules(CraftingParameters crafting)
{
    /// <summary>Il punteggio più alto di un gesto, di una fase e del lavoro; il più basso è 0.</summary>
    public const int MostScore = 100;

    // I tempi arrivano come numeri a virgola mobile: uno scarto che è sul bordo di una finestra (0,08 s) ci sta.
    private const double Tolerance = 1e-9;

    /// <summary>I numeri del lavoro.</summary>
    public CraftingParameters Parameters { get; } = crafting ?? throw new ArgumentNullException(nameof(crafting));

    private HandworkParameters Handwork => Parameters.Handwork;

    /// <summary>Quanto vale un gesto: 100 il perfetto, <c>goodScore</c> il buono, 0 il fuori.</summary>
    public int ScoreOf(HandworkHit hit) => hit switch
    {
        HandworkHit.Perfect => MostScore,
        HandworkHit.Good => Handwork.GoodScore,
        _ => 0,
    };

    /// <summary>Il mantice di una fusione nuova, col termometro a 0 (§3.1).</summary>
    public SmeltBellows NewBellows() => new(Handwork.Smelt);

    /// <summary>Quanto è pieno lo stampo (1 è la tacca del 100%) dopo aver tenuto la colata <paramref name="heldSeconds"/>, al più <c>pourSeconds</c>.</summary>
    public double PourLevel(double heldSeconds) => Math.Clamp(heldSeconds, 0, Handwork.Smelt.PourSeconds) * Handwork.Smelt.PourPerSecond;

    /// <summary>La colata lasciata a <paramref name="level"/>: perfetta in <c>pourPerfect</c>, buona in <c>pourGood</c>, se no fuori (mezzo vuoto o traboccato).</summary>
    public HandworkHit JudgePour(double level)
    {
        var smelt = Handwork.Smelt;
        return Within(level, smelt.PourPerfect) ? HandworkHit.Perfect : Within(level, smelt.PourGood) ? HandworkHit.Good : HandworkHit.Miss;
    }

    /// <summary>
    /// Il punteggio della fusione: <c>bandShare</c> il tempo nella fascia giusta sul tempo del mantice, il resto la colata (§3.1). È anche
    /// quello del risparmio (§4.2).
    /// </summary>
    public int SmeltScore(double secondsInBand, HandworkHit pour)
    {
        var smelt = Handwork.Smelt;
        var band = Math.Clamp(secondsInBand / smelt.BellowsSeconds, 0, 1) * MostScore;
        return Round((smelt.BandShare * band) + ((1 - smelt.BandShare) * ScoreOf(pour)));
    }

    /// <summary>
    /// Un colpo di martello dato <paramref name="offsetSeconds"/> prima (negativo) o dopo che l'anello tocca il segno: perfetto entro
    /// <c>perfect</c>, buono entro <c>good</c>, se no fuori; <c>null</c> è l'anello passato senza colpo (§3.2).
    /// </summary>
    public HandworkHit JudgeStrike(double? offsetSeconds)
    {
        var hammer = Handwork.Hammer;
        return offsetSeconds is not { } offset || !double.IsFinite(offset) ? HandworkHit.Miss
            : Math.Abs(offset) <= hammer.Perfect + Tolerance ? HandworkHit.Perfect
            : Math.Abs(offset) <= hammer.Good + Tolerance ? HandworkHit.Good
            : HandworkHit.Miss;
    }

    /// <summary>Il punteggio della martellatura: la media dei colpi; quelli che mancano sono fuori (§3.2).</summary>
    public int HammerScore(HammerPhaseDef phase, IReadOnlyList<HandworkHit> strikes)
    {
        ArgumentNullException.ThrowIfNull(phase);
        return MeanOf(strikes, phase.Strikes, nameof(strikes));
    }

    /// <summary>
    /// L'immersione dopo <paramref name="cooledSeconds"/> di raffreddamento: perfetta nella finestra paglia (<c>perfectSeconds</c> attorno a
    /// <c>strawSeconds</c>), buona <c>goodSeconds</c> più in là da ogni lato; prima il pezzo si crepa, dopo resta tenero: fuori.
    /// <c>null</c> è il pezzo mai immerso (§3.3).
    /// </summary>
    public HandworkHit JudgeDip(double? cooledSeconds)
    {
        var quench = Handwork.Quench;
        if (cooledSeconds is not { } seconds || !double.IsFinite(seconds))
        {
            return HandworkHit.Miss;
        }

        var offset = Math.Abs(seconds - quench.StrawSeconds);
        var perfect = quench.PerfectSeconds / 2;
        return offset <= perfect + Tolerance ? HandworkHit.Perfect
            : offset <= perfect + quench.GoodSeconds + Tolerance ? HandworkHit.Good
            : HandworkHit.Miss;
    }

    /// <summary>
    /// Il punteggio della tempra: <c>timingShare</c> il momento dell'immersione, il resto il tenere giù: pieno fino alla fine del vapore
    /// (<c>holdSeconds</c>), dimezzato se si alza prima (§3.3).
    /// </summary>
    public int QuenchScore(HandworkHit dip, double heldSeconds)
    {
        var quench = Handwork.Quench;
        var hold = heldSeconds + Tolerance >= quench.HoldSeconds ? MostScore : MostScore / 2.0;
        return Round((quench.TimingShare * ScoreOf(dip)) + ((1 - quench.TimingShare) * hold));
    }

    /// <summary>
    /// I segni di una sequenza, dal seme <paramref name="seed"/> che dà l'ospite (§3.4): dallo stesso seme gli stessi segni su ogni PC
    /// (SplitMix64, solo conti su interi).
    /// </summary>
    public static IReadOnlyList<SequenceSign> SignsOf(SequencePhaseDef phase, long seed)
    {
        ArgumentNullException.ThrowIfNull(phase);
        var state = unchecked((ulong)seed);
        var signs = new SequenceSign[phase.Prompts];
        for (var index = 0; index < signs.Length; index++)
        {
            var mixed = state += 0x9E3779B97F4A7C15UL;
            mixed = (mixed ^ (mixed >> 30)) * 0xBF58476D1CE4E5B9UL;
            mixed = (mixed ^ (mixed >> 27)) * 0x94D049BB133111EBUL;
            signs[index] = (SequenceSign)((mixed ^ (mixed >> 31)) % 4);
        }

        return signs;
    }

    /// <summary>
    /// Il segno <paramref name="pressed"/> premuto <paramref name="elapsedSeconds"/> dopo che è comparso <paramref name="shown"/>: perfetto
    /// nella prima parte della barra (<c>perfectShare</c>), buono nel resto, fuori se sbagliato, mai premuto (<c>null</c>) o a barra vuota (§3.4).
    /// </summary>
    public HandworkHit JudgePrompt(SequenceSign shown, SequenceSign? pressed, double elapsedSeconds)
    {
        var sequence = Handwork.Sequence;
        return pressed != shown || !(elapsedSeconds >= 0) ? HandworkHit.Miss
            : elapsedSeconds <= (sequence.PromptSeconds * sequence.PerfectShare) + Tolerance ? HandworkHit.Perfect
            : elapsedSeconds <= sequence.PromptSeconds + Tolerance ? HandworkHit.Good
            : HandworkHit.Miss;
    }

    /// <summary>Il punteggio della sequenza: la media dei segni; quelli che mancano sono fuori (§3.4).</summary>
    public int SequenceScore(SequencePhaseDef phase, IReadOnlyList<HandworkHit> prompts)
    {
        ArgumentNullException.ThrowIfNull(phase);
        return MeanOf(prompts, phase.Prompts, nameof(prompts));
    }

    /// <summary>Il peso di una fase nel punteggio del lavoro, quello del suo tipo in <c>parametri.json</c> (§4).</summary>
    public int WeightOf(HandworkPhaseDef phase) => phase switch
    {
        SmeltPhaseDef => Handwork.Smelt.Weight,
        HammerPhaseDef => Handwork.Hammer.Weight,
        QuenchPhaseDef => Handwork.Quench.Weight,
        SequencePhaseDef => Handwork.Sequence.Weight,
        null => throw new ArgumentNullException(nameof(phase)),
        _ => throw new ArgumentException($"Una fase senza peso: {phase.TypeName}.", nameof(phase)),
    };

    /// <summary>
    /// Il punteggio del lavoro, S: la media pesata dei punteggi delle fasi, uno per fase nell'ordine della ricetta, ognuno tenuto fra 0 e
    /// 100 (§4).
    /// </summary>
    public int TotalScore(HandworkDef handwork, IReadOnlyList<int> scores)
    {
        ArgumentNullException.ThrowIfNull(handwork);
        ArgumentNullException.ThrowIfNull(scores);
        if (scores.Count != handwork.Phases.Count)
        {
            throw new ArgumentException($"{scores.Count} punteggi per {handwork.Phases.Count} fasi.", nameof(scores));
        }

        var weights = 0;
        var sum = 0.0;
        for (var index = 0; index < scores.Count; index++)
        {
            var weight = WeightOf(handwork.Phases[index]);
            weights += weight;
            sum += weight * Math.Clamp(scores[index], 0, MostScore);
        }

        return Round(sum / weights);
    }

    /// <summary>Il grado di un lavoro dal suo punteggio: il più alto che il punteggio raggiunge; sotto ogni altro, il Comune (il pavimento, D-2).</summary>
    public ItemGrade GradeOf(int score)
    {
        var grade = ItemGrade.Common;
        foreach (var candidate in ItemGrades.All)
        {
            if ((int)candidate < Parameters.GradeMinScores.Count && score >= Parameters.GradeMinScores[(int)candidate])
            {
                grade = candidate;
            }
        }

        return grade;
    }

    /// <summary>Quanto di ogni ingrediente risparmia una fusione col punteggio <paramref name="smeltScore"/>: il gradino più alto che raggiunge, o niente (§4.2).</summary>
    public double SavingOf(int smeltScore)
    {
        var share = 0.0;
        foreach (var saving in Parameters.SmeltSavings)
        {
            if (smeltScore >= saving.MinScore)
            {
                share = saving.Share;
            }
        }

        return share;
    }

    /// <summary>
    /// I materiali che si tolgono alla colata, la fine della prima fase (§4.2, §6): quelli della ricetta meno il risparmio, arrotondato per
    /// eccesso e mai sotto 1 di ogni ingrediente. Il risparmio c'è solo se la prima fase è una fusione; <paramref name="firstPhaseScore"/> è il
    /// suo punteggio.
    /// </summary>
    public IReadOnlyList<RecipeItem> MaterialsToTake(RecipeDef recipe, int firstPhaseScore)
    {
        ArgumentNullException.ThrowIfNull(recipe);
        var share = recipe.Handwork is { StartsWithSmelt: true } ? (decimal)SavingOf(firstPhaseScore) : 0m;
        return [.. recipe.Ingredients.Select(ingredient =>
            ingredient with { Quantity = Math.Max(1, ingredient.Quantity - (int)Math.Ceiling(ingredient.Quantity * share)) })];
    }

    private int MeanOf(IReadOnlyList<HandworkHit> hits, int count, string name)
    {
        ArgumentNullException.ThrowIfNull(hits, name);
        if (hits.Count > count)
        {
            throw new ArgumentException($"{hits.Count} gesti, ne servono {count}.", name);
        }

        return Round(hits.Sum(ScoreOf) / (double)count);
    }

    private static bool Within(double value, IReadOnlyList<double> range) =>
        range.Count == 2 && value >= range[0] - Tolerance && value <= range[1] + Tolerance;

    private static int Round(double score) => (int)Math.Round(Math.Clamp(score, 0, MostScore), MidpointRounding.AwayFromZero);
}
