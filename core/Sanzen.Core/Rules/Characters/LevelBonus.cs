namespace Sanzen.Core.Rules.Characters;

/// <summary>
/// Ciò che il livello aggiunge alle statistiche (T-014): punti da sommare alla base, cioè modificatori
/// <c>Add</c> nel calcolo di ARCHITETTURA §11.1 E-2, quando le statistiche avranno il loro modulo.
/// </summary>
/// <param name="MaxHealth">La vita massima in più.</param>
/// <param name="Damage">Il danno in più.</param>
public readonly record struct LevelBonus(int MaxHealth, int Damage);
