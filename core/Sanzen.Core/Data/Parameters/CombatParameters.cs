namespace Sanzen.Core.Data.Parameters;

/// <summary>Il combattimento (<c>combat</c> in <c>parametri.json</c>, SNZ-92).</summary>
/// <param name="RemoteReachTolerance">
/// Di quanti metri è più lunga la portata della mischia di chi non è l'ospite, che vede i nemici in ritardo
/// (ARCHITETTURA §6.1); 0 o più.
/// </param>
public sealed record CombatParameters(double RemoteReachTolerance);
