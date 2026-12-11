namespace Sanzen.Core.Data.Parameters;

/// <summary>Il personaggio del giocatore (<c>player</c> in <c>parametri.json</c>).</summary>
/// <param name="MaxHealth">La vita massima di base del personaggio; maggiore di 0.</param>
public sealed record PlayerParameters(int MaxHealth);
