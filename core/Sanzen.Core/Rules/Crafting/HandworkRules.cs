using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Definitions.Handwork;
using Sanzen.Core.Data.Parameters;

namespace Sanzen.Core.Rules.Crafting;

/// <summary>
/// Le regole del lavoro a mano (SNZ-274, MINIGIOCO_FABBRO §3-§6): com'è andato ogni gesto, il punteggio di ogni fase da 0 a 100, il
/// punteggio del lavoro (la media pesata delle fasi: la martellatura pesa 2, le altre 1, coi pesi in <c>parametri.json</c>), il grado
/// dell'oggetto, il minerale risparmiato dalla fusione e l'esperienza del job. Tutti i numeri vengono da <c>crafting</c> di
/// <c>parametri.json</c>; i tempi li misura chi gioca, e qui arrivano già misurati. Un lavoro in corso è <see cref="HandworkWork"/>.
/// <para>Le fasi dell'alchimista (SNZ-281, MINIGIOCO_ALCHIMISTA §3-§5) sono tre tipi in più, con le stesse regole: il mortaio
/// (<see cref="GrindPhaseDef"/>), che dà il risparmio come la fusione, il calderone (<see cref="BrewPhaseDef"/>), che pesa il doppio, e
/// l'alambicco (<see cref="DistillPhaseDef"/>), che imbottiglia: col grado alto dà una boccetta in più, a sorte dal seme dell'ospite.</para>
/// <para>I punteggi sono interi: ogni conto si arrotonda al più vicino, e a metà in su.</para>
/// </summary>
/// <param name="crafting">I numeri del lavoro.</param>
public sealed class HandworkRules(CraftingParameters crafting)
{
    /// <summary>Il punteggio più alto di un gesto, di una fase e del lavoro; il più basso è 0.</summary>
    public const int MostScore = 100;

    /// <summary>I prodotti in più di un lavoro che imbottiglia, al più: una boccetta (MINIGIOCO_ALCHIMISTA §5.1).</summary>
    public const int MostExtraProducts = 1;

    // I tempi arrivano come numeri a virgola mobile: uno scarto che è sul bordo di una finestra (0,08 s) ci sta.
    private const double Tolerance = 1e-9;

    // Le due sorti che vengono dal seme dell'ospite, ognuna col suo sale: la durata della testa all'alambicco e la boccetta in più.
    private const ulong HeadSalt = 0x5A4E_0281_0000_0001UL;
    private const ulong BottleSalt = 0x5A4E_0281_0000_0002UL;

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

    /// <summary>
    /// Una pressione sul mortaio <paramref name="offsetSeconds"/> prima (negativo) o dopo il battito del pestello (SNZ-281, MINIGIOCO_ALCHIMISTA
    /// §3.1): perfetta entro <c>perfect</c>, buona entro <c>good</c>, se no fuori (uno schizzo); <c>null</c> è il battito senza pressione. Ogni
    /// battito si giudica con la prima pressione della sua metà della cadenza, quindi premere a raffica spreca il battito.
    /// </summary>
    public HandworkHit JudgeBeat(double? offsetSeconds)
    {
        var grind = Handwork.Grind;
        return offsetSeconds is not { } offset || !double.IsFinite(offset) ? HandworkHit.Miss
            : Math.Abs(offset) <= grind.Perfect + Tolerance ? HandworkHit.Perfect
            : Math.Abs(offset) <= grind.Good + Tolerance ? HandworkHit.Good
            : HandworkHit.Miss;
    }

    /// <summary>Il punteggio del mortaio: la media dei battiti; quelli che mancano sono fuori (§3.1). È anche quello del risparmio (§5.2).</summary>
    public int GrindScore(GrindPhaseDef phase, IReadOnlyList<HandworkHit> beats)
    {
        ArgumentNullException.ThrowIfNull(phase);
        return MeanOf(beats, phase.Beats, nameof(beats));
    }

    /// <summary>Il calderone di una fase nuova, col termometro a 0 e al primo stadio (§3.2).</summary>
    public BrewCauldron NewCauldron(BrewPhaseDef phase)
    {
        ArgumentNullException.ThrowIfNull(phase);
        return new BrewCauldron(Handwork.Brew, phase);
    }

