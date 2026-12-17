namespace Sanzen.Core.Data.Graphics;

/// <summary>
/// <c>gioco/dati/luce.json</c> (SNZ-23): come cambia con l'ora la luce dei luoghi all'aperto. Non è una regola del gioco, quindi
/// sta fuori da <c>parametri.json</c> e dall'impronta dei dati (<c>contentHash</c>), come <c>grafica.json</c>.
/// </summary>
/// <param name="RefreshSeconds">Ogni quanti secondi reali la luce si aggiorna; maggiore di 0.</param>
/// <param name="Clouds">Le nuvole dipinte (SNZ-271): il vento, quanto vanno, quanto coprono.</param>
/// <param name="Moments">I momenti della giornata, in ordine d'ora; fra uno e l'altro, anche a cavallo di mezzanotte, si passa poco a poco.</param>
public sealed record DaylightData(double RefreshSeconds, CloudSettings Clouds, IReadOnlyList<DaylightMoment> Moments);
