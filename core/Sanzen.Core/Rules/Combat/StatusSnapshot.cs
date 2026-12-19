namespace Sanzen.Core.Rules.Combat;

/// <summary>
/// Gli stati di un combattente in un istante (SNZ-298, <see cref="CombatStatuses.Snapshot"/>): i secondi che restano a ognuno (0 se non c'è), le cariche
/// del gelo e chi protegge. Li manda chi decide a chi guarda, che li mostra e li lascia scendere col tempo.
/// </summary>
/// <param name="Taunt">I secondi di provocazione.</param>
/// <param name="Burn">I secondi di bruciatura.</param>
/// <param name="Frozen">I secondi di congelamento.</param>
/// <param name="Tempered">I secondi in cui è temprato.</param>
/// <param name="Slowed">I secondi di rallentamento da temprato.</param>
/// <param name="Chill">Le cariche del gelo (il boss).</param>
/// <param name="Chilled">I secondi del gelo.</param>
/// <param name="Sheltered">I secondi in cui un compagno lo protegge.</param>
/// <param name="ShelteredBy">Chi lo protegge; <c>null</c> se nessuno.</param>
/// <param name="Drinking">I secondi che restano al bere una pozione (SNZ-383): chi guarda vede la fialetta alla bocca.</param>
public readonly record struct StatusSnapshot(double Taunt, double Burn, double Frozen, double Tempered, double Slowed, int Chill, double Chilled, double Sheltered, Guid? ShelteredBy, double Drinking = 0);
