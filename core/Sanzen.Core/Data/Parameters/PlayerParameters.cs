namespace Sanzen.Core.Data.Parameters;

/// <summary>Il personaggio del giocatore (<c>player</c> in <c>parametri.json</c>).</summary>
/// <param name="MaxHealth">La vita massima di base del personaggio; maggiore di 0.</param>
/// <param name="Damage">
/// Il danno di base di un colpo del personaggio, prima dei modificatori di classe, livello ed
/// equipaggiamento (T-018); maggiore di 0.
/// </param>
public sealed record PlayerParameters(int MaxHealth, int Damage);