    /// <summary>
    /// Il punteggio del calderone (§3.2): <c>heatShare</c> il tempo col calore nella fascia dello stadio, il resto il tempo con la mescolata
    /// nella sua, tutti e due sul tempo di tutti gli stadi.
    /// </summary>
    public int BrewScore(BrewPhaseDef phase, double secondsHeatInBand, double secondsStirInBand)
    {
        ArgumentNullException.ThrowIfNull(phase);
        var brew = Handwork.Brew;
        var total = BrewSeconds(phase);
        var heat = Math.Clamp(secondsHeatInBand / total, 0, 1) * MostScore;
        var stir = Math.Clamp(secondsStirInBand / total, 0, 1) * MostScore;
        return Round((brew.HeatShare * heat) + ((1 - brew.HeatShare) * stir));
    }

    /// <summary>Quanto dura il calderone: tutti i suoi stadi (§3.2).</summary>
    public double BrewSeconds(BrewPhaseDef phase)
    {
        ArgumentNullException.ThrowIfNull(phase);
        return phase.Heat.Count * Handwork.Brew.StageSeconds;
    }

    /// <summary>
    /// Il colore del liquido allo stadio <paramref name="stage"/> del calderone (§3.2, SNZ-283), <c>#rrggbb</c>: quello della pozione
    /// <paramref name="product"/> (<see cref="ItemDef.BrewColors"/>, l'ultimo anche per gli stadi in più) o, se non ne ha, quello di
    /// <c>crafting.handwork.brew.colors</c>. Lo stesso su ogni PC, così chi guarda vede il colore di chi lavora.
    /// </summary>
    public string BrewColorOf(ItemDef? product, int stage)
    {
        var colors = product?.BrewColors is { Count: > 0 } own ? own : Handwork.Brew.Colors;
        return colors[Math.Clamp(stage, 0, colors.Count - 1)];
    }

    /// <summary>
    /// Gli stadi del calderone di un lavoro <paramref name="handwork"/> (§3.2, SNZ-283): quelli della sua fase più lunga del calderone, 0 se non ne
    /// ha. Uno stadio che si mostra agli altri va da 0 a questo numero escluso.
    /// </summary>
    public static int BrewStagesOf(HandworkDef handwork)
    {
        ArgumentNullException.ThrowIfNull(handwork);
        return handwork.Phases.OfType<BrewPhaseDef>().Select(brew => brew.Heat.Count).DefaultIfEmpty(0).Max();
    }

    /// <summary>
    /// Quanto dura la testa all'alambicco, dentro <c>headSeconds</c> (§3.3): la decide il seme <paramref name="seed"/> dell'ospite, quindi è la
    /// stessa su ogni PC.
    /// </summary>
    public double HeadSecondsOf(long seed)
    {
        var head = Handwork.Distill.HeadSeconds;
        return head[0] + (UnitOf(seed, HeadSalt) * (head[1] - head[0]));
    }

    /// <summary>
    /// Il taglio d'inizio, la boccetta messa sotto il becco <paramref name="offsetSeconds"/> dopo che le gocce si fanno limpide (§3.3):
    /// perfetto entro <c>cutPerfect</c>, buono entro <c>cutGood</c>; prima entra la testa, oltre è tardi: fuori. <c>null</c> è il taglio mai fatto.
    /// </summary>
    public HandworkHit JudgeStartCut(double? offsetSeconds)
    {
        var distill = Handwork.Distill;
        return offsetSeconds is not { } offset || !double.IsFinite(offset) || offset < -Tolerance ? HandworkHit.Miss
            : offset <= distill.CutPerfect + Tolerance ? HandworkHit.Perfect
            : offset <= distill.CutGood + Tolerance ? HandworkHit.Good
            : HandworkHit.Miss;
    }

    /// <summary>
    /// Il taglio di fine, la boccetta tolta <paramref name="offsetSeconds"/> prima (negativo) o dopo che le gocce tornano torbide (§3.3):
    /// perfetto entro <c>cutPerfect</c>, buono entro <c>cutGood</c>, prima o dopo; oltre, troppo presto o con la coda dentro: fuori.
    /// <c>null</c> è il taglio mai fatto, quando dopo <c>cutTimeout</c> la fase va avanti da sola.
    /// </summary>
    public HandworkHit JudgeEndCut(double? offsetSeconds)
    {
        var distill = Handwork.Distill;
        return offsetSeconds is not { } offset || !double.IsFinite(offset) ? HandworkHit.Miss
            : Math.Abs(offset) <= distill.CutPerfect + Tolerance ? HandworkHit.Perfect
            : Math.Abs(offset) <= distill.CutGood + Tolerance ? HandworkHit.Good
            : HandworkHit.Miss;
    }

