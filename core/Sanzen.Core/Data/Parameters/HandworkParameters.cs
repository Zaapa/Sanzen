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
public sealed record HandworkParameters(
    double StepSeconds,
    double NoticeSeconds,
    double ResultSeconds,
    int GoodScore,
    HandworkSmeltParameters Smelt,
    HandworkHammerParameters Hammer,
    HandworkQuenchParameters Quench,
    HandworkSequenceParameters Sequence);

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
