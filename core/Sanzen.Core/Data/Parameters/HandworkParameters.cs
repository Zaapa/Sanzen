using Sanzen.Core.Data.Definitions.Handwork;

namespace Sanzen.Core.Data.Parameters;

/// <summary>
/// I numeri del lavoro a mano (<c>crafting.handwork</c> in <c>parametri.json</c>, SNZ-274, MINIGIOCO_FABBRO §3 e §5.3), comuni a ogni fase
/// di un tipo. Le fasi di una ricetta e i loro colpi o segni stanno nella ricetta (<c>handwork</c> di <c>ricette.json</c>).
/// </summary>
/// <param name="StepSeconds">Il passaggio della camera da una postazione all'altra; maggiore di 0.</param>
/// <param name="NoticeSeconds">
/// L'avviso fra due momenti (SNZ-338): all'inizio di ogni fase e fra il mantice e la colata si dice che cosa viene dopo, e per tanto i
/// comandi non contano; maggiore di 0.
/// </param>
/// <param name="ResultSeconds">Il riquadro dell'esito; maggiore di 0.</param>
/// <param name="GoodScore">Il punteggio di un colpo, di un segno o di un momento «buono» (il perfetto vale 100, il fuori 0), da 1 a 99.</param>
/// <param name="Smelt">La fusione.</param>
/// <param name="Hammer">La martellatura.</param>
/// <param name="Quench">La tempra.</param>
/// <param name="Sequence">La sequenza a tempo.</param>
/// <param name="Grind">Il mortaio dell'alchimista (SNZ-281, MINIGIOCO_ALCHIMISTA §3.1).</param>
/// <param name="Brew">Il calderone (§3.2).</param>
/// <param name="Distill">L'alambicco (§3.3).</param>
public sealed record HandworkParameters(
    double StepSeconds,
    double NoticeSeconds,
    double ResultSeconds,
    int GoodScore,
    HandworkSmeltParameters Smelt,
    HandworkHammerParameters Hammer,
    HandworkQuenchParameters Quench,
    HandworkSequenceParameters Sequence,
    HandworkGrindParameters Grind,
    HandworkBrewParameters Brew,
    HandworkDistillParameters Distill);

/// <summary>La fusione (§3.1): il mantice tiene il termometro nella fascia, poi la colata riempie lo stampo fino alla tacca.</summary>
/// <param name="BellowsSeconds">Quanto dura il mantice; maggiore di 0.</param>
/// <param name="HeatPerPress">Quanto sale il termometro a ogni pressione, in parti della scala (da 0 a 1); in (0, 1].</param>
/// <param name="HeatLossPerSecond">Quanto scende da solo, al secondo; maggiore di 0.</param>
/// <param name="Band">La fascia giusta, [da, a] dentro [0, 1].</param>
/// <param name="PourSeconds">Quanto si può tenere la colata, al più; maggiore di 0.</param>
/// <param name="PourPerSecond">Quanto si riempie lo stampo al secondo; maggiore di 0.</param>
/// <param name="PourGood">Dove lasciare per una colata buona, [da, a], con 0 ≤ da &lt; a.</param>
/// <param name="PourPerfect">Dove lasciare per una colata perfetta, [da, a] dentro <paramref name="PourGood"/>.</param>
/// <param name="BandShare">Quanto pesa nel punteggio il tempo nella fascia (il resto è la colata); in [0, 1].</param>
/// <param name="Weight">Il peso della fase nel punteggio del lavoro; da 1.</param>
public sealed record HandworkSmeltParameters(
    double BellowsSeconds,
    double HeatPerPress,
    double HeatLossPerSecond,
    IReadOnlyList<double> Band,
    double PourSeconds,
    double PourPerSecond,
    IReadOnlyList<double> PourGood,
    IReadOnlyList<double> PourPerfect,
    double BandShare,
    int Weight);