    /// <summary>Quanto è piena la boccetta (1 è la linea del 100%) dopo aver tenuto Lavora <paramref name="heldSeconds"/> (§3.3); oltre 1 trabocca.</summary>
    public double FillLevel(double heldSeconds) => double.IsFinite(heldSeconds) ? Math.Max(0, heldSeconds) * Handwork.Distill.FillPerSecond : 0;

    /// <summary>La boccetta lasciata a <paramref name="level"/>: perfetta in <c>fillPerfect</c>, buona in <c>fillGood</c>, se no fuori (mezza vuota o traboccata).</summary>
    public HandworkHit JudgeFill(double level)
    {
        var distill = Handwork.Distill;
        return Within(level, distill.FillPerfect) ? HandworkHit.Perfect : Within(level, distill.FillGood) ? HandworkHit.Good : HandworkHit.Miss;
    }

    /// <summary>Il punteggio dell'alambicco: <c>cutShare</c> ognuno dei due tagli, il resto il riempimento (§3.3).</summary>
    public int DistillScore(HandworkHit startCut, HandworkHit endCut, HandworkHit fill)
    {
        var share = Handwork.Distill.CutShare;
        return Round((share * ScoreOf(startCut)) + (share * ScoreOf(endCut)) + ((1 - (2 * share)) * ScoreOf(fill)));
    }

    /// <summary>
    /// Quanti prodotti in più dà un lavoro <paramref name="handwork"/> finito di grado <paramref name="grade"/> (MINIGIOCO_ALCHIMISTA §5.1): solo
    /// uno che imbottiglia (<see cref="HandworkDef.Bottles"/>), e allora una boccetta con la sorte del grado (<c>extraBottleChance</c>: col Fine
    /// una volta su due, col Capolavoro sempre), tirata dal seme <paramref name="seed"/> dell'ospite.
    /// </summary>
    public int ExtraProductsOf(HandworkDef handwork, ItemGrade grade, long seed)
    {
        ArgumentNullException.ThrowIfNull(handwork);
        return handwork.Bottles && UnitOf(seed, BottleSalt) < Parameters.ExtraBottleChanceOf(grade) ? MostExtraProducts : 0;
    }

