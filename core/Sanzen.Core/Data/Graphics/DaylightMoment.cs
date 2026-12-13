namespace Sanzen.Core.Data.Graphics;

/// <summary>
/// Un momento della giornata in <c>luce.json</c> (SNZ-23): come cambiano, a quell'ora, il sole e il cielo che il luogo ha di suo.
/// Di notte lo stesso sole fa da luna.
/// </summary>
/// <param name="Hour">L'ora, da 0 a 24 escluso; 6.5 sono le 6:30.</param>
/// <param name="SunTurn">Di quanti gradi il sole è girato attorno al luogo, rispetto al suo posto.</param>
/// <param name="SunHeight">Per quanto si moltiplica l'altezza del sole sull'orizzonte; maggiore di 0: sotto l'orizzonte non va mai.</param>
/// <param name="SunEnergy">Per quanto si moltiplica la forza del sole. A 0 il sole può cambiare posto senza che si veda.</param>
/// <param name="SunColor">Il colore che si moltiplica a quello del sole.</param>
/// <param name="PlaceColor">Quanto resta del colore del sole del luogo, da 0 (niente, vale solo <paramref name="SunColor"/>) a 1.</param>
/// <param name="SunGlow">Quanto è grande l'alone del sole nel cielo, da 0 (non si vede) a 1 (quello del luogo).</param>
/// <param name="Sky">Il colore che si moltiplica a quelli del cielo; la nebbia e la luce d'ambiente vengono dal cielo.</param>
/// <param name="AmbientEnergy">Per quanto si moltiplica la luce d'ambiente: di notte il cielo è scuro, e senza non si vedrebbe dove si cammina.</param>
public sealed record DaylightMoment(
    double Hour,
    double SunTurn,
    double SunHeight,
    double SunEnergy,
    string SunColor,
    double PlaceColor,
    double SunGlow,
    string Sky,
    double AmbientEnergy);