/// <summary>La martellatura (§3.2): l'anello si stringe sul segno e si colpisce quando lo tocca.</summary>
/// <param name="RingSeconds">Quanto ci mette l'anello a toccare il segno; maggiore di 0.</param>
/// <param name="PauseSeconds">La pausa fra due segni; maggiore di 0.</param>
/// <param name="Perfect">Lo scarto di un colpo perfetto, in secondi, prima o dopo; maggiore di 0.</param>
/// <param name="Good">Lo scarto di un colpo buono; più largo di <paramref name="Perfect"/>, al più <paramref name="RingSeconds"/>.</param>
/// <param name="Weight">Il peso della fase nel punteggio del lavoro; da 1.</param>
public sealed record HandworkHammerParameters(double RingSeconds, double PauseSeconds, double Perfect, double Good, int Weight);

/// <summary>La tempra (§3.3): immergere quando il colore è paglia, poi tenere giù finché il vapore si ferma.</summary>
/// <param name="CoolSeconds">Quanto ci mette il pezzo a raffreddarsi dal rosso al grigio; maggiore di 0.</param>
/// <param name="StrawSeconds">Il centro della finestra paglia, dall'inizio del raffreddamento; in (0, <paramref name="CoolSeconds"/>).</param>
/// <param name="PerfectSeconds">La finestra perfetta, intera, attorno a <paramref name="StrawSeconds"/>; maggiore di 0.</param>
/// <param name="GoodSeconds">La finestra buona, in più da ogni lato della perfetta; maggiore di 0.</param>
/// <param name="HoldSeconds">Quanto tenere giù finché il vapore si ferma; maggiore di 0.</param>
/// <param name="TimingShare">Quanto pesa nel punteggio il momento (il resto è il tenere); in [0, 1].</param>
/// <param name="Weight">Il peso della fase nel punteggio del lavoro; da 1.</param>
public sealed record HandworkQuenchParameters(
    double CoolSeconds,
    double StrawSeconds,
    double PerfectSeconds,
    double GoodSeconds,
    double HoldSeconds,
    double TimingShare,
    int Weight);

/// <summary>La sequenza a tempo (§3.4): un segno alla volta, con una barra che si vuota.</summary>
/// <param name="PromptSeconds">Quanto dura la barra di un segno; maggiore di 0.</param>
/// <param name="PauseSeconds">La pausa fra due segni; maggiore di 0.</param>
/// <param name="PerfectShare">La parte della barra, dall'inizio, in cui il segno è perfetto (dopo è buono); in (0, 1).</param>
/// <param name="Weight">Il peso della fase nel punteggio del lavoro; da 1.</param>
public sealed record HandworkSequenceParameters(double PromptSeconds, double PauseSeconds, double PerfectShare, int Weight);

/// <summary>Il mortaio (SNZ-281, MINIGIOCO_ALCHIMISTA §3.1): il pestello batte a cadenza fissa e si preme Lavora sul battito.</summary>
/// <param name="BeatSeconds">Il tempo fra due battiti; maggiore di 0.</param>
/// <param name="Perfect">Lo scarto di un battito perfetto, in secondi, prima o dopo; maggiore di 0.</param>
/// <param name="Good">Lo scarto di un battito buono; più largo di <paramref name="Perfect"/> e sotto metà di <paramref name="BeatSeconds"/>, così
/// le finestre di due battiti non si toccano.</param>
/// <param name="PourSeconds">Il versamento nel calderone, da solo, alla fine; maggiore di 0.</param>
/// <param name="Stages">Quanti stadi a vista passano le erbe (foglie, poltiglia, polvere); da 1.</param>
/// <param name="Weight">Il peso della fase nel punteggio del lavoro; da 1.</param>
public sealed record HandworkGrindParameters(double BeatSeconds, double Perfect, double Good, double PourSeconds, int Stages, int Weight);