    /// <summary>Il peso di una fase nel punteggio del lavoro, quello del suo tipo in <c>parametri.json</c> (§4).</summary>
    public int WeightOf(HandworkPhaseDef phase) => phase switch
    {
        SmeltPhaseDef => Handwork.Smelt.Weight,
        HammerPhaseDef => Handwork.Hammer.Weight,
        QuenchPhaseDef => Handwork.Quench.Weight,
        SequencePhaseDef => Handwork.Sequence.Weight,
        GrindPhaseDef => Handwork.Grind.Weight,
        BrewPhaseDef => Handwork.Brew.Weight,
        DistillPhaseDef => Handwork.Distill.Weight,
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

    /// <summary>
    /// La qualità del lavoro fin qui (SNZ-377, la barra degli step): la media pesata dei punteggi delle fasi già finite, le prime
    /// <c>scores.Count</c> della ricetta, come <see cref="TotalScore"/>; <c>null</c> prima della fine della prima fase.
    /// </summary>
    public int? QualityOf(HandworkDef handwork, IReadOnlyList<int> scores)
    {
        ArgumentNullException.ThrowIfNull(handwork);
        ArgumentNullException.ThrowIfNull(scores);
        if (scores.Count > handwork.Phases.Count)
        {
            throw new ArgumentException($"{scores.Count} punteggi per {handwork.Phases.Count} fasi.", nameof(scores));
        }

        if (scores.Count == 0)
        {
            return null;
        }

        var weights = 0;
        var sum = 0.0;
        for (var index = 0; index < scores.Count; index++)
        {
            var weight = WeightOf(handwork.Phases[index]);
            weights += weight;
            sum += weight * Math.Clamp(scores[index], 0, MostScore);
        }

        return weights > 0 ? Round(sum / weights) : null;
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
    public double SavingOf(int smeltScore) => SavingOf(Parameters.SmeltSavings, smeltScore);

    /// <summary>
    /// Quanto di ogni ingrediente risparmia la fase <paramref name="phase"/> col punteggio <paramref name="score"/>: la fusione con
    /// <c>smeltSavings</c>, il mortaio con <c>grindSavings</c> (SNZ-281, MINIGIOCO_ALCHIMISTA §5.2), le altre niente.
    /// </summary>
    public double SavingOf(HandworkPhaseDef phase, int score) => phase switch
    {
        SmeltPhaseDef => SavingOf(Parameters.SmeltSavings, score),
        GrindPhaseDef => SavingOf(Parameters.GrindSavings, score),
        null => throw new ArgumentNullException(nameof(phase)),
        _ => 0,
    };

    /// <summary>
    /// I materiali che si tolgono alla colata, la fine della prima fase (§4.2, §6): quelli della ricetta meno il risparmio, arrotondato per
    /// eccesso e mai sotto 1 di ogni ingrediente. Il risparmio c'è solo se la prima fase è una fusione o, all'alchimista, il mortaio, col suo
    /// versamento nel calderone (SNZ-281); <paramref name="firstPhaseScore"/> è il suo punteggio.
    /// </summary>
    public IReadOnlyList<RecipeItem> MaterialsToTake(RecipeDef recipe, int firstPhaseScore)
    {
        ArgumentNullException.ThrowIfNull(recipe);
        var share = recipe.Handwork is { StartsWithSaving: true } handwork ? (decimal)SavingOf(handwork.Phases[0], firstPhaseScore) : 0m;
        return [.. recipe.Ingredients.Select(ingredient =>
            ingredient with { Quantity = Math.Max(1, ingredient.Quantity - (int)Math.Ceiling(ingredient.Quantity * share)) })];
    }

    /// <summary>
    /// Il punteggio di una fase dai gesti che dice chi gioca (SNZ-275, §6): lo calcola chi decide, con le regole di ogni tipo di fase.
    /// <c>null</c> se i numeri non sono possibili: i gesti non sono quanti ne ha la fase, un gesto che non esiste, i secondi che non sono un
    /// numero, negativi o (nella fusione) più lunghi del mantice.
    /// </summary>
    public int? ScoreOf(HandworkPhaseDef phase, HandworkPhaseReport report)
    {
        ArgumentNullException.ThrowIfNull(phase);
        if (report?.Hits is not { } hits || !IsPossible(phase, report))
        {
            return null;
        }

        return phase switch
        {
            SmeltPhaseDef => SmeltScore(report.Seconds, hits[0]),
            HammerPhaseDef hammer => HammerScore(hammer, hits),
            QuenchPhaseDef => QuenchScore(hits[0], report.Seconds),
            SequencePhaseDef sequence => SequenceScore(sequence, hits),
            GrindPhaseDef grind => GrindScore(grind, hits),
            BrewPhaseDef brew => BrewScore(brew, report.Seconds, report.StirSeconds),
            DistillPhaseDef => DistillScore(hits[0], hits[1], hits[2]),
            _ => null,
        };
    }

    /// <summary>
    /// Quanto dura almeno una fase giocata coi gesti di <paramref name="report"/> (SNZ-275, §6: niente fasi saltate). È il meno che serve
    /// a chi gioca davvero, contando ogni gesto riuscito al primo istante della sua finestra:
    /// <list type="bullet">
    /// <item>fusione: tutto il mantice, e per una colata non fuori il tempo di riempire lo stampo fino all'inizio di <c>pourGood</c>;</item>
    /// <item>martellatura: ogni colpo non fuori dopo <c>ringSeconds − good</c> dal suo anello, e le pause fra i segni;</item>
    /// <item>tempra: un'immersione non fuori all'inizio della finestra buona, e i secondi tenuti giù, fino a <c>holdSeconds</c>;</item>
    /// <item>sequenza: le pause fra i segni (un segno si può premere appena compare);</item>
    /// <item>mortaio (SNZ-281): la cadenza dal primo all'ultimo battito, che non si accorcia;</item>
    /// <item>calderone: tutti i suoi stadi;</item>
    /// <item>alambicco: la testa più corta fino a un taglio d'inizio non fuori, o fino a un taglio di fine non fuori (la fine del cuore meno
    /// <c>cutGood</c>), e per un riempimento non fuori il tempo di riempire la boccetta fino all'inizio di <c>fillGood</c>.</item>
    /// </list>
    /// Chi decide misura col suo orologio, da quando ha risposto alla fase prima: il ritardo della rete allunga, non accorcia.
    /// </summary>
    public double LeastSeconds(HandworkPhaseDef phase, HandworkPhaseReport report)
    {
        ArgumentNullException.ThrowIfNull(phase);
        ArgumentNullException.ThrowIfNull(report);
        var hits = report.Hits ?? [];
        switch (phase)
        {
            case SmeltPhaseDef:
                var smelt = Handwork.Smelt;
                var poured = hits.Count > 0 && hits[0] != HandworkHit.Miss ? smelt.PourGood[0] / smelt.PourPerSecond : 0;
                return smelt.BellowsSeconds + poured;
            case HammerPhaseDef hammerPhase:
                var hammer = Handwork.Hammer;
                var struck = 0.0;
                for (var index = 0; index < hits.Count; index++)
                {
                    struck += hits[index] == HandworkHit.Miss ? 0 : hammer.RingSeconds - hammer.Good;
                }

                return struck + (Math.Max(0, hammerPhase.Strikes - 1) * hammer.PauseSeconds);
            case QuenchPhaseDef:
                var quench = Handwork.Quench;
                var dipped = hits.Count > 0 && hits[0] != HandworkHit.Miss ? Math.Max(0, quench.StrawSeconds - (quench.PerfectSeconds / 2) - quench.GoodSeconds) : 0;
                var held = double.IsFinite(report.Seconds) ? Math.Clamp(report.Seconds, 0, quench.HoldSeconds) : 0;
                return dipped + held;
            case SequencePhaseDef sequencePhase:
                return Math.Max(0, sequencePhase.Prompts - 1) * Handwork.Sequence.PauseSeconds;
            case GrindPhaseDef grindPhase:
                return Math.Max(0, grindPhase.Beats - 1) * Handwork.Grind.BeatSeconds;
            case BrewPhaseDef brewPhase:
                return BrewSeconds(brewPhase);
            case DistillPhaseDef:
                var distill = Handwork.Distill;
                var head = distill.HeadSeconds[0];
                var cut = hits.Count > 1 && hits[1] != HandworkHit.Miss ? head + distill.HeartSeconds - distill.CutGood
                    : hits.Count > 0 && hits[0] != HandworkHit.Miss ? head
                    : 0;
                var filled = hits.Count > 2 && hits[2] != HandworkHit.Miss ? distill.FillGood[0] / distill.FillPerSecond : 0;
                return cut + filled;
            default:
                throw new ArgumentException($"Una fase senza durata: {phase.TypeName}.", nameof(phase));
        }
    }

    // I gesti sono quanti ne ha la fase, ognuno un gesto che esiste, e i secondi un numero possibile.
    private bool IsPossible(HandworkPhaseDef phase, HandworkPhaseReport report)
    {
        var expected = phase switch
        {
            HammerPhaseDef hammer => hammer.Strikes,
            SequencePhaseDef sequence => sequence.Prompts,
            GrindPhaseDef grind => grind.Beats,
            BrewPhaseDef => 0,
            DistillPhaseDef => 3,
            _ => 1,
        };
        if (report.Hits.Count != expected || !double.IsFinite(report.Seconds) || report.Seconds < 0
            || !double.IsFinite(report.StirSeconds) || report.StirSeconds < 0)
        {
            return false;
        }

        if (phase is BrewPhaseDef brew)
        {
            var most = BrewSeconds(brew) + Tolerance;
            return report.Seconds <= most && report.StirSeconds <= most;
        }

        for (var index = 0; index < report.Hits.Count; index++)
        {
            if (!Enum.IsDefined(report.Hits[index]))
            {
                return false;
            }
        }

        return phase is not SmeltPhaseDef || report.Seconds <= Handwork.Smelt.BellowsSeconds + Tolerance;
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

    private static double SavingOf(IReadOnlyList<SmeltSavingParameters> savings, int score)
    {
        var share = 0.0;
        foreach (var saving in savings)
        {
            if (score >= saving.MinScore)
            {
                share = saving.Share;
            }
        }

        return share;
    }

    // Un numero in [0, 1) dal seme dell'ospite e dal sale di una sorte (SplitMix64, solo conti su interi): lo stesso su ogni PC.
    private static double UnitOf(long seed, ulong salt)
    {
        var mixed = unchecked((ulong)seed + salt + 0x9E3779B97F4A7C15UL);
        mixed = (mixed ^ (mixed >> 30)) * 0xBF58476D1CE4E5B9UL;
        mixed = (mixed ^ (mixed >> 27)) * 0x94D049BB133111EBUL;
        mixed ^= mixed >> 31;
        return (mixed >> 11) * (1.0 / (1UL << 53));
    }

    private static bool Within(double value, IReadOnlyList<double> range) =>
        range.Count == 2 && value >= range[0] - Tolerance && value <= range[1] + Tolerance;

    private static int Round(double score) => (int)Math.Round(Math.Clamp(score, 0, MostScore), MidpointRounding.AwayFromZero);
}
