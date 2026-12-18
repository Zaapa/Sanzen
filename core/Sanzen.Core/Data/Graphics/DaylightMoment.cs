namespace Sanzen.Core.Data.Graphics;

/// <summary>
/// Un momento della giornata in <c>luce.json</c> (SNZ-23): come cambia, a quell'ora, il sole che il luogo ha di suo, e com'è il cielo
/// (SNZ-271). Di notte lo stesso sole fa da luna. I colori sono <c>#rrggbb</c>.
/// </summary>
/// <param name="Hour">L'ora, da 0 a 24 escluso; 6.5 sono le 6:30.</param>
/// <param name="SunTurn">Di quanti gradi il sole è girato attorno al luogo, rispetto al suo posto.</param>
/// <param name="SunHeight">Per quanto si moltiplica l'altezza del sole sull'orizzonte; maggiore di 0: sotto l'orizzonte non va mai.</param>
/// <param name="SunEnergy">Per quanto si moltiplica la forza del sole. A 0 il sole può cambiare posto senza che si veda.</param>
/// <param name="SunColor">Il colore che si moltiplica a quello del sole.</param>
/// <param name="PlaceColor">Quanto resta del colore del sole del luogo, da 0 (niente, vale solo <paramref name="SunColor"/>) a 1.</param>
/// <param name="SunGlow">Quanto si vedono il disco del sole (o della luna) e il suo alone nel cielo, da 0 (niente) a 1.</param>
/// <param name="AmbientEnergy">Per quanto si moltiplica la luce d'ambiente: di notte il cielo è scuro, e senza non si vedrebbe dove si cammina.</param>
/// <param name="SkyTop">Il colore del cielo in alto; la luce d'ambiente viene dal cielo.</param>
/// <param name="SkyHorizon">Quello del cielo all'orizzonte, da cui viene anche la nebbia.</param>
/// <param name="SkyGround">Quello sotto l'orizzonte, dove il luogo non arriva.</param>
/// <param name="CloudLight">Il colore delle nuvole dove le prende la luce.</param>
/// <param name="CloudShade">E dove sono in ombra.</param>
/// <param name="Stars">Quanto si vedono le stelle, da 0 (niente) a 1.</param>
public sealed record DaylightMoment(
    double Hour,
    double SunTurn,
    double SunHeight,
    double SunEnergy,
    string SunColor,
    double PlaceColor,
    double SunGlow,
    double AmbientEnergy,
    string SkyTop,
    string SkyHorizon,
    string SkyGround,
    string CloudLight,
    string CloudShade,
    double Stars);
