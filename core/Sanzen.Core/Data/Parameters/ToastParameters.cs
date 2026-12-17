namespace Sanzen.Core.Data.Parameters;

/// <summary>Gli avvisi piccoli a schermo (<c>toasts</c> in <c>parametri.json</c>, SNZ-269).</summary>
/// <param name="MaxLines">Quante righe al più sta nella pila, il riassunto compreso; almeno 1.</param>
/// <param name="Seconds">Quanto resta a schermo un avviso, in secondi, prima di svanire; maggiore di 0.</param>
/// <param name="FadeSeconds">Quanto dura la dissolvenza, in secondi; da 0 a <paramref name="Seconds"/>.</param>
/// <param name="StaggerSeconds">Il ritardo fra un avviso e il successivo di un gruppo, in secondi; da 0 in su.</param>
public sealed record ToastParameters(int MaxLines, double Seconds, double FadeSeconds, double StaggerSeconds);
