namespace Sanzen.Core.Data.Parameters;

/// <summary>Il combattimento (<c>combat</c> in <c>parametri.json</c>, SNZ-92).</summary>
/// <param name="RemoteReachTolerance">
/// Di quanti metri è più lunga la portata della mischia di chi non è l'ospite, che vede i nemici in ritardo
/// (ARCHITETTURA §6.1); 0 o più.
/// </param>
/// <param name="SheatheAfterSeconds">Quanti secondi dopo l'ultimo colpo, dato o preso, si ripone l'arma (<see cref="Rules.Combat.WeaponDraw"/>).</param>
/// <param name="DrawSeconds">Quanti ne dura il gesto di estrarla, e quello di riporla: al più <see cref="MostDrawSeconds"/>.</param>
/// <param name="DrawGripShare">A che punto del gesto la mano arriva all'arma, fra 0 e 1.</param>
public sealed record CombatParameters(double RemoteReachTolerance, double SheatheAfterSeconds, double DrawSeconds, double DrawGripShare)
{
    /// <summary>Oltre, il gesto si farebbe aspettare.</summary>
    public const double MostDrawSeconds = 0.35;
}
