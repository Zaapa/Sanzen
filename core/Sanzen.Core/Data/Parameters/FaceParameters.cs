namespace Sanzen.Core.Data.Parameters;

/// <summary>I tempi e i limiti delle espressioni (<c>face</c> in <c>parametri.json</c>, SNZ-147, ARCHITETTURA §7.4 «La faccia»).</summary>
/// <param name="BlinkMinSeconds">Il tempo più corto fra due battiti di ciglia.</param>
/// <param name="BlinkMaxSeconds">Il più lungo: ogni volta è a caso fra i due.</param>
/// <param name="BlinkSeconds">Quanto restano chiusi gli occhi in un battito.</param>
/// <param name="BrowSeconds">In quanto tempo si muovono le sopracciglia; occhi e bocca scattano.</param>
/// <param name="TalkMouthSeconds">Ogni quanto cambia la bocca di chi parla.</param>
/// <param name="TalkMouths">Le bocche di chi parla, almeno due: mai la stessa due volte di fila.</param>
/// <param name="HurtSeconds">Quanto dura la faccia di dolore di un colpo.</param>
/// <param name="VisibleDistance">Oltre questi metri dalla camera la faccia resta ferma.</param>
/// <param name="MaxSeconds">La durata più lunga che l'ospite accetta per un'espressione o un parlato.</param>
/// <param name="RequestSeconds">Il tempo più corto fra due richieste dello stesso giocatore.</param>
/// <param name="ActionLeastSeconds">Il tempo più corto della faccia di un'azione prima di un'altra di pari precedenza (SNZ-152).</param>
/// <param name="HighFallMeters">Da quanti metri sotto il punto più alto una caduta fa paura.</param>
/// <param name="LowHealthShare">Fino a quale parte della vita massima si è affaticati.</param>
public sealed record FaceParameters(
    double BlinkMinSeconds,
    double BlinkMaxSeconds,
    double BlinkSeconds,
    double BrowSeconds,
    double TalkMouthSeconds,
    IReadOnlyList<string> TalkMouths,
    double HurtSeconds,
    double VisibleDistance,
    double MaxSeconds,
    double RequestSeconds,
    double ActionLeastSeconds,
    double HighFallMeters,
    double LowHealthShare);