/// <summary>
/// Il calderone (SNZ-281, MINIGIOCO_ALCHIMISTA §3.2): il termometro, come il mantice della fusione, nella fascia dello stadio, e la mescolata
/// nei suoi giri al secondo, uno stadio dopo l'altro.
/// </summary>
/// <param name="StageSeconds">Quanto dura uno stadio; maggiore di 0.</param>
/// <param name="HeatPerPress">Quanto sale il termometro a ogni pressione, in parti della scala; in (0, 1].</param>
/// <param name="HeatLossPerSecond">Quanto scende da solo, al secondo; maggiore di 0.</param>
/// <param name="Bands">Le fasce di calore degli stadi.</param>
/// <param name="StirTurnsPerSecond">La mescolata giusta, [da, a] giri al secondo, con 0 &lt; da &lt; a.</param>
/// <param name="StirSmoothSeconds">In quanti secondi, più o meno, la velocità della mescolata segue i giri (SNZ-284): un giro mouse a mouse
/// o un tasto alla volta diventano una velocità che non salta; maggiore di 0.</param>
/// <param name="HeatShare">Quanto pesa nel punteggio il tempo col calore nella fascia (il resto è la mescolata); in [0, 1].</param>
/// <param name="Colors">I colori del liquido degli stadi per una pozione senza <c>brewColors</c>, <c>#rrggbb</c>, uno per stadio fino a
/// <see cref="BrewPhaseDef.MostStages"/>.</param>
/// <param name="Weight">Il peso della fase nel punteggio del lavoro; da 1. È il cuore della pozione: 2.</param>
public sealed record HandworkBrewParameters(
    double StageSeconds,
    double HeatPerPress,
    double HeatLossPerSecond,
    HandworkBrewBands Bands,
    IReadOnlyList<double> StirTurnsPerSecond,
    double StirSmoothSeconds,
    double HeatShare,
    IReadOnlyList<string> Colors,
    int Weight);

/// <summary>Le fasce di calore del calderone (§3.2), ognuna [da, a] dentro [0, 1].</summary>
/// <param name="Low">Dolce.</param>
/// <param name="Medium">Vivo.</param>
/// <param name="High">Forte.</param>
public sealed record HandworkBrewBands(IReadOnlyList<double> Low, IReadOnlyList<double> Medium, IReadOnlyList<double> High)
{
    /// <summary>La fascia <paramref name="heat"/>.</summary>
    public IReadOnlyList<double> Of(BrewHeat heat) => heat switch
    {
        BrewHeat.Low => Low,
        BrewHeat.Medium => Medium,
        BrewHeat.High => High,
        _ => throw new ArgumentOutOfRangeException(nameof(heat), heat, "Una fascia che non c'è."),
    };
}

/// <summary>
/// L'alambicco (SNZ-281, MINIGIOCO_ALCHIMISTA §3.3): le gocce torbide della testa, limpide del cuore, torbide della coda; i due tagli e la
/// boccetta riempita fino alla linea.
/// </summary>
/// <param name="HeadSeconds">Quanto dura la testa, [da, a] con 0 &lt; da ≤ a: la sceglie il seme dell'ospite.</param>
/// <param name="HeartSeconds">Quanto dura il cuore; maggiore di <paramref name="CutGood"/>.</param>
/// <param name="CutPerfect">Lo scarto di un taglio perfetto, in secondi; maggiore di 0.</param>
/// <param name="CutGood">Lo scarto di un taglio buono; più largo di <paramref name="CutPerfect"/>.</param>
/// <param name="CutTimeout">Dopo quanto dalla fine del cuore, senza il taglio di fine, la fase va avanti da sola; più di <paramref name="CutGood"/>.</param>
/// <param name="FillPerSecond">Quanto si riempie la boccetta al secondo; maggiore di 0.</param>
/// <param name="FillGood">Dove lasciare per un riempimento buono, [da, a], con 0 ≤ da &lt; a.</param>
/// <param name="FillPerfect">Dove lasciare per un riempimento perfetto, [da, a] dentro <paramref name="FillGood"/>.</param>
/// <param name="CutShare">Quanto pesa nel punteggio ognuno dei due tagli (il resto è il riempimento); in [0, 0,5].</param>
/// <param name="Weight">Il peso della fase nel punteggio del lavoro; da 1.</param>
public sealed record HandworkDistillParameters(
    IReadOnlyList<double> HeadSeconds,
    double HeartSeconds,
    double CutPerfect,
    double CutGood,
    double CutTimeout,
    double FillPerSecond,
    IReadOnlyList<double> FillGood,
    IReadOnlyList<double> FillPerfect,
    double CutShare,
    int Weight);
